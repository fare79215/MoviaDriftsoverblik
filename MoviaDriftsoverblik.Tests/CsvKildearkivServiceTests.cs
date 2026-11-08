
using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

// NAMESPACE:
// Indeholder vores MSTest-klasser til MTC Driftsoverblik.
namespace MoviaDriftsoverblik.Tests
{
    // TESTKLASSE:
    // Kontrollerer at vores kildearkiv fungerer korrekt.
    //
    // Vi tester følgende:
    // 1. Alle originale Success-registreringer bevares.
    // 2. Gentagne transaktioner kan identificeres.
    // 3. Statistik kan arbejde med unikke busbesøg.
    // 4. Den samme CSV-fil ikke arkiveres to gange.
    //
    // Klassen har sit eget navn for at undgå
    // konflikt med tidligere testklasser.
    [TestClass]
    public class CsvKildearkivArkivTests
    {
        // TEST 1:
        // Kontrollerer at samme transaktions-ID
        // fra to forskellige CSV-filer bevares
        // som to originale registreringer.
        [TestMethod]
        public void ImporterFiler_BevarerAlleOriginaleSuccess()
        {
            // ARRANGE:
            // Opretter en midlertidig mappe.
            string mappe = Path.Combine(
                Path.GetTempPath(),
                $"MTC_Test_{Guid.NewGuid():N}");

            Directory.CreateDirectory(mappe);

            try
            {
                // FILSTIER:
                // Definerer to forskellige testfiler.
                string fil1 = Path.Combine(
                    mappe,
                    "02_okt_2026.csv");

                string fil2 = Path.Combine(
                    mappe,
                    "03_okt_2026.csv");

                // OVERSKRIFT:
                // Indeholder de kolonner,
                // vores CSV-importservice anvender.
                string overskrift =
                    "orderTransID,sendstatus,operatorId," +
                    "entranceDateTime,exitDateTime,quantity";

                // CSV-FIL 1:
                // Én bus ankommer 2. oktober
                // og forlader terminalen 3. oktober.
                string csv1 =
                    overskrift + Environment.NewLine +
                    "123,Success,OperatoerA," +
                    "2026-10-02 23:55," +
                    "2026-10-03 00:10,15";

                // CSV-FIL 2:
                // Samme busbesøg findes igen.
                //
                // Vi tilføjer også en Failed-række,
                // som ikke skal tælles som Success.
                string csv2 =
                    overskrift + Environment.NewLine +
                    "123,Success,OperatoerA," +
                    "2026-10-02 23:55," +
                    "2026-10-03 00:10,15" +
                    Environment.NewLine +
                    "999,Failed,OperatoerB," +
                    "2026-10-03 09:00," +
                    "2026-10-03 09:05,5";

                // FILHÅNDTERING:
                // Skriver begge CSV-filer til disken.
                File.WriteAllText(fil1, csv1);
                File.WriteAllText(fil2, csv2);

                // OBJEKT:
                // Opretter vores kildearkivservice.
                CsvKildearkivService service = new();

                // ACT:
                // Importerer begge CSV-filer.
                int antalImporterede = service.ImporterFiler(
                    new[] { fil1, fil2 });

                // ASSERT:
                // Begge originale Success-rækker
                // skal være importeret.
                Assert.AreEqual(
                    2,
                    antalImporterede);

                // ASSERT:
                // Kildearkivet skal bevare begge
                // originale Success-registreringer.
                Assert.HasCount(
                    2,
                    service.HentOriginaleSuccess());

                // ASSERT:
                // Statistik skal kun tælle
                // ét unikt busbesøg.
                Assert.HasCount(
                    1,
                    service.HentUnikkeBusbesoeg());

                // ASSERT:
                // Én transaktion er gentaget
                // på tværs af CSV-filerne.
                Assert.AreEqual(
                    1,
                    service.HentAntalGentagelser());

                // ASSERT:
                // Begge originale CSV-filer
                // skal være arkiveret.
                Assert.HasCount(
                    2,
                    service.HentFiler());

                // ASSERT:
                // Driftsdatoen skal være datoen
                // for bussens indgangstid.
                //
                // Selv om bussen forlader terminalen
                // 3. oktober, tilhører den 2. oktober.
                DateTime forventetDriftsdato =
                    new DateTime(2026, 10, 2);

                DateTime faktiskDriftsdato =
                    service.HentUnikkeBusbesoeg()
                        .Single()
                        .Driftsdato;

                Assert.AreEqual(
                    forventetDriftsdato,
                    faktiskDriftsdato);
            }
            finally
            {
                // OPRYDNING:
                // Sletter de midlertidige testfiler.
                //
                // finally udføres også,
                // hvis en assertion fejler.
                if (Directory.Exists(mappe))
                {
                    Directory.Delete(mappe, true);
                }
            }
        }

        // TEST 2:
        // Kontrollerer at en identisk CSV-fil
        // ikke arkiveres flere gange.
        [TestMethod]
        public void ImporterFiler_ArkivererIkkeSammeFilToGange()
        {
            // ARRANGE:
            // Opretter en midlertidig filsti.
            string filsti = Path.Combine(
                Path.GetTempPath(),
                $"MTC_{Guid.NewGuid():N}.csv");

            try
            {
                // CSV:
                // Opretter en gyldig Success-række.
                string csv =
                    "orderTransID,sendstatus,operatorId," +
                    "entranceDateTime,exitDateTime,quantity" +
                    Environment.NewLine +
                    "456,Success,OperatoerA," +
                    "2026-10-02 08:00," +
                    "2026-10-02 08:10,10";

                // FILHÅNDTERING:
                // Gemmer CSV-indholdet.
                File.WriteAllText(filsti, csv);

                // OBJEKT:
                // Opretter et tomt kildearkiv.
                CsvKildearkivService service = new();

                // ACT:
                // Importerer CSV-filen første gang.
                int foersteImport = service.ImporterFiler(
                    new[] { filsti });

                // ACT:
                // Importerer præcis samme fil igen.
                int andenImport = service.ImporterFiler(
                    new[] { filsti });

                // ASSERT:
                // Første import skal tilføje
                // én Success-registrering.
                Assert.AreEqual(
                    1,
                    foersteImport);

                // ASSERT:
                // Anden import skal ikke tilføje
                // nye registreringer.
                Assert.AreEqual(
                    0,
                    andenImport);

                // ASSERT:
                // Kildearkivet skal stadig indeholde
                // præcis én original Success-række.
                Assert.HasCount(
                    1,
                    service.HentOriginaleSuccess());

                // ASSERT:
                // Arkivet skal indeholde én CSV-fil.
                Assert.HasCount(
                    1,
                    service.HentFiler());

                // ASSERT:
                // Der skal være ét unikt busbesøg.
                Assert.HasCount(
                    1,
                    service.HentUnikkeBusbesoeg());

                // ASSERT:
                // Ingen transaktioner gentages
                // i dette testeksempel.
                Assert.AreEqual(
                    0,
                    service.HentAntalGentagelser());

                // FILHÅNDTERING:
                // Læser det originale filindhold.
                byte[] forventetIndhold =
                    File.ReadAllBytes(filsti);

                // FILHÅNDTERING:
                // Henter indholdet fra kildearkivet.
                byte[] faktiskIndhold =
                    service.HentFiler()
                        .Single()
                        .HentOriginaltIndhold();

                // ASSERT:
                // Kontrollerer at det arkiverede
                // indhold svarer præcis til originalen.
                CollectionAssert.AreEqual(
                    forventetIndhold,
                    faktiskIndhold);
            }
            finally
            {
                // OPRYDNING:
                // Sletter testfilen efter testen.
                if (File.Exists(filsti))
                {
                    File.Delete(filsti);
                }
            }
        }
    }
}
