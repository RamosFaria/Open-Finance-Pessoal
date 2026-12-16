namespace OpenFinance.Api.Services;

public static class Masking
{
    // Mostra só os 4 últimos caracteres do número da conta ou do cartão.
    public static string? MaskNumber(string? number)
    {
        if (string.IsNullOrEmpty(number))
        {
            return null;
        }

        return number.Length <= 4 ? "****" : $"****{number[^4..]}";
    }
}
