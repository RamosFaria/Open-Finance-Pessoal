namespace OpenFinance.Api.Data;

// No SQLite, o EF Core salva decimal como texto (o que quebra SUM/ORDER BY no SQL).
// Guardamos valores monetários em centavos (long) e convertemos na entrada/saída.
public static class Money
{
    public static long ToCents(decimal value) =>
        (long)Math.Round(value * 100m, 0, MidpointRounding.AwayFromZero);

    public static long? ToCents(decimal? value) =>
        value is null ? null : ToCents(value.Value);

    public static decimal FromCents(long cents) => cents / 100m;

    public static decimal? FromCents(long? cents) =>
        cents is null ? null : FromCents(cents.Value);
}
