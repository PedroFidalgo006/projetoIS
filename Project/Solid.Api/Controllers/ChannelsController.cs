using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Solid.Api.Models;
using System.Text.Json;

namespace Solid.Api.Controllers;

[ApiController]
public class ChannelsController : ControllerBase
{
    private SqliteConnection AbrirLigacao()
    {
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var cs = config.GetConnectionString("DefaultConnection") ?? "Data Source=Data/solid.db";
        var conn = new SqliteConnection(cs);
        conn.Open();
        return conn;
    }

    // POST /api/solid/{app}   
    [HttpPost("/api/solid/{app}")]
    public IActionResult CreateChannel(string app, [FromBody] SolidPostRequest? postRequest)
    {
        if (postRequest is null || postRequest.TipoRecurso != "channel")
            return BadRequest(new { error = "'res-type' é obrigatório e tem de ser 'channel'." });

        using var conn = AbrirLigacao();

        int applicationId;
        string appName;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT id, name FROM Aplicacao WHERE name = @app LIMIT 1";
            cmd.Parameters.AddWithValue("@app", app);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                return NotFound(new { error = $"Application '{app}' não encontrada." });

            applicationId = reader.GetInt32(0);
            appName = reader.GetString(1);
        }

        string name = string.IsNullOrWhiteSpace(postRequest.Name)
            ? $"channel-{Guid.NewGuid():N}"
            : postRequest.Name.Trim();
        string? description = postRequest.Description;
        string creationTime = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss");

        using (var insert = conn.CreateCommand())
        {
            insert.CommandText = @"
                INSERT INTO Canal (tipo, name, descricao, data_criacao, aplicacao_id)
                VALUES ('channel', @name, @description, @creationTime, @applicationId)
                ON CONFLICT(aplicacao_id, name) DO NOTHING";
            insert.Parameters.AddWithValue("@name", name);
            insert.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
            insert.Parameters.AddWithValue("@creationTime", creationTime);
            insert.Parameters.AddWithValue("@applicationId", applicationId);

            if (insert.ExecuteNonQuery() == 0)
            {
                name = $"{name}-{Guid.NewGuid():N}";
                insert.Parameters["@name"].Value = name;
                insert.ExecuteNonQuery();
            }
        }

        var channel = new Dictionary<string, object?>
        {
            ["res-type"] = "channel",
            ["resource-name"] = name,
            ["resource-desc"] = description,
            ["dt-creation"] = creationTime
        };

        return Created($"/api/solid/{Uri.EscapeDataString(appName)}/{Uri.EscapeDataString(name)}", channel);
    }

    // GET /api/solid/{app}/{ch}  
    [HttpGet("/api/solid/{app}/{ch}")]
    public IActionResult GetChannel(
        string app,
        string ch,
        [FromHeader(Name = "solid-discovery")] string? discovery)
    {
        using var conn = AbrirLigacao();

        int channelId;
        string appName;
        string channelName;
        var channel = new Dictionary<string, object?>();

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                SELECT c.id, a.name, c.tipo, c.name, c.descricao, c.data_criacao
                FROM Canal c
                JOIN Aplicacao a ON a.id = c.aplicacao_id
                WHERE a.name = @app AND c.name = @ch
                LIMIT 1";
            cmd.Parameters.AddWithValue("@app", app);
            cmd.Parameters.AddWithValue("@ch", ch);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                return NotFound(new { error = $"Channel '{ch}' não encontrado na application '{app}'." });

            channelId = reader.GetInt32(0);
            appName = reader.GetString(1);
            channelName = reader.GetString(3);

            channel["res-type"] = reader.GetString(2);
            channel["resource-name"] = channelName;
            channel["resource-desc"] = reader.IsDBNull(4) ? null : reader.GetString(4);
            channel["dt-creation"] = reader.GetString(5);
        }

        if (string.IsNullOrWhiteSpace(discovery))
            return Ok(channel);

        string basePath = $"/api/solid/{Uri.EscapeDataString(appName)}/{Uri.EscapeDataString(channelName)}";

        switch (discovery.Trim().ToLowerInvariant())
        {
            case "data-record":
                return Ok(ListarCaminhos(conn,
                    "SELECT name FROM DataRecord WHERE canal_id = @id ORDER BY id",
                    channelId, basePath + "/"));

            case "subscription":
                return Ok(ListarCaminhos(conn,
                    "SELECT name FROM Subscription WHERE canal_id = @id ORDER BY id",
                    channelId, basePath + "/subs/"));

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

        using var conn = AbrirLigacao();

        using (var update = conn.CreateCommand())
        {
            update.CommandText = @"
                UPDATE Canal
                SET descricao = @description
                WHERE name = @ch
                  AND aplicacao_id = (SELECT id FROM Aplicacao WHERE name = @app)";
            update.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
            update.Parameters.AddWithValue("@ch", ch);
            update.Parameters.AddWithValue("@app", app);

            if (update.ExecuteNonQuery() == 0)
                return NotFound(new { error = $"Channel '{ch}' não encontrado na application '{app}'." });
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT c.tipo, c.name, c.descricao, c.data_criacao
            FROM Canal c
            JOIN Aplicacao a ON a.id = c.aplicacao_id
            WHERE a.name = @app AND c.name = @ch";
        cmd.Parameters.AddWithValue("@app", app);
        cmd.Parameters.AddWithValue("@ch", ch);

        using var reader = cmd.ExecuteReader();
        reader.Read();

        var channel = new Dictionary<string, object?>
        {
            ["res-type"] = reader.GetString(0),
            ["resource-name"] = reader.GetString(1),
            ["resource-desc"] = reader.IsDBNull(2) ? null : reader.GetString(2),
            ["dt-creation"] = reader.GetString(3)
        };

        return Ok(channel);
    }

    // DELETE /api/solid/{app}/{ch}   apagar um channel (e, em cascata, os seus data-records e subscriptions)
    [HttpDelete("/api/solid/{app}/{ch}")]
    public IActionResult DeleteChannel(string app, string ch)
    {
        using var conn = AbrirLigacao();

        using (var foreignKeys = conn.CreateCommand())
        {
            foreignKeys.CommandText = "PRAGMA foreign_keys = ON";
            foreignKeys.ExecuteNonQuery();
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            DELETE FROM Canal
            WHERE name = @ch
              AND aplicacao_id = (SELECT id FROM Aplicacao WHERE name = @app)";
        cmd.Parameters.AddWithValue("@ch", ch);
        cmd.Parameters.AddWithValue("@app", app);

        return cmd.ExecuteNonQuery() == 0
            ? NotFound(new { error = $"Channel '{ch}' não encontrado na application '{app}'." })
            : NoContent(); // 204
    }

    private static List<string> ListarCaminhos(SqliteConnection conn, string sql, int id, string prefixo)
    {
        var caminhos = new List<string>();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            caminhos.Add(prefixo + Uri.EscapeDataString(reader.GetString(0)));

        return caminhos;
    }

}