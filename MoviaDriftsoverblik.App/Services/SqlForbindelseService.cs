using System;
using Microsoft.Data.SqlClient;

namespace MoviaDriftsoverblik.App.Services
{
    // Håndterer forbindelsen til SQL Server.
    public class SqlForbindelseService
    {
        // Forbindelsesoplysninger til den lokale database.
        private const string ConnectionString =
            "Server=localhost;" +
            "Database=MoviaDriftsoverblikDb;" +
            "Integrated Security=True;" +
            "Encrypt=True;" +
            "TrustServerCertificate=True;" +
            "Connection Timeout=5;";

        // Opretter en databaseforbindelse, som åbnes af den kaldende klasse.
        public SqlConnection OpretForbindelse()
        {
            return new SqlConnection(ConnectionString);
        }

        // Kontrollerer forbindelsen og henter navnet på den aktive database.
        public string HentAktivDatabase()
        {
            using SqlConnection forbindelse = OpretForbindelse();

            forbindelse.Open();

            const string sql = "SELECT DB_NAME();";

            using SqlCommand kommando =
                new SqlCommand(sql, forbindelse);

            object? resultat = kommando.ExecuteScalar();

            if (resultat == null || resultat == DBNull.Value)
            {
                throw new InvalidOperationException(
                    "Databasen returnerede ikke et navn.");
            }

            return resultat.ToString()!;
        }
    }
}