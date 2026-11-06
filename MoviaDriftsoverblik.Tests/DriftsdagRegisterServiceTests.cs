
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

        // TEST 8:
        // Afviser import af en dato, der allerede findes.
        [TestMethod]
        public void ImporterBusbesoeg_AfviserDubletDato()
        {
            // ARRANGE:
            DriftsdagRegisterService service = new();

            var besoeg1 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 8, 0, 0), 10);

            var besoeg2 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 9, 0, 0), 15);

            // Importerer den første registrering.
            service.ImporterBusbesoeg(new[] { besoeg1 });

            // ACT OG ASSERT:
            // En ny import af samme dato skal afvises.
            Assert.ThrowsExactly<InvalidOperationException>(
                () =>
                {
                    service.ImporterBusbesoeg(
                        new[] { besoeg2 });
                });

            // ASSERT:
            // Den afviste import må ikke ændre antallet.
            Assert.AreEqual(1, service.HentAlle().Count);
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
    }
}
