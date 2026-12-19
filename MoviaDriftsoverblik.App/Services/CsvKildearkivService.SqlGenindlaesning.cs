using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // Håndterer genindlæsning af arkiverede CSV-filer fra SQL Server.
    public partial class CsvKildearkivService
    {
        // Returnerer antallet af nye filer, der er indlæst i hukommelsen.
        public int IndlaesArkiveredeFiler(
            IEnumerable<ArkiveretCsvFil> filer)
        {
            ArgumentNullException.ThrowIfNull(filer);

            Dictionary<string, ArkiveretCsvFil> nyeFiler =
                new(StringComparer.Ordinal);

            Dictionary<string, Busbesoeg> kendteTransaktioner =
                new(StringComparer.Ordinal);

            // Registrerer eksisterende transaktions-ID'er.
            foreach (Busbesoeg besoeg in HentOriginaleSuccess())
            {
                string? id = besoeg.TransaktionsId;

                if (!string.IsNullOrWhiteSpace(id))
                {
                    kendteTransaktioner.TryAdd(id, besoeg);
                }
            }

            foreach (ArkiveretCsvFil fil in filer)
            {
                if (fil is null)
                {
                    throw new ArgumentException(
                        "Listen indeholder en ugyldig kildefil.",
                        nameof(filer));
                }

                // Kontrollerer at filens indhold svarer til det gemte fingeraftryk.
                string beregnetHash = Convert.ToHexString(
                    SHA256.HashData(fil.HentOriginaltIndhold()));

                if (!string.Equals(
                    beregnetHash,
                    fil.Fingeraftryk,
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"SHA256 stemmer ikke for filen {fil.Filnavn}.");
                }

                // Spring filer over, der allerede er indlæst.
                if (_filer.ContainsKey(beregnetHash) ||
                    nyeFiler.ContainsKey(beregnetHash))
                {
                    continue;
                }

                // Kontrollerer transaktionerne og bevarer de originale registreringer.
                foreach (Busbesoeg besoeg in fil.SuccessRegistreringer)
                {
                    if (besoeg is null)
                    {
                        throw new InvalidOperationException(
                            $"Filen {fil.Filnavn} indeholder et ugyldigt busbesøg.");
                    }

                    string? id = besoeg.TransaktionsId;

                    if (string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    if (kendteTransaktioner.TryGetValue(
                        id, out Busbesoeg? kendt))
                    {
                        if (!ErSammeTransaktion(kendt, besoeg))
                        {
                            throw new InvalidOperationException(
                                $"Modstridende oplysninger for transaktions-ID {id}.");
                        }
                    }
                    else
                    {
                        kendteTransaktioner.Add(id, besoeg);
                    }
                }

                nyeFiler.Add(beregnetHash, fil);
            }

            // Tilføjer først filerne, når alle kontroller er gennemført.
            foreach (var fil in nyeFiler)
            {
                _filer.Add(fil.Key, fil.Value);
            }

            return nyeFiler.Count;
        }
    }
}