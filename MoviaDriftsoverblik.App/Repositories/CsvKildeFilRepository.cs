
using System;

// Giver adgang til SQL Server gennem ADO.NET.
using Microsoft.Data.SqlClient;

// Giver adgang til vores SQL-forbindelsesservice.
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App.Repositories
{
    // REPOSITORY PATTERN:
    // Klassen samler databaseadgangen
    // til tabellen dbo.CsvKildeFil.
    //
    // På denne måde holder vi SQL-koden
    // adskilt fra vores WPF-brugergrænseflade.
    public class CsvKildeFilRepository
    {
        // FELT:
        // Gemmer forbindelsesservicen.
        private readonly SqlForbindelseService _sqlForbindelse;

        // CONSTRUCTOR:
        // Modtager den service, som skal bruges
        // til at oprette databaseforbindelser.
        public CsvKildeFilRepository(
            SqlForbindelseService sqlForbindelse)
        {
            // Kontrollerer at servicen ikke er null.
            _sqlForbindelse = sqlForbindelse
                ?? throw new ArgumentNullException(
                    nameof(sqlForbindelse));
        }

        // METODE:
        // Returnerer antallet af CSV-filer,
        // som er gemt i SQL Server.
        public int HentAntalArkiveredeFiler()
        {
            // Opretter en databaseforbindelse.
            //
            // using frigiver forbindelsen
            // automatisk efter brug.
            using SqlConnection forbindelse =
                _sqlForbindelse.OpretForbindelse();

            // Åbner forbindelsen til SQL Server.
            forbindelse.Open();

            // SQL:
            // Tæller rækker i kildefiltabellen.
            //
            // SELECT ændrer ikke databasen.
            const string sql =
                "SELECT COUNT(*) FROM dbo.CsvKildeFil;";

            // Opretter SQL-kommandoen.
            using SqlCommand kommando =
                new SqlCommand(sql, forbindelse);

            // Henter én værdi fra databasen.
            object? resultat = kommando.ExecuteScalar();

            // Konverterer antallet til int.
            return Convert.ToInt32(resultat);
        }
    }
}
