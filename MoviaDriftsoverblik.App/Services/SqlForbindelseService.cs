
using System;

// Giver adgang til ADO.NET-klasserne
// til kommunikation med SQL Server.
using Microsoft.Data.SqlClient;

namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Har ansvaret for at oprette
    // forbindelser til vores SQL-database.
    public class SqlForbindelseService
    {
        // CONNECTION STRING:
        // Indeholder oplysninger om,
        // hvilken SQL Server og database
        // vores program skal bruge.
        //
        // private:
        // Kan kun bruges inde i klassen.
        //
        // const:
        // Værdien kan ikke ændres under kørslen.
        private const string ConnectionString =
            "Server=localhost;" +
            "Database=MoviaDriftsoverblikDb;" +
            "Integrated Security=True;" +
            "Encrypt=True;" +
            "TrustServerCertificate=True;" +
            "Connection Timeout=5;";

        // METODE:
        // Opretter et SqlConnection-objekt.
        //
        // Metoden åbner ikke forbindelsen.
        // Det gør den klasse, som bruger objektet.
        public SqlConnection OpretForbindelse()
        {
            // new opretter et nyt objekt.
            //
            // ConnectionString fortæller,
            // hvilken database objektet
            // skal kunne forbinde til.
            return new SqlConnection(ConnectionString);
        }

        // METODE:
        // Tester forbindelsen til SQL Server
        // og returnerer navnet på databasen.
        public string HentAktivDatabase()
        {
            // USING:
            // Sørger for, at forbindelsen
            // bliver frigivet efter brug.
            using SqlConnection forbindelse =
                OpretForbindelse();

            // Åbner forbindelsen til databasen.
            forbindelse.Open();

            // SQL:
            // DB_NAME() returnerer navnet
            // på den aktive database.
            const string sql = "SELECT DB_NAME();";

            // SQLCOMMAND:
            // Opretter en SQL-kommando,
            // som skal udføres på forbindelsen.
            using SqlCommand kommando =
                new SqlCommand(sql, forbindelse);

            // EXECUTESCALAR:
            // Returnerer én enkelt værdi
            // fra SQL-forespørgslen.
            object? resultat =
                kommando.ExecuteScalar();

            // FEJLHÅNDTERING:
            // Kontrollerer om SQL Server
            // faktisk returnerede et databasenavn.
            if (resultat == null ||
                resultat == DBNull.Value)
            {
                throw new InvalidOperationException(
                    "Databasen returnerede ikke et navn.");
            }

            // Returnerer databasenavnet som tekst.
            return resultat.ToString()!;
        }
    }
}
