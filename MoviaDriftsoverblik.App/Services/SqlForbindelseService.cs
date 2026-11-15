
using System;
using Microsoft.Data.SqlClient;

// NAMESPACE:
// Samler vores serviceklasser.
namespace MoviaDriftsoverblik.App.Services
{
    // KLASSE:
    // Håndterer forbindelsen til SQL Server.
    public class SqlForbindelseService
    {
        // CONNECTION STRING:
        // Angiver SQL Server og databasen.
        // Vi bruger Windows Authentication.
        //
        // TrustServerCertificate=True anvendes
        // kun i vores lokale udviklingsmiljø.
        private const string ConnectionString =
            "Server=localhost;" +
            "Database=MoviaDriftsoverblikDb;" +
            "Integrated Security=True;" +
            "Encrypt=True;" +
            "TrustServerCertificate=True;" +
            "Connection Timeout=5;";

        // METODE:
        // Tester forbindelsen til databasen.
        public string HentAktivDatabase()
        {
            // Opretter forbindelsesobjektet.
            using SqlConnection forbindelse =
                new SqlConnection(ConnectionString);

            // Åbner forbindelsen til SQL Server.
            forbindelse.Open();

            // Opretter en SQL-kommando.
            using SqlCommand kommando =
                new SqlCommand(
                    "SELECT DB_NAME();",
                    forbindelse);

            // Udfører SQL-kommandoen og
            // henter den første værdi.
            object? resultat =
                kommando.ExecuteScalar();

            // Kontrollerer at vi fik et resultat.
            if (resultat == null ||
                resultat == DBNull.Value)
            {
                throw new InvalidOperationException(
                    "Databasen returnerede ikke et navn.");
            }

            // Returnerer databasens navn.
            return resultat.ToString()!;
        }
    }
}
