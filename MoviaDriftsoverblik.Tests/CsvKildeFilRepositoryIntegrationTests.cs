
using System;

// Giver adgang til SQL-datatyper.
using System.Data;

// Giver adgang til at oprette, læse og slette filer.
using System.IO;

// Giver adgang til SHA256.
using System.Security.Cryptography;

// Giver adgang til tekstkodning.
using System.Text;

// Giver adgang til SQL Server via ADO.NET.
using Microsoft.Data.SqlClient;

// Giver adgang til MSTest.
using Microsoft.VisualStudio.TestTools.UnitTesting;

// Giver adgang til vores egne klasser.
using MoviaDriftsoverblik.App.Repositories;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.Tests
{
    // TESTCLASS:
    //
    // Fortæller MSTest, at denne klasse
    // indeholder automatiserede tests.
    //
    // Vi tester vores SQL Repository
    // mod den rigtige lokale SQL-database.
    [TestClass]
    public class CsvKildeFilRepositoryIntegrationTests
    {
        // TEST 1:
        //
        // Kontrollerer, at vores repository
        // kan oprette forbindelse til SQL Server
        // og hente antallet af arkiverede CSV-filer.
        [TestMethod]
        [TestCategory("Integration")]
        public void HentAntalArkiveredeFiler_SkalKunneLaeseFraSqlServer()
        {
            // Opretter vores SQL-forbindelsesservice.
            SqlForbindelseService sqlService = new();

            // Henter navnet på databasen.
            string databaseNavn =
                sqlService.HentAktivDatabase();

            // Kontrollerer, at vi er forbundet
            // til den rigtige database.
            Assert.AreEqual(
                "MoviaDriftsoverblikDb",
                databaseNavn);

            // Opretter vores repository.
            //
            // Vi sender sqlService ind i
            // repositoryets constructor.
            CsvKildeFilRepository repository =
                new(sqlService);

            // Henter antallet af CSV-filer
            // fra tabellen dbo.CsvKildeFil.
            int antal =
                repository.HentAntalArkiveredeFiler();

            // ASSERT:
            //
            // Første parameter er minimumsgrænsen.
            // Anden parameter er den faktiske værdi.
            //
            // Vi kontrollerer, at antallet
            // er større end eller lig med 0.
            Assert.IsGreaterThanOrEqualTo(
                0,
                antal);
        }


        // TEST 2:
        //
        // Kontrollerer, at en original CSV-fil
        // kan gemmes i SQL Server.
        //
        // Vi kontrollerer også:
        //
        // 1. At filen får et database-ID.
        // 2. At samme fil ikke gemmes to gange.
        // 3. At alle originale bytes bevares.
        // 4. At testdata ryddes op bagefter.
        [TestMethod]
        [TestCategory("Integration")]
        public void GemOriginalCsvFil_SkalBevareOriginaleBytes()
        {
            // GUID:
            //
            // Opretter et unikt filnavn.
            //
            // På den måde bruger vi ikke
            // en af vores rigtige driftsfiler.
            string filnavn =
                $"MTC_TEST_{Guid.NewGuid():N}.csv";

            // FILSTI:
            //
            // Path.GetTempPath() finder Windows'
            // midlertidige mappe.
            //
            // Path.Combine sammensætter mappen
            // og vores filnavn til én sti.
            string filsti = Path.Combine(
                Path.GetTempPath(),
                filnavn);

            // TESTDATA:
            //
            // Opretter et lille CSV-indhold.
            //
            // Dette er kun testdata og ikke
            // rigtige Success-registreringer.
            string csvTekst =
                "TestId;Vaerdi\r\n" +
                $"{Guid.NewGuid():N};Test\r\n";

            // BYTES:
            //
            // Omdanner CSV-teksten til bytes
            // ved hjælp af UTF-8.
            byte[] originaleBytes =
                Encoding.UTF8.GetBytes(csvTekst);

            // SHA256:
            //
            // Beregner en kontrolværdi af
            // filens originale bytes.
            //
            // SHA256.HashData beregner en hash.
            //
            // Convert.ToHexString omdanner
            // resultatet til 64 hextegn.
            string forventetSha256 =
                Convert.ToHexString(
                    SHA256.HashData(originaleBytes));

            // Opretter vores SQL-service.
            SqlForbindelseService sqlService = new();

            // Opretter vores repository.
            CsvKildeFilRepository repository =
                new(sqlService);

            // NULLABLE INT:
            //
            // Her gemmer vi filens database-ID.
            //
            // int? betyder, at variablen
            // også må indeholde null.
            //
            // Vi bruger ID'et til oprydning.
            int? testFilId = null;

            // TRY:
            //
            // Indeholder selve testen.
            try
            {
                // OPRET FIL:
                //
                // Gemmer vores testdata som
                // en midlertidig CSV-fil.
                File.WriteAllBytes(
                    filsti,
                    originaleBytes);


                // SQL INSERT:
                //
                // Kalder repository-metoden,
                // som gemmer den originale fil
                // i tabellen dbo.CsvKildeFil.
                int id =
                    repository.GemOriginalCsvFil(filsti);

                // Gemmer ID'et til oprydning.
                testFilId = id;


                // ASSERT:
                //
                // Kontrollerer, at SQL Server
                // har returneret et ID på mindst 1.
                //
                // VIGTIG RETTELSE:
                //
                // Første argument = minimum (1).
                // Andet argument = faktisk ID.
                Assert.IsGreaterThanOrEqualTo(
                    1,
                    id);


                // GEM SAMME FIL IGEN:
                //
                // Vi kalder repository-metoden
                // endnu en gang med samme fil.
                //
                // Da SHA256 er den samme,
                // skal vi få samme ID tilbage.
                int idAndenGang =
                    repository.GemOriginalCsvFil(filsti);

                // Kontrollerer, at ID'erne
                // er identiske.
                Assert.AreEqual(
                    id,
                    idAndenGang);


                // SQL SELECT:
                //
                // Nu læser vi filens bytes
                // tilbage fra SQL Server.

                // Opretter SQL-forbindelsen.
                using SqlConnection forbindelse =
                    sqlService.OpretForbindelse();

                // Åbner forbindelsen.
                forbindelse.Open();

                // SQL-FORESPØRGSEL:
                //
                // Henter Filindhold fra tabellen
                // dbo.CsvKildeFil.
                //
                // WHERE sikrer, at vi læser
                // den rigtige fil ud fra
                // både database-ID og SHA256.
                const string sql =
                    "SELECT Filindhold " +
                    "FROM dbo.CsvKildeFil " +
                    "WHERE Id = @Id " +
                    "AND Sha256 = @Sha256;";

                // SQLCOMMAND:
                //
                // Opretter forespørgslen.
                using SqlCommand kommando =
                    new(sql, forbindelse);

                // PARAMETER:
                //
                // Sender database-ID'et
                // sikkert til SQL Server.
                kommando.Parameters.Add(
                    "@Id",
                    SqlDbType.Int).Value = id;

                // PARAMETER:
                //
                // Sender filens SHA256
                // sikkert til SQL Server.
                kommando.Parameters.Add(
                    "@Sha256",
                    SqlDbType.Char,
                    64).Value = forventetSha256;


                // EXECUTESCALAR:
                //
                // Henter én værdi fra SQL Server.
                //
                // Her forventer vi et byte-array
                // fra kolonnen Filindhold.
                object? resultat =
                    kommando.ExecuteScalar();

                // ASSERT:
                //
                // Kontrollerer, at SQL Server
                // faktisk returnerede indhold.
                Assert.IsNotNull(
                    resultat,
                    "CSV-filen blev ikke fundet i databasen.");


                // TYPEKONVERTERING:
                //
                // SQL returnerer resultatet
                // som typen object.
                //
                // Vi konverterer det til byte[],
                // så vi kan sammenligne filindholdet.
                byte[] gemteBytes =
                    (byte[])resultat;


                // COLLECTIONASSERT:
                //
                // Sammenligner det originale
                // byte-array med det byte-array,
                // vi har hentet fra SQL Server.
                //
                // Alle bytes skal være identiske.
                CollectionAssert.AreEqual(
                    originaleBytes,
                    gemteBytes,
                    "Filens originale bytes blev ændret.");
            }
            finally
            {
                // FINALLY:
                //
                // Forsøger altid at rydde op,
                // også hvis testen fejler.
                //
                // Vi sletter kun vores egen
                // midlertidige testfil.

                try
                {
                    // Kontrollerer, at vi har
                    // et database-ID til testfilen.
                    if (testFilId.HasValue)
                    {
                        // Opretter SQL-forbindelsen.
                        using SqlConnection forbindelse =
                            sqlService.OpretForbindelse();

                        // Åbner forbindelsen.
                        forbindelse.Open();


                        // SQL DELETE:
                        //
                        // Sletter kun rækken,
                        // hvis ID, filnavn og SHA256
                        // passer til vores testfil.
                        const string sletSql =
                            "DELETE FROM dbo.CsvKildeFil " +
                            "WHERE Id = @Id " +
                            "AND Filnavn = @Filnavn " +
                            "AND Sha256 = @Sha256;";


                        // Opretter SQL-kommandoen.
                        using SqlCommand kommando =
                            new(sletSql, forbindelse);


                        // Sender testfilens ID.
                        kommando.Parameters.Add(
                            "@Id",
                            SqlDbType.Int).Value =
                                testFilId.Value;

                        // Sender testfilens navn.
                        kommando.Parameters.Add(
                            "@Filnavn",
                            SqlDbType.NVarChar,
                            260).Value = filnavn;

                        // Sender testfilens SHA256.
                        kommando.Parameters.Add(
                            "@Sha256",
                            SqlDbType.Char,
                            64).Value = forventetSha256;


                        // EXECUTENONQUERY:
                        //
                        // Udfører DELETE-kommandoen.
                        //
                        // Metoden bruges til SQL,
                        // som ikke returnerer en
                        // tabel med data.
                        kommando.ExecuteNonQuery();
                    }
                }
                finally
                {
                    // FILOPRYDNING:
                    //
                    // Sletter den midlertidige
                    // CSV-testfil fra Windows.
                    if (File.Exists(filsti))
                    {
                        File.Delete(filsti);
                    }
                }
            }
        }
    }
}
