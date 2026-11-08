
using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // TESTKLASSE:
    // Kontrollerer kildearkivets aktive visning.
    //
    // Vi tester:
    // 1. Sletning af en driftsdato.
    // 2. Bevaring af originale CSV-data.
    // 3. Genaktivering af en slettet dato.
    // 4. Gentagne transaktioner på tværs af filer.
    //
    // Klassen har et entydigt navn,
    // så vi undgår tidligere navnekonflikter.
    [TestClass]
    public class CsvKildearkivAktivVisningTests
    {
        // TEST 1:
        // Kontrollerer at en driftsdato
        // kan fjernes fra den aktive oversigt.
        //
        // Originale CSV-data skal bevares.
        //
        // Ved genimport skal datoen
        // kunne aktiveres igen.
        [TestMethod]
        public void SletDato_BevarArkiv_OgGenaktiverVedGenimport()
        {
            // ARRANGE:
            // Opretter en midlertidig CSV-fil.
            string filsti = Path.Combine(
                Path.GetTempPath(),
                $"mtc_{Guid.NewGuid():N}.csv");

            try
            {
                // CSV:
                // Opretter en Success-registrering
                // for den 1. oktober 2026.
                string csv =
                    "orderTransID,sendstatus,operatorId," +
                    "entranceDateTime,exitDateTime,quantity\n" +
                    "123,Success,OperatoerA," +
                    "2026-10-01 09:00," +
                    "2026-10-01 09:10,10";

                // FILHÅNDTERING:
                // Gemmer den midlertidige CSV-fil.
                File.WriteAllText(filsti, csv);

                // OBJEKT:
                // Opretter vores kildearkivservice.
                CsvKildearkivService service = new();

                // ACT:
                // Importerer CSV-filen.
                int antalImporterede =
                    service.ImporterFiler(
                        new[] { filsti });

                // ASSERT:
                // Én ny Success-række importeres.
                Assert.AreEqual(
                    1,
                    antalImporterede);

                // ASSERT:
                // Kildearkivet skal indeholde
                // én original Success-række.
                Assert.HasCount(
                    1,
                    service.HentOriginaleSuccess());

                // ASSERT:
                // Den aktive oversigt skal
                // indeholde ét unikt busbesøg.
                Assert.HasCount(
                    1,
                    service.HentAktiveUnikkeBusbesoeg());

                // ACT:
                // Fjerner den 1. oktober
                // fra den aktive oversigt.
                int antalSlettede =
                    service.SletDriftsdato(
                        new DateTime(2026, 10, 1));

                // ASSERT:
                // Ét busbesøg skal være skjult.
                Assert.AreEqual(
                    1,
                    antalSlettede);

                // ASSERT:
                // Ingen aktive busbesøg
                // skal være tilbage.
                Assert.HasCount(
                    0,
                    service.HentAktiveUnikkeBusbesoeg());

                // ASSERT:
                // Den originale Success-række
                // skal stadig være arkiveret.
                Assert.HasCount(
                    1,
                    service.HentOriginaleSuccess());

                // ASSERT:
                // Den originale CSV-fil
                // skal stadig være arkiveret.
                Assert.HasCount(
                    1,
                    service.HentFiler());

                // ACT:
                // Importerer præcis samme fil igen.
                int antalVedGenimport =
                    service.ImporterFiler(
                        new[] { filsti });

                // ASSERT:
                // Der må ikke oprettes
                // nye kopier af kildeposterne.
                Assert.AreEqual(
                    0,
                    antalVedGenimport);

                // ASSERT:
                // Kildearkivet skal stadig
                // indeholde én Success-række.
                Assert.HasCount(
                    1,
                    service.HentOriginaleSuccess());

                // ASSERT:
                // Den tidligere skjulte driftsdato
                // skal være aktiv igen.
                Assert.HasCount(
                    1,
                    service.HentAktiveUnikkeBusbesoeg());
            }
            finally
            {
                // OPRYDNING:
                // Sletter den midlertidige CSV-fil.
                if (File.Exists(filsti))
                {
                    File.Delete(filsti);
                }
            }
        }

        // TEST 2:
        // Kontrollerer at samme transaktions-ID
        // i to forskellige CSV-filer
        // bevares som originale kilderegistreringer.
        //
        // I statistikken skal transaktionen
        // dog kun tælles som ét busbesøg.
        [TestMethod]
        public void ToKilder_SammeTransaktion_BevarBeggeMenTaelEnGang()
        {
            // ARRANGE:
            // Opretter en midlertidig mappe.
            string mappe = Path.Combine(
                Path.GetTempPath(),
                $"mtc_{Guid.NewGuid():N}");

            Directory.CreateDirectory(mappe);

            try
            {
                // FILSTIER:
                // Opretter to CSV-filnavne.
                string fil1 = Path.Combine(
                    mappe,
                    "02.csv");

                string fil2 = Path.Combine(
                    mappe,
                    "03.csv");

                // OVERSKRIFT:
                // Angiver CSV-kolonnerne.
                string header =
                    "orderTransID,sendstatus,operatorId," +
                    "entranceDateTime,exitDateTime,quantity\n";

                // BUSBESØG:
                // Bussen ankommer den 2. oktober
                // og forlader terminalen den 3. oktober.
                //
                // Driftsdatoen skal være 2. oktober.
                string besoeg =
                    "123,Success,OperatoerA," +
                    "2026-10-02 23:55," +
                    "2026-10-03 00:10,15";

                // FILHÅNDTERING:
                // Første CSV-fil indeholder
                // den gyldige transaktion.
                File.WriteAllText(
                    fil1,
                    header + besoeg);

                // FILHÅNDTERING:
                // Anden CSV-fil indeholder
                // samme transaktion.
                //
                // Derudover er der en Failed-række,
                // som importservicen skal ignorere.
                File.WriteAllText(
                    fil2,
                    header + besoeg + "\n" +
                    "124,Failed,OperatoerA," +
                    "2026-10-03 08:00," +
                    "2026-10-03 08:05,5");

                // OBJEKT:
                // Opretter et tomt kildearkiv.
                CsvKildearkivService service = new();

                // ACT:
                // Importerer begge CSV-filer.
                int antalImporterede =
                    service.ImporterFiler(
                        new[] { fil1, fil2 });

                // ASSERT:
                // Begge originale Success-rækker
                // skal være arkiveret.
                Assert.AreEqual(
                    2,
                    antalImporterede);

                Assert.HasCount(
                    2,
                    service.HentOriginaleSuccess());

                // ASSERT:
                // Kun ét unikt busbesøg
                // må tælles i aktiv statistik.
                Assert.HasCount(
                    1,
                    service.HentAktiveUnikkeBusbesoeg());

                // ASSERT:
                // En transaktion optræder
                // i to forskellige kildefiler.
                Assert.AreEqual(
                    1,
                    service.HentAntalGentagelser());

                // ASSERT:
                // Kontrollerer at driftsdatoen
                // bestemmes af indgangstiden.
                Assert.AreEqual(
                    new DateTime(2026, 10, 2),
                    service
                        .HentAktiveUnikkeBusbesoeg()[0]
                        .Driftsdato);
            }
            finally
            {
                // OPRYDNING:
                // Sletter begge testfiler
                // og den midlertidige mappe.
                if (Directory.Exists(mappe))
                {
                    Directory.Delete(
                        mappe,
                        true);
                }
            }
        }
    }
}
