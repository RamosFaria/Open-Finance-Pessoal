using System.ComponentModel.DataAnnotations;

namespace OpenFinance.Api.Configuration;

// Configuração da Pluggy. ClientId, ClientSecret e ItemIds vêm do .env
// (CLIENT_ID, CLIENT_SECRET, ITEM_IDS) ou das chaves ASP.NET equivalentes.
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

    // IDs das conexões. No acesso pessoal a API não lista os itens: cada pessoa informa os próprios itemIds.
    public List<string> ItemIds { get; init; } = [];
}
