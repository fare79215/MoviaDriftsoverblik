using System;
using System.Data;
using Microsoft.Data.SqlClient;
using MoviaDriftsoverblik.App.Models;

namespace MoviaDriftsoverblik.App.Repositories
{
    // Gemmer Success-registreringer i SQL Server.
    public class CsvSuccessRegistreringRepository
    {
        public int GemRegistrering(
            int csvKildeFilId,
            Busbesoeg besoeg,
            SqlConnection forbindelse,
            SqlTransaction transaktion)
        {
            ArgumentNullException.ThrowIfNull(besoeg);
            ArgumentNullException.ThrowIfNull(forbindelse);
            ArgumentNullException.ThrowIfNull(transaktion);

            // Kontrollerer kildefilens ID.
            if (csvKildeFilId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(csvKildeFilId));
            }

            // Forbindelsen skal være åben og knyttet til transaktionen.
            if (forbindelse.State != ConnectionState.Open ||
                transaktion.Connection != forbindelse)
            {
                throw new InvalidOperationException(
                    "Forbindelsen skal være åben og tilhøre transaktionen.");
            }

            // Kontrollerer operatørkoden.
            if (string.IsNullOrWhiteSpace(besoeg.OperatoerKode) ||
                besoeg.OperatoerKode.Length > 100)
            {
                throw new ArgumentException(
                    "Ugyldig operatørkode.", nameof(besoeg));
            }

            // Validerer registreringens oplysninger.
            if ((besoeg.TransaktionsId?.Length ?? 0) > 100 ||
                besoeg.Opholdsminutter < 0 ||
                besoeg.Udgangstid < besoeg.Indgangstid)
            {
                throw new ArgumentException(
                    "Ugyldige registreringsdata.", nameof(besoeg));
            }

            // Manglende original udgangstid gemmes som NULL.
            DateTime? udgangOriginal = besoeg.ErUdgangstidBeregnet
                ? null
                : besoeg.Udgangstid;

            const string sql = @"
                INSERT INTO dbo.CsvSuccessRegistrering
                (
                    CsvKildeFilId,
                    TransaktionsId,
                    OperatoerKode,
                    Indgangstid,
                    UdgangstidOriginal,
                    UdgangstidKontrolleret,
                    Opholdsminutter,
                    ErUdgangstidBeregnet
                )
                OUTPUT INSERTED.Id
                VALUES
                (
                    @CsvKildeFilId,
                    @TransaktionsId,
                    @OperatoerKode,
                    @Indgangstid,
                    @UdgangstidOriginal,
                    @UdgangstidKontrolleret,
                    @Opholdsminutter,
                    @ErUdgangstidBeregnet
                );";

            using SqlCommand kommando =
                new SqlCommand(sql, forbindelse, transaktion);

            // Tilføjer registreringens værdier som SQL-parametre.
            kommando.Parameters.Add(
                "@CsvKildeFilId", SqlDbType.Int)
                .Value = csvKildeFilId;

            kommando.Parameters.Add(
                "@TransaktionsId", SqlDbType.NVarChar, 100)
                .Value = string.IsNullOrWhiteSpace(besoeg.TransaktionsId)
                    ? DBNull.Value
                    : besoeg.TransaktionsId;

            kommando.Parameters.Add(
                "@OperatoerKode", SqlDbType.NVarChar, 100)
                .Value = besoeg.OperatoerKode;

            kommando.Parameters.Add(
                "@Indgangstid", SqlDbType.DateTime2)
                .Value = besoeg.Indgangstid;

            kommando.Parameters.Add(
                "@UdgangstidOriginal", SqlDbType.DateTime2)
                .Value = (object?)udgangOriginal ?? DBNull.Value;

            kommando.Parameters.Add(
                "@UdgangstidKontrolleret", SqlDbType.DateTime2)
                .Value = besoeg.Udgangstid;

            kommando.Parameters.Add(
                "@Opholdsminutter", SqlDbType.Int)
                .Value = besoeg.Opholdsminutter;

            kommando.Parameters.Add(
                "@ErUdgangstidBeregnet", SqlDbType.Bit)
                .Value = besoeg.ErUdgangstidBeregnet;

            // Henter ID'et på den nye registrering.
            object? resultat = kommando.ExecuteScalar();

            if (resultat == null || resultat == DBNull.Value)
            {
                throw new InvalidOperationException(
                    "SQL Server returnerede ikke et registrerings-ID.");
            }

            return Convert.ToInt32(resultat);
        }
    }
}