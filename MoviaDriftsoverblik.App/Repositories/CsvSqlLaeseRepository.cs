using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App.Repositories
{
    // Henter arkiverede CSV-filer og tilhørende registreringer fra SQL Server.
    public class CsvSqlLaeseRepository
    {
        private readonly SqlForbindelseService _sqlForbindelse;

        public CsvSqlLaeseRepository(SqlForbindelseService sqlForbindelse)
        {
            _sqlForbindelse = sqlForbindelse
                ?? throw new ArgumentNullException(nameof(sqlForbindelse));
        }

        // Genskaber de arkiverede CSV-filer med deres busbesøg.
        public List<ArkiveretCsvFil> HentAlleArkiveredeFiler()
        {
            using SqlConnection forbindelse =
                _sqlForbindelse.OpretForbindelse();

            forbindelse.Open();

            var filer = new List<(int Id, string Navn, string Hash, byte[] Bytes)>();

            // Henter de originale kildefiler.
            const string filSql = @"
                SELECT Id, Filnavn, Sha256, Filindhold
                FROM dbo.CsvKildeFil
                ORDER BY Id;";

            using (SqlCommand kommando = new(filSql, forbindelse))
            using (SqlDataReader laeser = kommando.ExecuteReader())
            {
                while (laeser.Read())
                {
                    int id = laeser.GetInt32(0);
                    string navn = laeser.GetString(1);
                    string hash = laeser.GetString(2);
                    byte[] bytes = laeser.GetFieldValue<byte[]>(3);

                    // Kontrollerer filens indhold ved hjælp af SHA256.
                    string beregnetHash =
                        Convert.ToHexString(SHA256.HashData(bytes));

                    if (!string.Equals(
                        hash, beregnetHash, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Filens SHA256 stemmer ikke: {navn} (Id {id}).");
                    }

                    filer.Add((id, navn, hash, bytes));
                }
            }

            // Opretter en liste over busbesøg for hver kildefil.
            Dictionary<int, List<Busbesoeg>> successPrFil = new();

            foreach (var fil in filer)
            {
                successPrFil.Add(fil.Id, new List<Busbesoeg>());
            }

            // Henter Success-registreringerne fra databasen.
            const string successSql = @"
                SELECT CsvKildeFilId,
                       TransaktionsId,
                       OperatoerKode,
                       Indgangstid,
                       UdgangstidKontrolleret,
                       Opholdsminutter,
                       ErUdgangstidBeregnet
                FROM dbo.CsvSuccessRegistrering
                ORDER BY CsvKildeFilId, Id;";

            using (SqlCommand kommando = new(successSql, forbindelse))
            using (SqlDataReader laeser = kommando.ExecuteReader())
            {
                while (laeser.Read())
                {
                    int kildeFilId = laeser.GetInt32(0);

                    if (!successPrFil.TryGetValue(kildeFilId, out var liste))
                    {
                        throw new InvalidOperationException(
                            $"Success-rækken henviser til ukendt fil-ID {kildeFilId}.");
                    }

                    // Opretter et busbesøg ud fra registreringen.
                    Busbesoeg besoeg = new()
                    {
                        TransaktionsId = laeser.IsDBNull(1)
                            ? string.Empty
                            : laeser.GetString(1),

                        OperatoerKode = laeser.GetString(2),
                        Indgangstid = laeser.GetDateTime(3),
                        Udgangstid = laeser.GetDateTime(4),
                        Opholdsminutter = laeser.GetInt32(5),
                        ErUdgangstidBeregnet = laeser.GetBoolean(6)
                    };

                    liste.Add(besoeg);
                }
            }

            // Samler hver kildefil med dens tilhørende busbesøg.
            List<ArkiveretCsvFil> resultat = new();

            foreach (var fil in filer)
            {
                resultat.Add(new ArkiveretCsvFil(
                    fil.Navn,
                    fil.Hash,
                    fil.Bytes,
                    successPrFil[fil.Id]));
            }

            return resultat;
        }
    }
}