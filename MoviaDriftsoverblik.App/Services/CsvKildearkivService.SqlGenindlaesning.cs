
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Services
{
    // Udvider vores eksisterende kildearkiv med SQL-indlæsning.
    public partial class CsvKildearkivService
    {
        // Indlæser gemte kildefiler uden at genimportere CSV.
        // Returnerer antal NYE filer i hukommelsen.
        public int IndlaesArkiveredeFiler(
            IEnumerable<ArkiveretCsvFil> filer)
        {
            ArgumentNullException.ThrowIfNull(filer);

            // Nye filer samles først, så hele listen
            // kan kontrolleres inden indlæsning.
            Dictionary<string, ArkiveretCsvFil> nyeFiler =
                new(StringComparer.Ordinal);

            Dictionary<string, Busbesoeg> kendteTransaktioner =
                new(StringComparer.Ordinal);

            // Registrerer eksisterende transaktions-ID'er.
            foreach (Busbesoeg besoeg in HentOriginaleSuccess())
            {
                string? id = besoeg.TransaktionsId;

                if (!string.IsNullOrWhiteSpace(id))
                    kendteTransaktioner.TryAdd(id, besoeg);
            }

            foreach (ArkiveretCsvFil fil in filer)
            {
                if (fil is null)
                    throw new ArgumentException(
                        "Listen indeholder en ugyldig kildefil.",
                        nameof(filer));

                // Kontrollerer filens originale bytes.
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

                // Spring over, hvis filen allerede er indlæst.
                if (_filer.ContainsKey(beregnetHash) ||
                    nyeFiler.ContainsKey(beregnetHash))
                    continue;

                // Kontrollerer transaktions-ID'er uden
                // at fjerne originale Success-rækker.
                foreach (Busbesoeg besoeg in fil.SuccessRegistreringer)
                {
                    if (besoeg is null)
                        throw new InvalidOperationException(
                            $"Filen {fil.Filnavn} indeholder et ugyldigt busbesøg.");

                    string? id = besoeg.TransaktionsId;

                    if (string.IsNullOrWhiteSpace(id))
                        continue;

                    if (kendteTransaktioner.TryGetValue(
                        id, out Busbesoeg? kendt))
                    {
                        if (!ErSammeTransaktion(kendt, besoeg))
                            throw new InvalidOperationException(
                                $"Modstridende oplysninger for transaktions-ID {id}.");
                    }
                    else
                    {
                        kendteTransaktioner.Add(id, besoeg);
                    }
                }

                nyeFiler.Add(beregnetHash, fil);
            }

            // Først efter kontrollen tilføjes de nye filer.
            foreach (var fil in nyeFiler)
                _filer.Add(fil.Key, fil.Value);

            return nyeFiler.Count;
        }
    }
}
