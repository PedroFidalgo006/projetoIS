using System;
using System.Text.Json.Serialization;

namespace Solid.Api.Models;

public class SolidPostRequest
{
    [JsonPropertyName("res-type")]
    public string? TipoRecurso { get; set; }

    public string? Tipo { get; set; }

    [JsonPropertyName("resource-name")]
    public string? Name { get; set; }

    [JsonPropertyName("resource-desc")]
    public string? Description { get; set; }

    [JsonPropertyName("content-type")]
    public string? ContentType { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("evt")]
    public int? Evt { get; set; }

    [JsonPropertyName("endpoint")]
    public string? Endpoint { get; set; }

    [JsonPropertyName("dt-creation")]
    public string? Data_Criacao { get; set; }

    [JsonPropertyName("dt-expiration")]
    public string? Data_Expiracao { get; set; }
}