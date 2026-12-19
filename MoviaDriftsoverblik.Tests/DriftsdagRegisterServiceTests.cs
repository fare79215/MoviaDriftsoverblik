using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // Tester import, dubletkontrol, sletning og genimport af busbesøg.
    [TestClass]
    public class DriftsdagRegisterServiceTests
    {
        private readonly DriftsdagRegisterService _service = new();

        // Opretter et busbesøg med testdata.
        private static Busbesoeg OpretBusbesoeg(
            DateTime indgangstid,
            int minutter,
            string transaktionsId = "")
        {
            return new Busbesoeg
            {
                TransaktionsId = transaktionsId,
                OperatoerKode = "TestOperatoer",
                Indgangstid = indgangstid,
                Udgangstid = indgangstid.AddMinutes(minutter),
                Opholdsminutter = minutter,
                ErUdgangstidBeregnet = false
            };
        }

        // Flere busbesøg må gerne have samme driftsdato.
        [TestMethod]
        public void ImporterBusbesoeg_TilladerFlereBusserSammeDato()
        {
            // Arrange
            var besoeg1 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 8, 0, 0), 10);

            var besoeg2 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 9, 0, 0), 15);

            // Act
            _service.ImporterBusbesoeg(new[] { besoeg1, besoeg2 });

            // Assert
            Assert.HasCount(2, _service.HentAlle());
        }

        // Forskellige busbesøg kan importeres på samme dato i flere omgange.
        [TestMethod]
        public void ImporterBusbesoeg_TilladerNyBusSammeDato()
        {
            // Arrange
            var besoeg1 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 8, 0, 0), 10, "ID-001");

            var besoeg2 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 9, 0, 0), 15, "ID-002");

            // Act
            int foersteImport = _service.ImporterBusbesoeg(
                new[] { besoeg1 });

            int andenImport = _service.ImporterBusbesoeg(
                new[] { besoeg2 });

            // Assert
            Assert.AreEqual(1, foersteImport);
            Assert.AreEqual(1, andenImport);
            Assert.HasCount(2, _service.HentAlle());
        }

        // Kontrollerer at kun den valgte driftsdato fjernes.
        [TestMethod]
        public void SletDriftsdato_FjernerKunValgtDato()
        {
            // Arrange
            var besoeg1 = OpretBusbesoeg(
                new DateTime(2026, 10, 20, 8, 0, 0), 10);

            var besoeg2 = OpretBusbesoeg(
                new DateTime(2026, 10, 21, 9, 0, 0), 15);

            _service.ImporterBusbesoeg(new[] { besoeg1, besoeg2 });

            // Act
            int slettede = _service.SletDriftsdato(
                new DateTime(2026, 10, 20));

            // Assert
            Assert.AreEqual(1, slettede);
            Assert.HasCount(1, _service.HentAlle());

            Assert.IsTrue(
                _service.ErDriftsdatoImporteret(
                    new DateTime(2026, 10, 21)));
        }

        // Kontrollerer at en slettet driftsdato kan genimporteres.
        [TestMethod]
        public void SletDriftsdato_TilladerGenimport()
        {
            // Arrange
            DateTime dato = new(2026, 10, 20);

            var oprindeligtBesoeg = OpretBusbesoeg(
                dato.AddHours(8), 10);

            var rettetBesoeg = OpretBusbesoeg(
                dato.AddHours(8), 20);

            // Act
            _service.ImporterBusbesoeg(new[] { oprindeligtBesoeg });
            _service.SletDriftsdato(dato);
            _service.ImporterBusbesoeg(new[] { rettetBesoeg });

            var resultat = _service.HentAlle();

            // Assert
            Assert.HasCount(1, resultat);

            Assert.AreEqual(
                20, resultat.Sum(b => b.Opholdsminutter));
        }

        // Samme transaktions-ID må kun registreres én gang.
        [TestMethod]
        public void ImporterBusbesoeg_SpringerGentagetTransaktionsIdOver()
        {
            // Arrange
            DateTime indgang = new(2026, 10, 2, 23, 55, 0);

            var besoeg1 = OpretBusbesoeg(
                indgang, 15, "ID-SAMME");

            var besoeg2 = OpretBusbesoeg(
                indgang, 15, "ID-SAMME");

            // Act
            int foerste = _service.ImporterBusbesoeg(
                new[] { besoeg1 });

            int anden = _service.ImporterBusbesoeg(
                new[] { besoeg2 });

            // Assert
            Assert.AreEqual(1, foerste);
            Assert.AreEqual(0, anden);
            Assert.HasCount(1, _service.HentAlle());
        }

        // Modstridende oplysninger skal medføre afvisning af hele importen.
        [TestMethod]
        public void ImporterBusbesoeg_AfviserModstridendeIdUdenDelvisImport()
        {
            // Arrange
            var oprindelig = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 8, 0, 0), 10, "ID-A");

            _service.ImporterBusbesoeg(new[] { oprindelig });

            var ny = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 9, 0, 0), 8, "ID-B");

            // Samme transaktions-ID med forskellige opholdsminutter.
            var modstridende = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 8, 0, 0), 12, "ID-A");

            // Act og Assert
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                _service.ImporterBusbesoeg(
                    new[] { ny, modstridende }));

            var resultat = _service.HentAlle();

            Assert.HasCount(1, resultat);
            Assert.AreEqual("ID-A", resultat[0].TransaktionsId);
            Assert.AreEqual(10, resultat[0].Opholdsminutter);
        }

        // Driftsdatoen følger indgangstidspunktet ved besøg over midnat.
        [TestMethod]
        public void SletDriftsdato_FjernerRigtigDatoOgTilladerGenimport()
        {
            // Arrange
            DateTime andenOktober = new(2026, 10, 2);

            var overMidnat = OpretBusbesoeg(
                new DateTime(2026, 10, 2, 23, 55, 0),
                15,
                "ID-OVER-MIDNAT");

            var tredjeOktober = OpretBusbesoeg(
                new DateTime(2026, 10, 3, 0, 10, 0),
                5,
                "ID-TREDJE");

            _service.ImporterBusbesoeg(
                new[] { overMidnat, tredjeOktober });

            // Act
            int antalSlettede = _service.SletDriftsdato(andenOktober);

            var resultat = _service.HentAlle();

            // Assert
            Assert.AreEqual(1, antalSlettede);
            Assert.HasCount(1, resultat);

            Assert.AreEqual(
                new DateTime(2026, 10, 3),
                resultat[0].Driftsdato);

            // Genimporterer begge besøg og kontrollerer dubletbeskyttelsen.
            int antalNye = _service.ImporterBusbesoeg(
                new[] { overMidnat, tredjeOktober });

            Assert.AreEqual(1, antalNye);
            Assert.HasCount(2, _service.HentAlle());
        }
    }
}