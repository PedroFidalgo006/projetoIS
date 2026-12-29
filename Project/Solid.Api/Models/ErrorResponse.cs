using System.Text.Json.Serialization;

namespace Solid.Api.Models;

/// <summary>Formato das respostas de erro da API.</summary>
public class ErrorResponse
{
    /// <summary>Mensagem que explica o erro.</summary>
    [JsonPropertyName("error")]
    public string Error { get; set; } = "";
}