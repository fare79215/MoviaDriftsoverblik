
using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Samler testene i vores eksisterende testprojekt.
namespace MoviaDriftsoverblik.Tests
{
    // TESTKLASSE:
    // Kontrollerer dubletkontrol, sletning og genimport.
    [TestClass]
    public class DriftsdagRegisterServiceTests
    {
        // HJÆLPEMETODE:
        // Opretter et busbesøg til vores tests.
        //
        // Datoen bestemmer busbesøgets driftsdato,
        // fordi Driftsdato beregnes fra Indgangstid.
        private Busbesoeg OpretBusbesoeg(
            DateTime indgangstid,
            int minutter)
        {
            // OBJEKT:
            // Opretter et busbesøg med testdata.
            return new Busbesoeg
            {
                OperatoerKode = "TestOperatoer",
                Indgangstid = indgangstid,
                Udgangstid = indgangstid.AddMinutes(minutter),
                Opholdsminutter = minutter,
                ErUdgangstidBeregnet = false
            };
        }

        // TEST 7:
        // Flere busbesøg fra samme dato er tilladt,
        // når de importeres samlet første gang.
        [TestMethod]
        public void ImporterBusbesoeg_TilladerFlereBusserSammeDato()
        {
            // ARRANGE:
            // Opretter servicen og to busbesøg.
            DriftsdagRegisterService service = new();

            var besoeg1 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 8, 0, 0), 10);

            var besoeg2 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 9, 0, 0), 15);

            // ACT:
            // Importerer begge busbesøg samtidigt.
            service.ImporterBusbesoeg(
                new[] { besoeg1, besoeg2 });

            // ASSERT:
            // Begge busbesøg skal være registreret.
            Assert.AreEqual(2, service.HentAlle().Count);
        }

        // TEST 8 (OPDATERET FORRETNINGSREGEL):
        // Forskellige busbesøg må godt have samme driftsdato,
        // også når de bliver importeret i to omgange.
        [TestMethod]
        public void ImporterBusbesoeg_TilladerNyBusSammeDato()
        {
            // ARRANGE:
            // Opretter et register og to forskellige busbesøg.
            DriftsdagRegisterService service = new();

            var besoeg1 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 8, 0, 0), 10);
            besoeg1.TransaktionsId = "ID-001";

            var besoeg2 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 9, 0, 0), 15);
            besoeg2.TransaktionsId = "ID-002";

            // ACT:
            // Importerer registreringerne i to forskellige omgange.
            int foersteImport = service.ImporterBusbesoeg(
                new[] { besoeg1 });
            int andenImport = service.ImporterBusbesoeg(
                new[] { besoeg2 });

            // ASSERT:
            // Begge importeringer skal tilføje ét nyt besøg.
            Assert.AreEqual(1, foersteImport);
            Assert.AreEqual(1, andenImport);
            Assert.AreEqual(2, service.HentAlle().Count);
        }

        // TEST 9:
        // Sletter kun busbesøg fra den valgte driftsdato.
        [TestMethod]
        public void SletDriftsdato_FjernerKunValgtDato()
        {
            // ARRANGE:
            DriftsdagRegisterService service = new();

            var besoeg1 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 8, 0, 0), 10);

            var besoeg2 = OpretBusbesoeg(
                new DateTime(2026, 10, 21, 9, 0, 0), 15);

            service.ImporterBusbesoeg(
                new[] { besoeg1, besoeg2 });

            // ACT:
            // Sletter kun den 20. oktober.
            int slettede = service.SletDriftsdato(
                new DateTime(2026, 10, 20));

            // ASSERT:
            // Præcis ét busbesøg skal være slettet.
            Assert.AreEqual(1, slettede);

            // Den anden dato skal stadig eksistere.
            Assert.AreEqual(1, service.HentAlle().Count);

            Assert.IsTrue(service.ErDriftsdatoImporteret(
                new DateTime(2026, 10, 21)));
        }

        // TEST 10:
        // Kontrollerer at en slettet dato
        // kan importeres igen.
        [TestMethod]
        public void SletDriftsdato_TilladerGenimport()
        {
            // ARRANGE:
            DriftsdagRegisterService service = new();

            DateTime dato = new DateTime(2026, 10, 20);

            var oprindeligtBesoeg = OpretBusbesoeg(
                dato.AddHours(8), 10);

            var rettetBesoeg = OpretBusbesoeg(
                dato.AddHours(8), 20);

            // ACT:
            // Importerer, sletter og genimporterer.
            service.ImporterBusbesoeg(
                new[] { oprindeligtBesoeg });

            service.SletDriftsdato(dato);

            service.ImporterBusbesoeg(
                new[] { rettetBesoeg });

            // ASSERT:
            // Der må kun være ét busbesøg tilbage.
            Assert.AreEqual(1, service.HentAlle().Count);

            // Den rettede registrering skal have 20 min.
            Assert.AreEqual(
                20,
                service.HentAlle().Sum(
                    b => b.Opholdsminutter));
        }
        // TEST 15:
        // Den samme transaktion må kun tælles én gang,
        // selvom den optræder i flere importerede filer.
        [TestMethod]
        public void ImporterBusbesoeg_SpringerGentagetTransaktionsIdOver()
        {
            // ARRANGE:
            DriftsdagRegisterService service = new();

            var besoeg1 = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 23, 55, 0), 15);
            besoeg1.TransaktionsId = "ID-SAMME";

            // OBJEKT:
            // En ny forekomst af den samme busregistrering.
            var besoeg2 = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 23, 55, 0), 15);
            besoeg2.TransaktionsId = "ID-SAMME";

            // ACT:
            int foerste = service.ImporterBusbesoeg(
                new[] { besoeg1 });
            int anden = service.ImporterBusbesoeg(
                new[] { besoeg2 });

            // ASSERT:
            // Første import tilføjer en registrering.
            // Anden import springer dubletten over.
            Assert.AreEqual(1, foerste);
            Assert.AreEqual(0, anden);
            Assert.AreEqual(1, service.HentAlle().Count);
        }

        // TEST 16:
        // Hvis samme ID har forskellige data, må registeret
        // ikke acceptere en delvis import.
        [TestMethod]
        public void ImporterBusbesoeg_AfviserModstridendeIdUdenDelvisImport()
        {
            // ARRANGE:
            DriftsdagRegisterService service = new();
            var oprindelig = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 8, 0, 0), 10);
            oprindelig.TransaktionsId = "ID-A";
            service.ImporterBusbesoeg(new[] { oprindelig });

            // OBJEKT:
            // Ny registrering, som ellers ville være gyldig.
            var ny = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 9, 0, 0), 8);
            ny.TransaktionsId = "ID-B";

            // OBJEKT:
            // Samme ID som den oprindelige, men andre minutter.
            var modstridende = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 8, 0, 0), 12);
            modstridende.TransaktionsId = "ID-A";

            // ACT OG ASSERT:
            // Fejlen opdages, før ID-B tilføjes til registeret.
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                service.ImporterBusbesoeg(
                    new[] { ny, modstridende }));

            // ASSERT:
            // Kun den oprindelige registrering må eksistere.
            Assert.AreEqual(1, service.HentAlle().Count);
        }

        // TEST 17:
        // Sletning skal bruge INDGANGSDATOEN,
        // ikke tidspunktet hvor bussen kører ud.
        [TestMethod]
        public void SletDriftsdato_FjernerRigtigDatoOgTilladerGenimport()
        {
            // ARRANGE:
            DriftsdagRegisterService service = new();
            DateTime andenOktober = new(2026, 10, 2);

            // BUS 1:
            // Indgang 2. oktober, udgang 3. oktober.
            var overMidnat = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 23, 55, 0), 15);
            overMidnat.TransaktionsId = "ID-OVER-MIDNAT";

            // BUS 2:
            // Indgang 3. oktober. Skal IKKE slettes.
            var tredjeOktober = OpretBusbesoeg(
                new DateTime(2026, 10, 3, 0, 10, 0), 5);
            tredjeOktober.TransaktionsId = "ID-TREDJE";

            service.ImporterBusbesoeg(
                new[] { overMidnat, tredjeOktober });

            // ACT:
            // Sletter alle besøg med indgang den 2. oktober.
            int antalSlettede = service.SletDriftsdato(andenOktober);

            // ASSERT:
            // Bus 1 slettes, bus 2 bevares.
            Assert.AreEqual(1, antalSlettede);
            Assert.AreEqual(1, service.HentAlle().Count);
            Assert.AreEqual(
                new DateTime(2026, 10, 3),
                service.HentAlle()[0].Driftsdato);

            // ACT:
            // Genimporterer den samme samling.
            // Den slettede bus skal genskabes,
            // mens bus 2 bliver genkendt som dublet.
            int antalNye = service.ImporterBusbesoeg(
                new[] { overMidnat, tredjeOktober });

            // ASSERT:
            Assert.AreEqual(1, antalNye);
            Assert.AreEqual(2, service.HentAlle().Count);
        }
    }
}
