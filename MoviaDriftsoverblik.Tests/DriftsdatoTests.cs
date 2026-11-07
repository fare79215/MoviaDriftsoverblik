
using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Models;

// NAMESPACE:
// Samler vores automatiserede tests.
namespace MoviaDriftsoverblik.Tests
{
    // TESTKLASSE:
    // Kontrollerer at driftsdatoen altid
    // bestemmes af bussens indgangstid.
    [TestClass]
    public class DriftsdatoTests
    {
        // TEST 13:
        // Kontrollerer en bus, der opholder
        // sig på terminalen over midnat.
        [TestMethod]
        public void Driftsdato_FoelgerIndgangstidOverMidnat()
        {
            // ARRANGE:
            // Opretter et busbesøg, der starter
            // den 2. oktober og slutter den 3. oktober.
            Busbesoeg bus = new Busbesoeg
            {
                OperatoerKode = "Operatoer01",
                Indgangstid = new DateTime(2026, 10, 2, 23, 55, 0),
                Udgangstid = new DateTime(2026, 10, 3, 0, 10, 0),
                Opholdsminutter = 15,
                ErUdgangstidBeregnet = false
            };

            // ACT:
            // Henter driftsdatoen fra busobjektet.
            DateTime resultat = bus.Driftsdato;

            // ASSERT:
            // Driftsdatoen skal være 2. oktober,
            // selvom udgangstiden er 3. oktober.
            Assert.AreEqual(
                new DateTime(2026, 10, 2),
                resultat);
        }

        // TEST 14:
        // Kontrollerer en bus, der både ankommer
        // og forlader terminalen efter midnat.
        [TestMethod]
        public void Driftsdato_FoelgerIndgangstidEfterMidnat()
        {
            // ARRANGE:
            // Opretter et besøg den 2. oktober.
            Busbesoeg bus = new Busbesoeg
            {
                OperatoerKode = "Operatoer02",
                Indgangstid = new DateTime(2026, 10, 2, 0, 10, 0),
                Udgangstid = new DateTime(2026, 10, 2, 0, 15, 0),
                Opholdsminutter = 5,
                ErUdgangstidBeregnet = false
            };

            // ACT:
            // Henter bussens driftsdato.
            DateTime resultat = bus.Driftsdato;

            // ASSERT:
            // Driftsdatoen skal være 2. oktober.
            Assert.AreEqual(
                new DateTime(2026, 10, 2),
                resultat);
        }
    }
}
