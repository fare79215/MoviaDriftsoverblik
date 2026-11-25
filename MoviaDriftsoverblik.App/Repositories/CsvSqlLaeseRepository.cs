
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using MoviaDriftsoverblik.App.Models;
using MoviaDriftsoverblik.App.Services;

namespace MoviaDriftsoverblik.App.Repositories
{
    // Læser originale CSV-filer og deres Success-registreringer fra SQL.
    // Denne klasse ændrer ikke noget i databasen.
    public class CsvSqlLaeseRepository
    {
        private readonly SqlForbindelseService _sqlForbindelse;

        public CsvSqlLaeseRepository(SqlForbindelseService sqlForbindelse)
        {
            _sqlForbindelse = sqlForbindelse
                ?? throw new ArgumentNullException(nameof(sqlForbindelse));
        }

        // Genskaber ArkiveretCsvFil-objekter fra de permanent gemte data.
        public List<ArkiveretCsvFil> HentAlleArkiveredeFiler()
        {
            using SqlConnection forbindelse = _sqlForbindelse.OpretForbindelse();
            forbindelse.Open();

            // Først læser vi selve kildefilerne med deres originale bytes.
            var filer = new List<(int Id, string Navn, string Hash, byte[] Bytes)>();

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

                    // Kontrollerer, at originalfilens indhold er uændret.
                    string beregnetHash = Convert.ToHexString(SHA256.HashData(bytes));
                    if (!string.Equals(hash, beregnetHash,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(
                            $"Filens SHA256 stemmer ikke: {navn} (Id {id}).");
                    }

                    filer.Add((id, navn, hash, bytes));
                }
            }

            // Opretter en tom registreringsliste for hver kildefil.
            Dictionary<int, List<Busbesoeg>> successPrFil = new();
            foreach (var fil in filer)
                successPrFil.Add(fil.Id, new List<Busbesoeg>());

            // Derefter læser vi Success-rækkerne med deres filrelation.
            const string successSql = @"
                SELECT CsvKildeFilId, TransaktionsId, OperatoerKode,
                       Indgangstid, UdgangstidKontrolleret,
                       Opholdsminutter, ErUdgangstidBeregnet
                FROM dbo.CsvSuccessRegistrering
                ORDER BY CsvKildeFilId, Id;";

            using (SqlCommand kommando = new(successSql, forbindelse))
            using (SqlDataReader laeser = kommando.ExecuteReader())
            {
                while (laeser.Read())
                {
                    int kildeFilId = laeser.GetInt32(0);

                    if (!successPrFil.TryGetValue(kildeFilId, out var liste))
                        throw new InvalidOperationException(
                            $"Success-rækken henviser til ukendt fil-ID {kildeFilId}.");

                    Busbesoeg besoeg = new()
                    {
                        // SQL NULL omsættes til tomt transaktions-ID.
                        TransaktionsId = laeser.IsDBNull(1)
                            ? string.Empty : laeser.GetString(1),
                        OperatoerKode = laeser.GetString(2),
                        Indgangstid = laeser.GetDateTime(3),
                        Udgangstid = laeser.GetDateTime(4),
                        Opholdsminutter = laeser.GetInt32(5),
                        ErUdgangstidBeregnet = laeser.GetBoolean(6)
                        // Driftsdato beregnes af Busbesoeg ud fra Indgangstid.
                    };

                    liste.Add(besoeg);
                }
            }

            // Samler kildefilen med netop dens egne Success-rækker.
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
