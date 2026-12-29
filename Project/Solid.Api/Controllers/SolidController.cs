using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using Solid.Api.Models;
using Solid.Api.utils;
using System.Globalization;
using MQTTnet;
namespace Solid.Api.Controllers;

/// <summary>API REST do middleware SOLID.</summary>
[ApiController]
[Produces("application/json")]
public class SolidController : ControllerBase
{
    private static readonly HttpClient NotificationHttp = new() { Timeout = TimeSpan.FromSeconds(3) };
    private readonly SolidDatabase db;

    public SolidController(SolidDatabase db)
    {
        this.db = db;
    }

    private static readonly string[] ResourceTypes = { "application", "channel", "data-record", "subscription" };

    /// <summary>Discovery na raiz: lista os caminhos de todos os recursos de um tipo.</summary>
    /// <remarks>
    /// O header <c>solid-discovery</c> é obrigatório. Valores: application, channel, data-record ou subscription.
    ///
    ///     GET /api/solid
    ///     solid-discovery: channel
    ///
    /// Resposta: ["/api/solid/app1/channel1"]
    /// </remarks>
    /// <param name="discovery">Tipo de recurso a listar.</param>
    /// <response code="200">Lista de caminhos (pode estar vazia).</response>
    /// <response code="400">Header em falta ou com valor inválido.</response>
    [Tags("Discovery")]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [HttpGet("/api/solid")]
    public IActionResult GetDiscovery([FromHeader(Name = "solid-discovery")] string? discovery)
    {
        if (string.IsNullOrWhiteSpace(discovery))
            return BadRequest(new { error = "Header 'solid-discovery' em falta." });

        string resType = discovery.Trim().ToLowerInvariant();
        if (!ResourceTypes.Contains(resType))
           return BadRequest(new { error = $"Valor '{discovery}' inválido para 'solid-discovery'." });

        return Ok(db.Discover(resType));
    }

    /// <summary>Devolve uma application ou, com o header solid-discovery, os caminhos dos recursos dentro dela.</summary>
    /// <remarks>
    /// Sem header devolve a application. Com header devolve os caminhos do tipo pedido dentro dela
    /// (com "application" devolve []).
    ///
    ///     GET /api/solid/app1
    ///     solid-discovery: data-record
    /// </remarks>
    /// <param name="app">Nome da application.</param>
    /// <param name="discovery">Opcional: tipo de recurso a listar.</param>
    /// <response code="200">A application, ou a lista de caminhos.</response>
    /// <response code="400">Valor do header inválido.</response>
    /// <response code="404">Application não encontrada.</response>
    [Tags("Applications", "Discovery")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [HttpGet("/api/solid/{app}")]
    public IActionResult GetApplication(
        string app,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        if (!string.IsNullOrWhiteSpace(discovery))
        {
            if (db.GetApplication(app) is null)
                return NotFound(new { error = $"Application '{app}' não encontrada." });

            string resType = discovery.Trim().ToLowerInvariant();
            if (!ResourceTypes.Contains(resType))
                return BadRequest(new { error = $"Valor '{discovery}' inválido para 'solid-discovery'." });

            if (resType == "application")
                return Ok(new List<string>());

            return Ok(db.Discover(resType, app));
        }

        var application = db.GetApplication(app);
        return application is null
            ? NotFound(new { error = $"Application '{app}' não encontrada." })
            : Ok(application);
    }

    /// <summary>Cria uma application.</summary>
    /// <remarks>
    /// Se o <c>resource-name</c> vier vazio ou já existir, a API gera um nome único.
    /// O nome não pode ter '/' nem ser '.' ou '..'.
    ///
    ///     POST /api/solid
    ///     {
    ///         "res-type": "application",
    ///         "resource-name": "app1",
    ///         "resource-desc": "Moisture Sensor Application"
    ///     }
    /// </remarks>
    /// <param name="resource">Corpo do pedido com res-type, resource-name e resource-desc (ver exemplo).</param>
    /// <response code="201">Application criada; o header Location tem o seu caminho.</response>
    /// <response code="400">Corpo inválido, res-type errado ou nome inválido.</response>
    [Tags("Applications")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [HttpPost("/api/solid")]
    public IActionResult CreateApplication([FromBody] JsonElement resource)
    {
        if (resource.ValueKind != JsonValueKind.Object)
            return BadRequest(new { error = "O corpo tem de ser um objeto JSON." });

        if (!resource.TryGetProperty("res-type", out var resourceType)
            || resourceType.ValueKind != JsonValueKind.String
            || resourceType.GetString() != "application")
            return BadRequest(new { error = "'res-type' é obrigatório e tem de ser 'application'." });

        string? name = null;
        if (resource.TryGetProperty("resource-name", out var resourceName)
            && resourceName.ValueKind == JsonValueKind.String)
            name = resourceName.GetString();

        // Com estes nomes o URL da application não funciona: nunca mais se conseguia abrir nem apagar
        if (name is not null && (name.Contains('/') || name.Trim() is "." or ".."))
            return BadRequest(new { error = "'resource-name' não pode conter '/' nem ser '.' ou '..'." });

        string? description = null;
        if (resource.TryGetProperty("resource-desc", out var resourceDescription)
            && resourceDescription.ValueKind == JsonValueKind.String)
            description = resourceDescription.GetString();

        var application = db.CreateApplication(name, description);

        string createdName = (string)application["resource-name"]!;
        return Created($"/api/solid/{Uri.EscapeDataString(createdName)}", application);
    }

    /// <summary>Altera a descrição de uma application.</summary>
    /// <remarks>
    /// Só o <c>resource-desc</c> pode ser alterado; pode ser null.
    ///
    ///     PUT /api/solid/app1
    ///     {
    ///         "res-type": "application",
    ///         "resource-desc": "Nova descrição"
    ///     }
    /// </remarks>
    /// <param name="app">Nome da application.</param>
    /// <param name="resource">Corpo do pedido com res-type e resource-desc (ver exemplo).</param>
    /// <response code="200">Application atualizada.</response>
    /// <response code="400">Corpo inválido, res-type errado ou resource-desc em falta.</response>
    /// <response code="404">Application não encontrada.</response>
    [Tags("Applications")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [HttpPut("/api/solid/{app}")]
    public IActionResult UpdateApplication(string app, [FromBody] JsonElement resource)
    {
        if (resource.ValueKind != JsonValueKind.Object)
            return BadRequest(new { error = "O corpo tem de ser um objeto JSON." });

        if (!resource.TryGetProperty("res-type", out var resourceType)
            || resourceType.ValueKind != JsonValueKind.String
            || resourceType.GetString() != "application")
            return BadRequest(new { error = "'res-type' é obrigatório e tem de ser 'application'." });

        if (!resource.TryGetProperty("resource-desc", out var resourceDescription))
            return BadRequest(new { error = "'resource-desc' é obrigatório." });

        string? description;
        if (resourceDescription.ValueKind == JsonValueKind.String)
            description = resourceDescription.GetString();
        else if (resourceDescription.ValueKind == JsonValueKind.Null)
            description = null;
        else
            return BadRequest(new { error = "'resource-desc' tem de ser uma string ou null." });

        var application = db.UpdateApplication(app, description);
        return application is null
            ? NotFound(new { error = $"Application '{app}' não encontrada." })
            : Ok(application);
    }

    /// <summary>Apaga uma application e, em cascata, os seus channels, data-records e subscriptions.</summary>
    /// <param name="app">Nome da application.</param>
    /// <response code="204">Application apagada.</response>
    /// <response code="404">Application não encontrada.</response>
    [Tags("Applications")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [HttpDelete("/api/solid/{app}")]
    public IActionResult DeleteApplication(string app)
    {
        return db.DeleteApplication(app)
            ? NoContent()
            : NotFound(new { error = $"Application '{app}' não encontrada." });
    }

    /// <summary>Devolve uma subscription.</summary>
    /// <remarks>
    /// As subscriptions ficam no nó virtual <c>subs</c> do channel.
    /// Com o header solid-discovery devolve sempre [].
    ///
    ///     GET /api/solid/app1/channel1/subs/sub1
    /// </remarks>
    /// <param name="app">Nome da application.</param>
    /// <param name="ch">Nome do channel.</param>
    /// <param name="sub">Nome da subscription.</param>
    /// <param name="discovery">Opcional: tipo de recurso a listar.</param>
    /// <response code="200">A subscription, ou [] em discovery.</response>
    /// <response code="400">Valor do header inválido.</response>
    /// <response code="404">Subscription não encontrada.</response>
    [Tags("Subscriptions")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [HttpGet("/api/solid/{app}/{ch}/subs/{sub}")]
    public IActionResult GetSubscription(
        string app, string ch, string sub,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        var subscription = db.GetSubscription(app, ch, sub);
        if (subscription is null)
            return NotFound(new {error = $"Subscription '{sub}' não encontrada em /{app}/{ch}." });

        if (!string.IsNullOrWhiteSpace(discovery))
        {
            string resType = discovery.Trim().ToLowerInvariant();
            if (!ResourceTypes.Contains(resType))
                return BadRequest(new { error = $"Valor '{discovery}' inválido para 'solid-discovery'." });
                
            return Ok(Array.Empty<string>());
        }
        
        return Ok(subscription);
    }

    /// <summary>Apaga uma subscription; o endpoint deixa de receber notificações.</summary>
    /// <param name="app">Nome da application.</param>
    /// <param name="ch">Nome do channel.</param>
    /// <param name="sub">Nome da subscription.</param>
    /// <response code="204">Subscription apagada.</response>
    /// <response code="404">Subscription não encontrada.</response>
    [Tags("Subscriptions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [HttpDelete("/api/solid/{app}/{ch}/subs/{sub}")]
    public IActionResult DeleteSubscription(string app, string ch, string sub)
    {
        return db.DeleteSubscription(app, ch, sub)
            ? NoContent() // 204
            : NotFound(new { error = $"Subscription '{sub}' não encontrada em /{app}/{ch}." });
    }

    /// <summary>Devolve um data-record.</summary>
    /// <remarks>
    /// Com o header solid-discovery devolve sempre [], porque um data-record não tem recursos dentro.
    /// </remarks>
    /// <param name="app">Nome da application.</param>
    /// <param name="ch">Nome do channel.</param>
    /// <param name="dr">Nome do data-record.</param>
    /// <param name="discovery">Opcional: tipo de recurso a listar.</param>
    /// <response code="200">O data-record, ou [] em discovery.</response>
    /// <response code="400">Valor do header inválido.</response>
    /// <response code="404">Data-record não encontrado.</response>
    [Tags("Data-records")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    //api/solid/{app}/{ch}/{dr}              obter data-record / discovery (devolve []) PEDRO
    [HttpGet("api/solid/{app}/{ch}/{dr}")]
    public IActionResult GetDataRecordOrDiscovery(string app, string ch, string dr ,[FromHeader(Name = "solid-discovery")] string? discovery)
    {
        var dataRecord = db.GetDataRecord(app, ch, dr);
        if (dataRecord is null)
            return NotFound(new { error = $"DataRecord '{dr}' não encontrado em /{app}/{ch}." });

        if (!string.IsNullOrWhiteSpace(discovery))
        {
            string resType = discovery.Trim().ToLowerInvariant();
            if (!ResourceTypes.Contains(resType))
                return BadRequest(new { error = $"Valor '{discovery}' inválido para 'solid-discovery'." });

            return Ok(Array.Empty<string>());
        }
        return Ok(dataRecord);
    }

    /// <summary>Cria um data-record ou uma subscription num channel, conforme o res-type.</summary>
    /// <remarks>
    /// <b>Data-record</b>: content-type e content obrigatórios; o nome "subs" é reservado.
    /// Ao ser criado, notifica as subscriptions do channel com evt = 1.
    ///
    ///     POST /api/solid/app1/channel1
    ///     {
    ///         "res-type": "data-record",
    ///         "resource-name": "dr1",
    ///         "content-type": "text/plain",
    ///         "content": "45",
    ///         "dt-expiration": "2026-12-31T23:59:00"
    ///     }
    ///
    /// <b>Subscription</b>: evt = 1 (criação) ou 2 (eliminação); endpoint http(s):// ou mqtt://.
    ///
    ///     POST /api/solid/app1/channel1
    ///     {
    ///         "res-type": "subscription",
    ///         "resource-name": "sub1",
    ///         "evt": 1,
    ///         "endpoint": "mqtt://localhost:1883"
    ///     }
    ///
    /// O dt-expiration é opcional nos dois (ISO 8601, guardado em UTC). Quando passa,
    /// o recurso é apagado automaticamente; num data-record, é enviada a notificação de deletion.
    /// </remarks>
    /// <param name="app">Nome da application.</param>
    /// <param name="ch">Nome do channel.</param>
    /// <param name="postRequest">Corpo do pedido: data-record ou subscription, conforme o res-type (ver exemplos).</param>
    /// <response code="201">Recurso criado; o header Location tem o seu caminho.</response>
    /// <response code="400">res-type, campos obrigatórios, nome, evt, endpoint ou dt-expiration inválidos.</response>
    /// <response code="404">Channel não encontrado.</response>
    [Tags("Data-records", "Subscriptions")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    // api/solid/{app}/{ch}                   criar data-record ou subscription (pelo res-type) PEDRO
    [HttpPost("api/solid/{app}/{ch}")]
    public IActionResult PostDataRecordOrSubscription(string app, string ch, [FromBody] SolidPostRequest? postRequest)
    {
        string? rawResType = postRequest?.TipoRecurso;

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

        if (postRequest.Name is not null && (postRequest.Name.Contains('/') || postRequest.Name.Trim() is "." or ".."))
            return BadRequest(new { error = "'resource-name' não pode conter '/' nem ser '.' ou '..'." });

        // 2. Verificar se a application e o channel existem
        var channel = db.FindChannel(app, ch);
        if (channel is null)
            return NotFound(new { error = $"Canal '{ch}' não encontrado na aplicação '{app}'." });

        // 3. Criar DATA-RECORD
        if (resType == "data-record")
        {
            if (string.IsNullOrWhiteSpace(postRequest.ContentType) || postRequest.Content is null)
                return BadRequest(new { error = "As propriedades 'content-type' e 'content' são obrigatórias para 'data-record'." });
            if (string.Equals(postRequest.Name?.Trim(), "subs", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { error = "O nome 'subs' é reservado e não pode ser usado num data-record." });
            var dataRecord = db.CreateDataRecord(
                channel,
                postRequest.Name,
                postRequest.ContentType.Trim(),
                postRequest.Content,
                dtExpiration);

            string createdRecordName = (string)dataRecord["resource-name"]!;
            string resourcePath = $"/api/solid/{channel.AppName}/{channel.ChannelName}/{createdRecordName}";
            NotifySubscribers(db, channel.Id, 1, "creation", resourcePath, dataRecord);
            string location = $"/api/solid/{Uri.EscapeDataString(channel.AppName)}/{Uri.EscapeDataString(channel.ChannelName)}/{Uri.EscapeDataString(createdRecordName)}";
            return Created(location, dataRecord);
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

        string createdSubName = (string)subscription["resource-name"]!;
        string subscriptionPath = $"/api/solid/{Uri.EscapeDataString(channel.AppName)}/{Uri.EscapeDataString(channel.ChannelName)}/subs/{Uri.EscapeDataString(createdSubName)}";
        return Created(subscriptionPath, subscription);
    }

    /// <summary>Apaga um data-record e notifica as subscriptions do channel com evt = 2.</summary>
    /// <param name="app">Nome da application.</param>
    /// <param name="ch">Nome do channel.</param>
    /// <param name="dr">Nome do data-record.</param>
    /// <response code="204">Data-record apagado.</response>
    /// <response code="404">Data-record não encontrado.</response>
    [Tags("Data-records")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    // /api/solid/{app}/{ch}/{dr} apagar data-record PEDRO
    [HttpDelete("api/solid/{app}/{ch}/{dr}")]
    public IActionResult DeleteDataRecord(string app, string ch, string dr)
    {
        return DeleteAndNotify(db, app, ch, dr)
            ? NoContent() // 204
            : NotFound(new { error = $"DataRecord '{dr}' não encontrado em /{app}/{ch}." });
    }

    // Apaga um data-record e envia a notificação de deletion.
    // Usado pelo DELETE e pela remoção automática em Program.cs (R11).
    public static bool DeleteAndNotify(SolidDatabase db, string app, string ch, string dr)
    {
        var channel = db.FindChannel(app, ch);
        var existingRecord = db.GetDataRecord(app, ch, dr);

        if (!db.DeleteDataRecord(app, ch, dr))
            return false;

        if (channel is not null && existingRecord is not null)
        {
            string recordName = (string)existingRecord["resource-name"]!;
            string resourcePath = $"/api/solid/{channel.AppName}/{channel.ChannelName}/{recordName}";
            NotifySubscribers(db, channel.Id, 2, "deletion", resourcePath, existingRecord);
        }

        return true;
    }

    private static void NotifySubscribers(
        SolidDatabase db,
        int channelId,
        int evt,
        string eventName,
        string resourcePath,
        Dictionary<string, object?> dataRecord)
    {
        var endpoints = db.GetSubscriptionEndpoints(channelId, evt);
        if (endpoints.Count == 0)
            return;

        string payloadJson = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["event"] = eventName,
            ["resource-path"] = resourcePath,
            ["data-record"] = dataRecord
        });

        // R08: o tópico MQTT é o caminho do channel (resourcePath sem o último segmento)
        string channelTopic = resourcePath[..resourcePath.LastIndexOf('/')].TrimStart('/');

        foreach (string endpoint in endpoints)
        {
            if (endpoint.StartsWith("mqtt://", StringComparison.OrdinalIgnoreCase))
            {
                _ = Task.Run(() => PublishMqtt(endpoint, channelTopic, payloadJson));
                continue;
            }

            if (endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || endpoint.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using var content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
                        await NotificationHttp.PostAsync(endpoint, content);
                    }
                    catch
                    {
                        // Endpoint pode estar offline; não bloqueia a resposta da API.
                    }
                });
            }
        }
    }

    // R08: publica a notificação no broker MQTT indicado no endpoint (ex.: mqtt://localhost:1883)
    private static async Task PublishMqtt(string endpoint, string topic, string payloadJson)
    {
        try
        {
            var uri = new Uri(endpoint);
            int port = uri.Port > 0 ? uri.Port : 1883;

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            var factory = new MqttClientFactory();
            using var client = factory.CreateMqttClient();

            var options = new MqttClientOptionsBuilder()
                .WithTcpServer(uri.Host, port)
                .Build();

            await client.ConnectAsync(options, timeout.Token);
            var message = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(payloadJson)
                .Build();
            await client.PublishAsync(message, timeout.Token);
            await client.DisconnectAsync(cancellationToken: timeout.Token);
        }
        catch
        {
            // Broker pode estar offline; não bloqueia a resposta da API.
        }
    }

    /// <summary>Cria um channel dentro de uma application.</summary>
    /// <remarks>
    /// Se o <c>resource-name</c> vier vazio ou já existir na application, a API gera um nome único.
    ///
    ///     POST /api/solid/app1
    ///     {
    ///         "res-type": "channel",
    ///         "resource-name": "channel1",
    ///         "resource-desc": "Soil moisture readings"
    ///     }
    /// </remarks>
    /// <param name="app">Nome da application.</param>
    /// <param name="postRequest">Corpo do pedido com res-type, resource-name e resource-desc (ver exemplo).</param>
    /// <response code="201">Channel criado; o header Location tem o seu caminho.</response>
    /// <response code="400">res-type errado ou nome inválido.</response>
    /// <response code="404">Application não encontrada.</response>
    [Tags("Channels")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    // POST /api/solid/{app}
    [HttpPost("/api/solid/{app}")]
    public IActionResult CreateChannel(string app, [FromBody] SolidPostRequest? postRequest)
    {
        if (postRequest is null || postRequest.TipoRecurso != "channel")
            return BadRequest(new { error = "'res-type' é obrigatório e tem de ser 'channel'." });

        if (postRequest.Name is not null && (postRequest.Name.Contains('/') || postRequest.Name.Trim() is "." or ".."))
            return BadRequest(new { error = "'resource-name' não pode conter '/' nem ser '.' ou '..'." });

        var channel = db.CreateChannel(app, postRequest.Name, postRequest.Description);
        if (channel is null)
            return NotFound(new { error = $"Application '{app}' não encontrada." });

        string createdName = (string)channel["resource-name"]!;
        return Created($"/api/solid/{Uri.EscapeDataString(app)}/{Uri.EscapeDataString(createdName)}", channel);
    }

    /// <summary>Devolve um channel ou, com o header solid-discovery, os caminhos dos seus data-records ou subscriptions.</summary>
    /// <remarks>
    /// Com "application" ou "channel" devolve [].
    ///
    ///     GET /api/solid/app1/channel1
    ///     solid-discovery: subscription
    ///
    /// Resposta: ["/api/solid/app1/channel1/subs/water-valve-sub"]
    /// </remarks>
    /// <param name="app">Nome da application.</param>
    /// <param name="ch">Nome do channel.</param>
    /// <param name="discovery">Opcional: tipo de recurso a listar.</param>
    /// <response code="200">O channel, ou a lista de caminhos.</response>
    /// <response code="400">Valor do header inválido.</response>
    /// <response code="404">Channel não encontrado.</response>
    [Tags("Channels", "Discovery")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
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

    /// <summary>Altera a descrição de um channel.</summary>
    /// <remarks>
    ///     PUT /api/solid/app1/channel1
    ///     {
    ///         "res-type": "channel",
    ///         "resource-desc": "Nova descrição"
    ///     }
    /// </remarks>
    /// <param name="app">Nome da application.</param>
    /// <param name="ch">Nome do channel.</param>
    /// <param name="resource">Corpo do pedido com res-type e resource-desc (ver exemplo).</param>
    /// <response code="200">Channel atualizado.</response>
    /// <response code="400">Corpo inválido, res-type errado ou resource-desc em falta.</response>
    /// <response code="404">Channel não encontrado.</response>
    [Tags("Channels")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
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

    /// <summary>Apaga um channel e, em cascata, os seus data-records e subscriptions.</summary>
    /// <param name="app">Nome da application.</param>
    /// <param name="ch">Nome do channel.</param>
    /// <response code="204">Channel apagado.</response>
    /// <response code="404">Channel não encontrado.</response>
    [Tags("Channels")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    // DELETE /api/solid/{app}/{ch}   apagar um channel (e, em cascata, os seus data-records e subscriptions)
    [HttpDelete("/api/solid/{app}/{ch}")]
    public IActionResult DeleteChannel(string app, string ch)
    {
        return db.DeleteChannel(app, ch)
            ? NoContent() // 204
            : NotFound(new { error = $"Channel '{ch}' não encontrado na application '{app}'." });
    }

    private static bool TryNormalizeExpiration(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
            return true; 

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
