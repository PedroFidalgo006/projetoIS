using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace Solid.Api.Controllers;

[ApiController]
public class SolidController : ControllerBase
{
    
    private SqliteConnection AbrirLigacao()
    {
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var cs = config.GetConnectionString("DefaultConnection") ?? "Data Source=solid.db";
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
        cmd.CommandText = "SELECT name FROM Aplicacao ORDER BY id";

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
                SELECT id, tipo, name, descricao, data_criacao
                FROM Aplicacao
                WHERE name = @app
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
            cmd.CommandText = "SELECT name FROM Canal WHERE aplicacao_id = @applicationId ORDER BY id";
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
        INSERT INTO Aplicacao (tipo, name, descricao, data_criacao)
        VALUES ('application', @name, @description, @creationTime)
        ON CONFLICT(name) DO NOTHING";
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
            UPDATE Aplicacao
            SET descricao = @description
            WHERE name = @app";
        update.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
        update.Parameters.AddWithValue("@app", app);

        if (update.ExecuteNonQuery() == 0)
            return NotFound($"Application '{app}' não encontrada.");
    }

    using var cmd = conn.CreateCommand();
    cmd.CommandText = @"
        SELECT tipo, name, descricao, data_criacao
        FROM Aplicacao
        WHERE name = @app";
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
        cmd.CommandText = "DELETE FROM Aplicacao WHERE name = @app";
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
            SELECT s.id, s.tipo, s.name, s.evt, s.endpoint,
                   s.data_criacao, s.data_expiracao, s.canal_id
            FROM Subscription s
            JOIN Canal c      ON c.id = s.canal_id
            JOIN Aplicacao a  ON a.id = c.aplicacao_id
            WHERE (a.id = @app OR a.name = @app)
              AND (c.id = @ch  OR c.name = @ch)
              AND (s.id = @sub OR s.name = @sub)
            LIMIT 1";
        cmd.Parameters.AddWithValue("@app", app);
        cmd.Parameters.AddWithValue("@ch", ch);
        cmd.Parameters.AddWithValue("@sub", sub);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return NotFound($"Subscription '{sub}' não encontrada em /{app}/{ch}.");

        if (!string.IsNullOrWhiteSpace(discovery))
            return Ok(Array.Empty<string>());

        return Ok(new
        {
            id = reader.GetInt32(0),
            tipo = reader.IsDBNull(1) ? null : reader.GetString(1),
            name = reader.IsDBNull(2) ? null : reader.GetString(2),
            evt = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
            endpoint = reader.IsDBNull(4) ? null : reader.GetString(4),
            data_criacao = reader.IsDBNull(5) ? null : reader.GetString(5),
            data_expiracao = reader.IsDBNull(6) ? null : reader.GetString(6),
            canal_id = reader.GetInt32(7)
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
                JOIN Canal c      ON c.id = s.canal_id
                JOIN Aplicacao a  ON a.id = c.aplicacao_id
                WHERE (a.id = @app OR a.name = @app)
                  AND (c.id = @ch  OR c.name = @ch)
                  AND (s.id = @sub OR s.name = @sub)
            )";
        cmd.Parameters.AddWithValue("@app", app);
        cmd.Parameters.AddWithValue("@ch", ch);
        cmd.Parameters.AddWithValue("@sub", sub);

        var apagadas = cmd.ExecuteNonQuery();
        return apagadas == 0
            ? NotFound($"Subscription '{sub}' não encontrada em /{app}/{ch}.")
            : NoContent(); // 204
    }

    
}