using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Solid.Api.Models;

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
        // 1. Validar o res-type (obrigatório e, neste URL, só pode ser "channel")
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
}