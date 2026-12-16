using System.ComponentModel.DataAnnotations;

namespace OpenFinance.Api.Configuration;

// Configuração da Pluggy. ClientId, ClientSecret e ItemIds vêm de user-secrets
// ou variáveis de ambiente (Pluggy__ClientId, Pluggy__ClientSecret, Pluggy__ItemIds__0...).
public sealed class PluggyOptions
{
    public const string SectionName = "Pluggy";

    [Required]
    [Url]
    public string BaseUrl { get; init; } = "https://api.pluggy.ai";

    [Required(AllowEmptyStrings = false)]
    public string ClientId { get; init; } = "";

    [Required(AllowEmptyStrings = false)]
    public string ClientSecret { get; init; } = "";

    // IDs das conexões (itens) criadas no Meu Pluggy. A API não lista itens nesse plano.
    public List<string> ItemIds { get; init; } = [];
}
