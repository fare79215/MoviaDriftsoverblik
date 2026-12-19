using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    [TestClass]
    public class DriftsStatistikServiceTests
    {
        // Opretter et busbesøg med testdata.
        private static Busbesoeg Opret(DateTime dato, int minutter)
        {
            return new Busbesoeg
            {
                Indgangstid = dato,
                Udgangstid = dato.AddMinutes(minutter),
                Opholdsminutter = minutter,
                OperatoerKode = "TEST"
            };
        }

        // Kontrollerer omsætning og glidende gennemsnit.
        [TestMethod]
        public void Beregn_2026_OmsaetningOgVaegtetSyvDagesSnit()
        {
            var data = new[]
            {
                Opret(new DateTime(2026, 10, 1, 8, 0, 0), 10),
                Opret(new DateTime(2026, 10, 1, 9, 0, 0), 20),
                Opret(new DateTime(2026, 10, 2, 8, 0, 0), 30)
            };

            DriftsstatistikOversigt resultat =
                DriftsStatistikService.Beregn(data);

            Assert.AreEqual(3, resultat.AntalBusbesoeg);
            Assert.AreEqual(60, resultat.Opholdsminutter);
            Assert.AreEqual(240m, resultat.Indkoerselsbetaling2026);
            Assert.AreEqual(240m, resultat.Minutbetaling2026);
            Assert.AreEqual(480m, resultat.SamletOmsaetning2026);
            Assert.AreEqual(1.5, resultat.Dage[1].Busbesoeg7DagesSnit, 0.0001);
            Assert.AreEqual(20.0, resultat.Dage[1].MinutterPrBus7DagesSnit, 0.0001);
        }

        // Kontrollerer at ældre data ikke indgår i syvdagesgennemsnittet.
        [TestMethod]
        public void Beregn_SyvDage_EkskludererDataUdenForVinduet()
        {
            var data = new[]
            {
                Opret(new DateTime(2026, 10, 1), 10),
                Opret(new DateTime(2026, 10, 10), 30)
            };

            DriftsstatistikOversigt resultat =
                DriftsStatistikService.Beregn(data);

            Assert.AreEqual(1.0, resultat.Dage[1].Busbesoeg7DagesSnit, 0.0001);
            Assert.AreEqual(30.0, resultat.Dage[1].MinutterPrBus7DagesSnit, 0.0001);
        }

        // Kontrollerer at taksterne kun anvendes for 2026.
        [TestMethod]
        public void Beregn_TaksterAnvendesKunFor2026()
        {
            var data = new[]
            {
                Opret(new DateTime(2025, 12, 31), 10),
                Opret(new DateTime(2026, 1, 1), 20)
            };

            DriftsstatistikOversigt resultat =
                DriftsStatistikService.Beregn(data);

            Assert.IsNull(resultat.Dage[0].Omsaetning2026);
            Assert.AreEqual(160m, resultat.SamletOmsaetning2026);
            Assert.AreEqual(2, resultat.AntalBusbesoeg);
            Assert.AreEqual(1, resultat.AntalBusbesoeg2026);
        }

        // Kontrollerer at en tom liste giver nul i omsætning.
        [TestMethod]
        public void Beregn_TomListe_GiverNul()
        {
            DriftsstatistikOversigt resultat =
                DriftsStatistikService.Beregn(Array.Empty<Busbesoeg>());

            Assert.HasCount(0, resultat.Dage);
            Assert.AreEqual(0m, resultat.SamletOmsaetning2026);
        }
    }
}