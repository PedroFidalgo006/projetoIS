using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using System.Text.Json;
using Solid.Api.Models;
using System.Globalization;
namespace Solid.Api.Controllers;

[ApiController]
public class SolidController : ControllerBase
{

    private SqliteConnection AbrirLigacao()
    {
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var cs = config.GetConnectionString("DefaultConnection") ?? "Data Source=Data/solid.db";
        var conn = new SqliteConnection(cs);
        conn.Open();
        return conn;
    }


    [HttpGet("/api/solid")]
    public IActionResult GetDiscovery([FromHeader(Name = "solid-discovery")] string? discovery)
    {
        if (string.IsNullOrWhiteSpace(discovery))
            return BadRequest("Header 'solid-discovery' em falta.");

        var caminhos = new List<string>();

        using var conn = AbrirLigacao();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT resource_name FROM Application ORDER BY id";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            caminhos.Add($"/api/solid/{Uri.EscapeDataString(reader.GetString(0))}");

        return Ok(caminhos);
    }

    [HttpGet("/api/solid/{app}")]
    public IActionResult GetApplication(
        string app,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        using var conn = AbrirLigacao();
        int applicationId;
        var application = new Dictionary<string, object?>();

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                SELECT id, res_type, resource_name, resource_desc, dt_creation
                FROM Application
                WHERE resource_name = @app
                LIMIT 1";
            cmd.Parameters.AddWithValue("@app", app);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                return NotFound($"Application '{app}' não encontrada.");

            applicationId = reader.GetInt32(0);
            application["res-type"] = reader.GetString(1);
            application["resource-name"] = reader.GetString(2);
            application["resource-desc"] = reader.IsDBNull(3) ? null : reader.GetString(3);
            application["dt-creation"] = reader.GetString(4);
        }

        if (!string.IsNullOrWhiteSpace(discovery))
        {
            var caminhos = new List<string>();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT resource_name FROM Channel WHERE application_id = @applicationId ORDER BY id";
            cmd.Parameters.AddWithValue("@applicationId", applicationId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                caminhos.Add($"/api/solid/{Uri.EscapeDataString(app)}/{Uri.EscapeDataString(reader.GetString(0))}");

            return Ok(caminhos);
        }

        return Ok(application);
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

        string name;
        if (resource.TryGetProperty("resource-name", out var resourceName)
            && resourceName.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(resourceName.GetString()))
        {
            name = resourceName.GetString()!;
        }
        else
        {
            name = $"application-{Guid.NewGuid():N}";
        }

        string? description = null;
        if (resource.TryGetProperty("resource-desc", out var resourceDescription)
            && resourceDescription.ValueKind == JsonValueKind.String)
            description = resourceDescription.GetString();

        var creationTime = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss");

        using var conn = AbrirLigacao();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Application (res_type, resource_name, resource_desc, dt_creation)
            VALUES ('application', @name, @description, @creationTime)
            ON CONFLICT(resource_name) DO NOTHING";
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@creationTime", creationTime);

        if (cmd.ExecuteNonQuery() == 0)
        {
            name = $"{name}-{Guid.NewGuid():N}";
            cmd.Parameters["@name"].Value = name;
            cmd.ExecuteNonQuery();
        }

        var application = new Dictionary<string, object?>
        {
            ["res-type"] = "application",
            ["resource-name"] = name,
            ["resource-desc"] = description,
            ["dt-creation"] = creationTime
        };

        return Created($"/api/solid/{Uri.EscapeDataString(name)}", application);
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

        using var conn = AbrirLigacao();
        using (var update = conn.CreateCommand())
        {
            update.CommandText = @"
                UPDATE Application
                SET resource_desc = @description
                WHERE resource_name = @app";
            update.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
            update.Parameters.AddWithValue("@app", app);

            if (update.ExecuteNonQuery() == 0)
                return NotFound($"Application '{app}' não encontrada.");
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT res_type, resource_name, resource_desc, dt_creation
            FROM Application
            WHERE resource_name = @app";
        cmd.Parameters.AddWithValue("@app", app);

        using var reader = cmd.ExecuteReader();
        reader.Read();

        var application = new Dictionary<string, object?>
        {
            ["res-type"] = reader.GetString(0),
            ["resource-name"] = reader.GetString(1),
            ["resource-desc"] = reader.IsDBNull(2) ? null : reader.GetString(2),
            ["dt-creation"] = reader.GetString(3)
        };

        return Ok(application);
    }

    [HttpDelete("/api/solid/{app}")]
    public IActionResult DeleteApplication(string app)
    {
        using var conn = AbrirLigacao();
        using (var foreignKeys = conn.CreateCommand())
        {
            foreignKeys.CommandText = "PRAGMA foreign_keys = ON";
            foreignKeys.ExecuteNonQuery();
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Application WHERE resource_name = @app";
        cmd.Parameters.AddWithValue("@app", app);

        return cmd.ExecuteNonQuery() == 0
            ? NotFound($"Application '{app}' não encontrada.")
            : NoContent();
    }

    [HttpGet("/api/solid/{app}/{ch}/subs/{sub}")]
    public IActionResult GetSubscription(
        string app, string ch, string sub,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        using var conn = AbrirLigacao();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT s.res_type, s.resource_name, s.evt, s.endpoint,
                   s.dt_creation, s.dt_expiration
            FROM Subscription s
            JOIN Channel c      ON c.id = s.channel_id
            JOIN Application a  ON a.id = c.application_id
            WHERE (a.id = @app OR a.resource_name = @app)
              AND (c.id = @ch  OR c.resource_name = @ch)
              AND (s.id = @sub OR s.resource_name = @sub)
            LIMIT 1";
        cmd.Parameters.AddWithValue("@app", app);
        cmd.Parameters.AddWithValue("@ch", ch);
        cmd.Parameters.AddWithValue("@sub", sub);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return NotFound($"Subscription '{sub}' não encontrada em /{app}/{ch}.");

        if (!string.IsNullOrWhiteSpace(discovery))
            return Ok(Array.Empty<string>());

        return Ok(new Dictionary<string, object?>
        {
            ["res-type"] = reader.GetString(0),
            ["resource-name"] = reader.GetString(1),
            ["evt"] = reader.GetInt32(2),
            ["endpoint"] = reader.GetString(3),
            ["dt-creation"] = reader.GetString(4),
            ["dt-expiration"] = reader.IsDBNull(5) ? null : reader.GetString(5)
        });
    }


    [HttpDelete("/api/solid/{app}/{ch}/subs/{sub}")]
    public IActionResult DeleteSubscription(string app, string ch, string sub)
    {
        using var conn = AbrirLigacao();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            DELETE FROM Subscription
            WHERE id IN (
                SELECT s.id
                FROM Subscription s
                JOIN Channel c      ON c.id = s.channel_id
                JOIN Application a  ON a.id = c.application_id
                WHERE (a.id = @app OR a.resource_name = @app)
                  AND (c.id = @ch  OR c.resource_name = @ch)
                  AND (s.id = @sub OR s.resource_name = @sub)
            )";
        cmd.Parameters.AddWithValue("@app", app);
        cmd.Parameters.AddWithValue("@ch", ch);
        cmd.Parameters.AddWithValue("@sub", sub);

        var apagadas = cmd.ExecuteNonQuery();
        return apagadas == 0
            ? NotFound($"Subscription '{sub}' não encontrada em /{app}/{ch}.")
            : NoContent(); // 204
    }

    //api/solid/{app}/{ch}/{dr}              obter data-record / discovery (devolve []) PEDRO
    [HttpGet("api/solid/{app}/{ch}/{dr}")]
    public IActionResult GetDataRecordOrDiscovery(string app, string ch, string dr)
    {
        using var conn = AbrirLigacao();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT dr.res_type, dr.resource_name, dr.content_type, dr.content,
                   dr.dt_creation, dr.dt_expiration
            FROM Data_record dr
            JOIN Channel c ON c.id = dr.channel_id
            JOIN Application a ON a.id = c.application_id
            WHERE (a.id = @app OR a.resource_name = @app)
              AND (c.id = @ch OR c.resource_name = @ch)
              AND (dr.id = @dr OR dr.resource_name = @dr)
            LIMIT 1";
        cmd.Parameters.AddWithValue("@app", app);
        cmd.Parameters.AddWithValue("@ch", ch);
        cmd.Parameters.AddWithValue("@dr", dr);


        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return NotFound($"DataRecord '{dr}' não encontrado em /{app}/{ch}.");

        return Ok(new Dictionary<string, object?>
        {
            ["res-type"] = reader.GetString(0),
            ["resource-name"] = reader.GetString(1),
            ["content-type"] = reader.GetString(2),
            ["content"] = reader.GetString(3),
            ["dt-creation"] = reader.GetString(4),
            ["dt-expiration"] = reader.IsDBNull(5) ? null : reader.GetString(5)
        });
    }

    // api/solid/{app}/{ch}                   criar data-record ou subscription (pelo res-type) PEDRO
    [HttpPost("api/solid/{app}/{ch}")]
    public async Task<IActionResult> PostDataRecordOrSubscription(string app, string ch, [FromBody] SolidPostRequest? postRequest)
    {
        string? rawResType = postRequest?.TipoRecurso ?? postRequest?.Tipo;

        if (postRequest is null || string.IsNullOrWhiteSpace(rawResType))
            return BadRequest(new { error = "A propriedade 'res-type' é obrigatória." });

        string resType = rawResType.Trim().ToLowerInvariant();
        if (resType is not ("data-record" or "subscription"))
            return BadRequest(new { error = $"Valor '{rawResType}' inválido para 'res-type'. Use 'data-record' ou 'subscription'." });

        // 1. Validar dt-expiration (opcional; se vier preenchido tem de cumprir ISO 8601)
        string dtExpiration = string.Empty;
        if (!string.IsNullOrWhiteSpace(postRequest.Data_Expiracao))
        {
            string valor = postRequest.Data_Expiracao.Trim();
            string[] formatosIso8601 =
            [
                "yyyy-MM-ddTHH:mm:ss",
                "yyyy-MM-ddTHH:mm:ssK",
                "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
                "yyyy-MM-ddTHH:mm:ss.FFFFFFFK"
            ];

            if (!DateTimeOffset.TryParseExact(valor, formatosIso8601, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                return BadRequest(new
                {
                    error = "A propriedade 'dt-expiration' deve estar vazia ou no formato ISO 8601 (ex: 2026-11-28T14:30:00 ou 2026-11-28T14:30:00Z)."
                });
            }

            dtExpiration = valor;
        }

        using var conn = AbrirLigacao();

        // 2. Verificar se a application e o channel existem e obter c.id
        int channelId;
        string appName;
        string channelName;

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                SELECT c.id, a.resource_name, c.resource_name
                FROM Application a
                JOIN Channel c ON c.application_id = a.id
                WHERE UPPER(a.resource_name) = UPPER(@app)
                  AND UPPER(c.resource_name) = UPPER(@ch)
                LIMIT 1";
            cmd.Parameters.AddWithValue("@app", app);
            cmd.Parameters.AddWithValue("@ch", ch);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                return NotFound(new { error = $"Canal '{ch}' não encontrado na aplicação '{app}'." });

            channelId = reader.GetInt32(0);
            appName = reader.GetString(1);
            channelName = reader.GetString(2);
        }

        string dtCreation = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

        // 3. Criar DATA-RECORD
        if (resType == "data-record")
        {
            if (string.IsNullOrWhiteSpace(postRequest.ContentType) || postRequest.Content is null)
                return BadRequest(new { error = "As propriedades 'content-type' e 'content' são obrigatórias para 'data-record'." });

            string resourceName = postRequest.Name;
            string contentType = postRequest.ContentType.Trim();

            using (var insertCmd = conn.CreateCommand())
            {
                insertCmd.CommandText = @"
                    INSERT INTO Data_record (res_type, resource_name, content_type, content, dt_creation, dt_expiration, channel_id)
                    VALUES (@res_type, @resource_name, @content_type, @content, @dt_creation, @dt_expiration, @channel_id)";
                insertCmd.Parameters.AddWithValue("@res_type", "data-record");
                insertCmd.Parameters.AddWithValue("@resource_name", resourceName);
                insertCmd.Parameters.AddWithValue("@content_type", contentType);
                insertCmd.Parameters.AddWithValue("@content", postRequest.Content);
                insertCmd.Parameters.AddWithValue("@dt_creation", dtCreation);
                insertCmd.Parameters.AddWithValue("@dt_expiration", string.IsNullOrEmpty(dtExpiration) ? DBNull.Value : dtExpiration);
                insertCmd.Parameters.AddWithValue("@channel_id", channelId);
                insertCmd.ExecuteNonQuery();
            }

            var dataRecordPayload = new Dictionary<string, object?>
            {
                ["res-type"] = "data-record",
                ["resource-name"] = resourceName,
                ["content-type"] = contentType,
                ["content"] = postRequest.Content,
                ["dt-creation"] = dtCreation,
                ["dt-expiration"] = dtExpiration
            };

            string resourcePath = $"/api/solid/{appName}/{channelName}/{resourceName}";

            return Created(resourcePath, dataRecordPayload);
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

        string subName = postRequest.Name;
        string endpoint = postRequest.Endpoint.Trim();

        using (var insertSubCmd = conn.CreateCommand())
        {
            insertSubCmd.CommandText = @"
                INSERT INTO Subscription (res_type, resource_name, evt, endpoint, dt_creation, dt_expiration, channel_id)
                VALUES (@res_type, @resource_name, @evt, @endpoint, @dt_creation, @dt_expiration, @channel_id)";
            insertSubCmd.Parameters.AddWithValue("@res_type", "subscription");
            insertSubCmd.Parameters.AddWithValue("@resource_name", subName);
            insertSubCmd.Parameters.AddWithValue("@evt", postRequest.Evt.Value);
            insertSubCmd.Parameters.AddWithValue("@endpoint", endpoint);
            insertSubCmd.Parameters.AddWithValue("@dt_creation", dtCreation);
            insertSubCmd.Parameters.AddWithValue("@dt_expiration", string.IsNullOrEmpty(dtExpiration) ? DBNull.Value : dtExpiration);
            insertSubCmd.Parameters.AddWithValue("@channel_id", channelId);
            insertSubCmd.ExecuteNonQuery();
        }

        var subscriptionPayload = new Dictionary<string, object?>
        {
            ["res-type"] = "subscription",
            ["resource-name"] = subName,
            ["evt"] = postRequest.Evt.Value,
            ["endpoint"] = endpoint,
            ["dt-creation"] = dtCreation,
            ["dt-expiration"] = dtExpiration
        };

        string subscriptionPath = $"/api/solid/{appName}/{channelName}/subs/{subName}";

        return Created(subscriptionPath, subscriptionPayload);
    }

    // /api/solid/{app}/{ch}/{dr} apagar data-record PEDRO
    [HttpDelete("api/solid/{app}/{ch}/{dr}")]
    public IActionResult DeleteDataRecord(string app, string ch, string dr)
    {
        using var conn = AbrirLigacao();
        using var cmd = conn.CreateCommand();

        cmd.CommandText = @"
            DELETE FROM Data_record
            WHERE UPPER(resource_name) = UPPER(@dr)
            AND channel_id IN (
                SELECT c.id
                FROM Channel c
                JOIN Application a ON a.id = c.application_id
                WHERE UPPER(a.resource_name) = UPPER(@app)
                  AND UPPER(c.resource_name) = UPPER(@ch)
            )";

        cmd.Parameters.AddWithValue("@app", app);
        cmd.Parameters.AddWithValue("@ch", ch);
        cmd.Parameters.AddWithValue("@dr", dr);

        var apagadas = cmd.ExecuteNonQuery();

        if (apagadas == 0)
            return NotFound($"DataRecord '{dr}' não encontrado em /{app}/{ch}.");

        return NoContent();
    }
}
