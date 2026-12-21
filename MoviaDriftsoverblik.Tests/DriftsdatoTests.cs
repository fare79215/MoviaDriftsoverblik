using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.Tests
{
    // Tester at driftsdatoen bestemmes af bussens indgangstid.
    [TestClass]
    public class DriftsdatoTests
    {
        // Busbesøget starter før midnat og slutter dagen efter.
        [TestMethod]
        public void Driftsdato_FoelgerIndgangstidOverMidnat()
        {
            // Arrange
            Busbesoeg bus = new()
            {
                OperatoerKode = "Operatoer01",
                Indgangstid = new DateTime(2026, 10, 2, 23, 55, 0),
                Udgangstid = new DateTime(2026, 10, 3, 0, 10, 0),
                Opholdsminutter = 15,
                ErUdgangstidBeregnet = false
            };

            // Act
            DateTime resultat = bus.Driftsdato;

            // Assert
            Assert.AreEqual(new DateTime(2026, 10, 2), resultat);
        }

        // Busbesøget starter og slutter efter midnat.
        [TestMethod]
        public void Driftsdato_FoelgerIndgangstidEfterMidnat()
        {
            // Arrange
            Busbesoeg bus = new()
            {
                OperatoerKode = "Operatoer02",
                Indgangstid = new DateTime(2026, 10, 2, 0, 10, 0),
                Udgangstid = new DateTime(2026, 10, 2, 0, 15, 0),
                Opholdsminutter = 5,
                ErUdgangstidBeregnet = false
            };

            // Act
            DateTime resultat = bus.Driftsdato;

            // Assert
            Assert.AreEqual(new DateTime(2026, 10, 2), resultat);
        }
    }
}