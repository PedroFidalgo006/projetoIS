using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Solid.Api.Models;
using Solid.Api.utils;
using System.Globalization;
namespace Solid.Api.Controllers;

[ApiController]
public class SolidController : ControllerBase
{
    private readonly SolidDatabase db;

    public SolidController(SolidDatabase db)
    {
        this.db = db;
    }

    private static readonly string[] ResourceTypes = { "application", "channel", "data-record", "subscription" };

        [HttpGet("/api/solid")]
    public IActionResult GetDiscovery([FromHeader(Name = "solid-discovery")] string? discovery)
    {
        if (string.IsNullOrWhiteSpace(discovery))
            return BadRequest("Header 'solid-discovery' em falta.");

        string resType = discovery.Trim().ToLowerInvariant();
        if (!ResourceTypes.Contains(resType))
            return BadRequest($"Valor '{discovery}' inválido para 'solid-discovery'.");

        return Ok(db.Discover(resType));
    }

    [HttpGet("/api/solid/{app}")]
    public IActionResult GetApplication(
        string app,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        if (!string.IsNullOrWhiteSpace(discovery))
        {
            if (db.GetApplication(app) is null)
                return NotFound($"Application '{app}' não encontrada.");

            string resType = discovery.Trim().ToLowerInvariant();
            if (!ResourceTypes.Contains(resType))
                return BadRequest($"Valor '{discovery}' inválido para 'solid-discovery'.");

            if (resType == "application")
                return Ok(new List<string>());

            return Ok(db.Discover(resType, app));
        }

        var application = db.GetApplication(app);
        return application is null
            ? NotFound($"Application '{app}' não encontrada.")
            : Ok(application);
    }

    [HttpPost("/api/solid")]
    public IActionResult CreateApplication([FromBody] JsonElement resource)
    {
        if (resource.ValueKind != JsonValueKind.Object)
            return BadRequest("O corpo tem de ser um objeto JSON.");

        if (!resource.TryGetProperty("res-type", out var resourceType)
            || resourceType.ValueKind != JsonValueKind.String
            || resourceType.GetString() != "application")
            return BadRequest("'res-type' é obrigatório e tem de ser 'application'.");

        string? name = null;
        if (resource.TryGetProperty("resource-name", out var resourceName)
            && resourceName.ValueKind == JsonValueKind.String)
            name = resourceName.GetString();

        string? description = null;
        if (resource.TryGetProperty("resource-desc", out var resourceDescription)
            && resourceDescription.ValueKind == JsonValueKind.String)
            description = resourceDescription.GetString();

        var application = db.CreateApplication(name, description);

        string createdName = (string)application["resource-name"]!;
        return Created($"/api/solid/{Uri.EscapeDataString(createdName)}", application);
    }

    [HttpPut("/api/solid/{app}")]
    public IActionResult UpdateApplication(string app, [FromBody] JsonElement resource)
    {
        if (resource.ValueKind != JsonValueKind.Object)
            return BadRequest("O corpo tem de ser um objeto JSON.");

        if (!resource.TryGetProperty("res-type", out var resourceType)
            || resourceType.ValueKind != JsonValueKind.String
            || resourceType.GetString() != "application")
            return BadRequest("'res-type' é obrigatório e tem de ser 'application'.");

        if (!resource.TryGetProperty("resource-desc", out var resourceDescription))
            return BadRequest("'resource-desc' é obrigatório.");

        string? description;
        if (resourceDescription.ValueKind == JsonValueKind.String)
            description = resourceDescription.GetString();
        else if (resourceDescription.ValueKind == JsonValueKind.Null)
            description = null;
        else
            return BadRequest("'resource-desc' tem de ser uma string ou null.");

        var application = db.UpdateApplication(app, description);
        return application is null
            ? NotFound($"Application '{app}' não encontrada.")
            : Ok(application);
    }

    [HttpDelete("/api/solid/{app}")]
    public IActionResult DeleteApplication(string app)
    {
        return db.DeleteApplication(app)
            ? NoContent()
            : NotFound($"Application '{app}' não encontrada.");
    }

    [HttpGet("/api/solid/{app}/{ch}/subs/{sub}")]
    public IActionResult GetSubscription(
        string app, string ch, string sub,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        var subscription = db.GetSubscription(app, ch, sub);
        if (subscription is null)
            return NotFound($"Subscription '{sub}' não encontrada em /{app}/{ch}.");

        if (!string.IsNullOrWhiteSpace(discovery))
            return Ok(Array.Empty<string>());

        return Ok(subscription);
    }

    [HttpDelete("/api/solid/{app}/{ch}/subs/{sub}")]
    public IActionResult DeleteSubscription(string app, string ch, string sub)
    {
        return db.DeleteSubscription(app, ch, sub)
            ? NoContent() // 204
            : NotFound($"Subscription '{sub}' não encontrada em /{app}/{ch}.");
    }

    //api/solid/{app}/{ch}/{dr}              obter data-record / discovery (devolve []) PEDRO
    [HttpGet("api/solid/{app}/{ch}/{dr}")]
    public IActionResult GetDataRecordOrDiscovery(string app, string ch, string dr)
    {
        var dataRecord = db.GetDataRecord(app, ch, dr);
        return dataRecord is null
            ? NotFound($"DataRecord '{dr}' não encontrado em /{app}/{ch}.")
            : Ok(dataRecord);
    }

    // api/solid/{app}/{ch}                   criar data-record ou subscription (pelo res-type) PEDRO
    [HttpPost("api/solid/{app}/{ch}")]
    public IActionResult PostDataRecordOrSubscription(string app, string ch, [FromBody] SolidPostRequest? postRequest)
    {
        string? rawResType = postRequest?.TipoRecurso ?? postRequest?.Tipo;

        if (postRequest is null || string.IsNullOrWhiteSpace(rawResType))
            return BadRequest(new { error = "A propriedade 'res-type' é obrigatória." });

        string resType = rawResType.Trim().ToLowerInvariant();
        if (resType is not ("data-record" or "subscription"))
            return BadRequest(new { error = $"Valor '{rawResType}' inválido para 'res-type'. Use 'data-record' ou 'subscription'." });

        // 1. Validar e normalizar o dt-expiration (opcional; vazio = sem expiração)
        if (!TryNormalizeExpiration(postRequest.Data_Expiracao, out string dtExpiration))
            return BadRequest(new
            {
                error = "A propriedade 'dt-expiration' deve estar vazia ou no formato ISO 8601 (ex: 2026-11-28T14:30:00 ou 2026-11-28T14:30:00Z)."
            });

        // 2. Verificar se a application e o channel existem
        var channel = db.FindChannel(app, ch);
        if (channel is null)
            return NotFound(new { error = $"Canal '{ch}' não encontrado na aplicação '{app}'." });

        // 3. Criar DATA-RECORD
        if (resType == "data-record")
        {
            if (string.IsNullOrWhiteSpace(postRequest.ContentType) || postRequest.Content is null)
                return BadRequest(new { error = "As propriedades 'content-type' e 'content' são obrigatórias para 'data-record'." });

            var dataRecord = db.CreateDataRecord(
                channel,
                postRequest.Name,
                postRequest.ContentType.Trim(),
                postRequest.Content,
                dtExpiration);

            string resourcePath = $"/api/solid/{channel.AppName}/{channel.ChannelName}/{postRequest.Name}";
            return Created(resourcePath, dataRecord);
        }

        // 4. Criar SUBSCRIPTION
        if (postRequest.Evt is not (1 or 2))
            return BadRequest(new { error = "A propriedade 'evt' é obrigatória e deve ser 1 (criação) ou 2 (eliminação)." });

        if (string.IsNullOrWhiteSpace(postRequest.Endpoint)
            || !Uri.TryCreate(postRequest.Endpoint.Trim(), UriKind.Absolute, out var endpointUri)
            || endpointUri.Scheme is not ("http" or "https" or "mqtt"))
        {
            return BadRequest(new { error = "A propriedade 'endpoint' é obrigatória e deve ser um URL HTTP ou endereço de broker MQTT válido." });
        }

        var subscription = db.CreateSubscription(
            channel,
            postRequest.Name,
            postRequest.Evt.Value,
            postRequest.Endpoint.Trim(),
            dtExpiration);

        string subscriptionPath = $"/api/solid/{channel.AppName}/{channel.ChannelName}/subs/{postRequest.Name}";
        return Created(subscriptionPath, subscription);
    }

    // /api/solid/{app}/{ch}/{dr} apagar data-record PEDRO
    [HttpDelete("api/solid/{app}/{ch}/{dr}")]
    public IActionResult DeleteDataRecord(string app, string ch, string dr)
    {
        return db.DeleteDataRecord(app, ch, dr)
            ? NoContent()
            : NotFound($"DataRecord '{dr}' não encontrado em /{app}/{ch}.");
    }
    // POST /api/solid/{app}
    [HttpPost("/api/solid/{app}")]
    public IActionResult CreateChannel(string app, [FromBody] SolidPostRequest? postRequest)
    {
        if (postRequest is null || postRequest.TipoRecurso != "channel")
            return BadRequest(new { error = "'res-type' é obrigatório e tem de ser 'channel'." });

        var channel = db.CreateChannel(app, postRequest.Name, postRequest.Description);
        if (channel is null)
            return NotFound(new { error = $"Application '{app}' não encontrada." });

        string createdName = (string)channel["resource-name"]!;
        return Created($"/api/solid/{Uri.EscapeDataString(app)}/{Uri.EscapeDataString(createdName)}", channel);
    }

    // GET /api/solid/{app}/{ch}
    [HttpGet("/api/solid/{app}/{ch}")]
    public IActionResult GetChannel(
        string app,
        string ch,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        var channel = db.GetChannel(app, ch);
        if (channel is null)
            return NotFound(new { error = $"Channel '{ch}' não encontrado na application '{app}'." });

        if (string.IsNullOrWhiteSpace(discovery))
            return Ok(channel);

        switch (discovery.Trim().ToLowerInvariant())
        {
            case "data-record":
            case "subscription":
                var channelRef = db.FindChannel(app, ch);
                if (channelRef is null)
                    return NotFound(new { error = $"Channel '{ch}' não encontrado na application '{app}'." });

                return Ok(discovery.Trim().ToLowerInvariant() == "data-record"
                    ? db.GetDataRecordPaths(channelRef)
                    : db.GetSubscriptionPaths(channelRef));

            case "application":
            case "channel":
                return Ok(new List<string>());

            default:
                return BadRequest(new { error = $"Valor '{discovery}' inválido para 'solid-discovery'." });
        }
    }

    // PUT /api/solid/{app}/{ch}
    [HttpPut("/api/solid/{app}/{ch}")]
    public IActionResult UpdateChannel(string app, string ch, [FromBody] JsonElement resource)
    {
        if (resource.ValueKind != JsonValueKind.Object)
            return BadRequest(new { error = "O corpo tem de ser um objeto JSON." });

        if (!resource.TryGetProperty("res-type", out var resourceType)
            || resourceType.ValueKind != JsonValueKind.String
            || resourceType.GetString() != "channel")
            return BadRequest(new { error = "'res-type' é obrigatório e tem de ser 'channel'." });

        if (!resource.TryGetProperty("resource-desc", out var resourceDescription))
            return BadRequest(new { error = "'resource-desc' é obrigatório." });

        string? description;
        if (resourceDescription.ValueKind == JsonValueKind.String)
            description = resourceDescription.GetString();
        else if (resourceDescription.ValueKind == JsonValueKind.Null)
            description = null;
        else
            return BadRequest(new { error = "'resource-desc' tem de ser uma string ou null." });

        var channel = db.UpdateChannel(app, ch, description);
        return channel is null
            ? NotFound(new { error = $"Channel '{ch}' não encontrado na application '{app}'." })
            : Ok(channel);
    }

    // DELETE /api/solid/{app}/{ch}   apagar um channel (e, em cascata, os seus data-records e subscriptions)
    [HttpDelete("/api/solid/{app}/{ch}")]
    public IActionResult DeleteChannel(string app, string ch)
    {
        return db.DeleteChannel(app, ch)
            ? NoContent() // 204
            : NotFound(new { error = $"Channel '{ch}' não encontrado na application '{app}'." });
    }

    // UTC, "yyyy-MM-ddTHH:mm:ss" ok? ok
    private static bool TryNormalizeExpiration(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
            return true; // vazio = sem expiração

        string[] formats =
        [
            "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-ddTHH:mm:ssK",
            "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
            "yyyy-MM-ddTHH:mm:ss.FFFFFFFK"
        ];

        if (!DateTimeOffset.TryParseExact(value.Trim(), formats, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var date))
            return false;

        normalized = date.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        return true;
    }
}
