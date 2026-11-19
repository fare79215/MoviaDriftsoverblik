
using System;

// Giver adgang til at læse filer fra computeren.
using System.IO;

// Giver adgang til SHA256, som beregner
// en digital kontrolværdi af filindholdet.
using System.Security.Cryptography;

// Giver adgang til SQL Server via ADO.NET.
using Microsoft.Data.SqlClient;

// Giver adgang til vores SQL-forbindelsesservice.
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App.Repositories
{
    // REPOSITORY PATTERN:
    //
    // Denne klasse har ansvar for databaseadgang
    // til tabellen dbo.CsvKildeFil.
    //
    // Vi holder SQL-koden adskilt fra MainWindow,
    // så brugergrænsefladen ikke selv skal
    // oprette og udføre SQL-kommandoer.
    public class CsvKildeFilRepository
    {
        // PRIVAT FELT:
        //
        // Indeholder vores forbindelsesservice.
        //
        // readonly betyder, at feltet ikke kan
        // tildeles en ny værdi efter konstruktøren.
        private readonly SqlForbindelseService
            _sqlForbindelse;


        // CONSTRUCTOR:
        //
        // Modtager den service, som skal oprette
        // forbindelsen til SQL Server.
        //
        // Dette kaldes constructor injection.
        public CsvKildeFilRepository(
            SqlForbindelseService sqlForbindelse)
        {
            // Kontrollerer, at vi har modtaget
            // en gyldig forbindelsesservice.
            _sqlForbindelse = sqlForbindelse
                ?? throw new ArgumentNullException(
                    nameof(sqlForbindelse));
        }


        // METODE 1 – SELECT:
        //
        // Henter antallet af originale CSV-filer,
        // som allerede er gemt i databasen.
        //
        // Metoden ændrer ikke nogen data.
        public int HentAntalArkiveredeFiler()
        {
            // Opretter SQL-forbindelsen.
            //
            // using sørger for, at forbindelsen
            // bliver frigivet efter brug.
            using SqlConnection forbindelse =
                _sqlForbindelse.OpretForbindelse();

            // Åbner forbindelsen til SQL Server.
            forbindelse.Open();

            // SELECT:
            //
            // COUNT(*) tæller alle rækker
            // i tabellen dbo.CsvKildeFil.
            const string sql =
                "SELECT COUNT(*) FROM dbo.CsvKildeFil;";

            // Opretter en SQL-kommando.
            using SqlCommand kommando =
                new SqlCommand(sql, forbindelse);

            // ExecuteScalar henter én værdi.
            object? resultat =
                kommando.ExecuteScalar();

            // Konverterer resultatet til int.
            return Convert.ToInt32(resultat);
        }


        // METODE 2 – INSERT:
        //
        // Gemmer en original CSV-fil i SQL Server.
        //
        // Vi gemmer:
        // 1. Filnavnet.
        // 2. SHA256 af filens indhold.
        // 3. Filens originale bytes.
        //
        // Metoden returnerer filens database-ID.
        //
        // Hvis filindholdet allerede er arkiveret,
        // returnerer vi det eksisterende ID.
        public int GemOriginalCsvFil(string filsti)
        {
            // VALIDERING:
            //
            // En filsti må ikke være null,
            // tom eller kun bestå af mellemrum.
            if (string.IsNullOrWhiteSpace(filsti))
            {
                throw new ArgumentException(
                    "Du skal angive en gyldig filsti.",
                    nameof(filsti));
            }

            // FILKONTROL:
            //
            // Kontrollerer, at filen findes.
            if (!File.Exists(filsti))
            {
                throw new FileNotFoundException(
                    "CSV-filen blev ikke fundet.",
                    filsti);
            }

            // FILNAVN:
            //
            // Path.GetFileName fjerner mapperne
            // og beholder selve filnavnet.
            string filnavn = Path.GetFileName(filsti);

            // DATABASEKRAV:
            //
            // Kolonnen Filnavn er NVARCHAR(260).
            // Derfor må navnet højst være
            // 260 tegn langt.
            if (filnavn.Length > 260)
            {
                throw new ArgumentException(
                    "Filnavnet må højst være 260 tegn.",
                    nameof(filsti));
            }

            // ORIGINALE BYTES:
            //
            // File.ReadAllBytes læser hele filen
            // præcis som den ligger på disken.
            //
            // Vi ændrer ikke filens indhold.
            byte[] filindhold =
                File.ReadAllBytes(filsti);

            // SHA256:
            //
            // Beregner en kontrolværdi
            // på baggrund af filens bytes.
            //
            // Convert.ToHexString omdanner
            // kontrolværdien til 64 hextegn.
            string sha256 =
                Convert.ToHexString(
                    SHA256.HashData(filindhold));

            // OPRET FORBINDELSE:
            //
            // Opretter og åbner forbindelsen
            // til vores SQL Server-database.
            using SqlConnection forbindelse =
                _sqlForbindelse.OpretForbindelse();

            forbindelse.Open();


            // TRIN A – UNDERSØG OM FILEN FINDES:
            //
            // Vi søger på SHA256, ikke filnavnet.
            //
            // To filer kan godt have samme navn,
            // selvom indholdet er forskelligt.
            const string findSql =
                "SELECT Id " +
                "FROM dbo.CsvKildeFil " +
                "WHERE Sha256 = @Sha256;";

            using (SqlCommand findKommando =
                new SqlCommand(findSql, forbindelse))
            {
                // SQL-PARAMETER:
                //
                // Parameteren indeholder den
                // beregnede SHA256-værdi.
                //
                // Char(64) svarer til
                // kolonnens datatype i SQL.
                findKommando.Parameters.Add(
                    "@Sha256",
                    System.Data.SqlDbType.Char,
                    64).Value = sha256;

                // ExecuteScalar returnerer
                // et eksisterende ID eller null.
                object? eksisterendeId =
                    findKommando.ExecuteScalar();

                // Hvis filen allerede findes,
                // bruger vi det eksisterende ID.
                if (eksisterendeId != null &&
                    eksisterendeId != DBNull.Value)
                {
                    return Convert.ToInt32(
                        eksisterendeId);
                }
            }


            // TRIN B – GEM NY CSV-FIL:
            //
            // INSERT opretter en ny række.
            //
            // OUTPUT INSERTED.Id returnerer
            // det ID, som SQL Server opretter.
            //
            // ImporteretDenUtc bliver automatisk
            // udfyldt af databasens DEFAULT-regel.
            const string insertSql =
                "INSERT INTO dbo.CsvKildeFil " +
                "(Filnavn, Sha256, Filindhold) " +
                "OUTPUT INSERTED.Id " +
                "VALUES " +
                "(@Filnavn, @Sha256, @Filindhold);";

            using SqlCommand insertKommando =
                new SqlCommand(insertSql, forbindelse);

            // PARAMETER 1:
            //
            // Gemmer filnavnet som NVARCHAR(260).
            insertKommando.Parameters.Add(
                "@Filnavn",
                System.Data.SqlDbType.NVarChar,
                260).Value = filnavn;

            // PARAMETER 2:
            //
            // Gemmer SHA256 som CHAR(64).
            insertKommando.Parameters.Add(
                "@Sha256",
                System.Data.SqlDbType.Char,
                64).Value = sha256;

            // PARAMETER 3:
            //
            // Gemmer hele det originale filindhold.
            //
            // VarBinary med længden -1 betyder
            // VARBINARY(MAX) i SQL Server.
            insertKommando.Parameters.Add(
                "@Filindhold",
                System.Data.SqlDbType.VarBinary,
                -1).Value = filindhold;

            // UDFØR INSERT:
            //
            // SQL Server indsætter en række
            // og returnerer det nye ID.
            object? nytId =
                insertKommando.ExecuteScalar();

            // FEJLHÅNDTERING:
            //
            // Vi forventer altid et nyt ID,
            // når INSERT lykkes.
            if (nytId == null ||
                nytId == DBNull.Value)
            {
                throw new InvalidOperationException(
                    "SQL Server returnerede ikke et fil-ID.");
            }

            // Returnerer ID'et på den
            // netop arkiverede CSV-fil.
            return Convert.ToInt32(nytId);
        }
    }
}
