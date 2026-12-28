using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace Solid.Api.utils;

/// <summary>Identifica um channel já resolvido (com os nomes tal como estão na BD).</summary>
public record ChannelRef(int Id, string AppName, string ChannelName);

public class SolidDatabase
{
    private readonly string connectionString;

    public SolidDatabase(IConfiguration config)
    {
        connectionString = config.GetConnectionString("DefaultConnection") ?? "Data Source=Data/solid.db";
        CreateDatabase();
        SeedDatabase();
    }

    // ------------------------------------------------------------------
    // Infraestrutura
    // ------------------------------------------------------------------

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();

        // O SQLite só respeita ON DELETE CASCADE com esta pragma ativa (é por ligação)
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON";
        pragma.ExecuteNonQuery();

        return connection;
    }

    private void CreateDatabase()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            CREATE TABLE IF NOT EXISTS Application (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            res_type TEXT NOT NULL CHECK (res_type = 'application'),
            resource_name TEXT NOT NULL,
            resource_desc TEXT,
            dt_creation TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS Channel (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            res_type TEXT NOT NULL CHECK (res_type = 'channel'),
            resource_name TEXT NOT NULL,
            resource_desc TEXT,
            dt_creation TEXT NOT NULL,
            application_id INTEGER NOT NULL,
            FOREIGN KEY (application_id) REFERENCES Application(id) ON DELETE CASCADE
        );

        CREATE TABLE IF NOT EXISTS Data_record (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            res_type TEXT NOT NULL CHECK (res_type = 'data-record'),
            resource_name TEXT NOT NULL,
            content_type TEXT NOT NULL,
            content TEXT NOT NULL,
            dt_creation TEXT NOT NULL,
            dt_expiration TEXT,
            channel_id INTEGER NOT NULL,
            FOREIGN KEY (channel_id) REFERENCES Channel(id) ON DELETE CASCADE
        );

        CREATE TABLE IF NOT EXISTS Subscription (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            res_type TEXT NOT NULL CHECK (res_type = 'subscription'),
            resource_name TEXT NOT NULL,
            evt INTEGER NOT NULL CHECK (evt IN (1, 2)),
            endpoint TEXT NOT NULL,
            dt_creation TEXT NOT NULL,
            dt_expiration TEXT,
            channel_id INTEGER NOT NULL,
            FOREIGN KEY (channel_id) REFERENCES Channel(id) ON DELETE CASCADE
        );

        -- Unicidade do resource_name dentro do recurso-pai (necessario para os ON CONFLICT)
        CREATE UNIQUE INDEX IF NOT EXISTS UX_Application ON Application(resource_name);
        CREATE UNIQUE INDEX IF NOT EXISTS UX_Channel ON Channel(application_id, resource_name);
        CREATE UNIQUE INDEX IF NOT EXISTS UX_Data_record ON Data_record(channel_id, resource_name);
        CREATE UNIQUE INDEX IF NOT EXISTS UX_Subscription ON Subscription(channel_id, resource_name);
        ";
        command.ExecuteNonQuery();
    }

    // Insere os dados de exemplo obrigatórios (igual a Data/seed.sql), só numa BD vazia
    private void SeedDatabase()
    {
        using var connection = OpenConnection();

        using (var check = connection.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM Application;";
            if ((long)check.ExecuteScalar()! > 0)
                return;
        }

        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            INSERT OR IGNORE INTO Application (res_type, resource_name, resource_desc, dt_creation)
            VALUES ('application', 'app1', 'Main application', '2026-11-20T00:00:00');

            INSERT OR IGNORE INTO Channel (res_type, resource_name, resource_desc, dt_creation, application_id)
            SELECT 'channel', 'channel1', 'Main channel', '2026-11-20T00:00:00', id
            FROM Application WHERE resource_name = 'app1';

            INSERT OR IGNORE INTO Data_record
                (res_type, resource_name, content_type, content, dt_creation, dt_expiration, channel_id)
            SELECT 'data-record', 'dr1', 'application/json', '{""humidity"":50}',
                   '2026-11-20T00:00:00', NULL, c.id
            FROM Channel c JOIN Application a ON a.id = c.application_id
            WHERE a.resource_name = 'app1' AND c.resource_name = 'channel1';

            INSERT OR IGNORE INTO Subscription
                (res_type, resource_name, evt, endpoint, dt_creation, dt_expiration, channel_id)
            SELECT 'subscription', 'sub1', 1, 'http://localhost:5000/notifications',
                   '2026-11-20T00:00:00', NULL, c.id
            FROM Channel c JOIN Application a ON a.id = c.application_id
            WHERE a.resource_name = 'app1' AND c.resource_name = 'channel1';
        ";
        command.ExecuteNonQuery();
    }

    private static string Now() =>
        DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    private static string? NullableString(SqliteDataReader reader, int index) =>
        reader.IsDBNull(index) ? null : reader.GetString(index);

    private static List<string> ReadPaths(SqliteCommand command, string prefix)
    {
        var paths = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            paths.Add(prefix + Uri.EscapeDataString(reader.GetString(0)));
        return paths;
    }

    // ------------------------------------------------------------------
    // APPLICATION
    // ------------------------------------------------------------------

    /* // GET /api/solid  (solid-discovery)
    public List<string> GetApplicationPaths()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT resource_name FROM Application ORDER BY id";
        return ReadPaths(command, "/api/solid/");
    } */

    // GET /api/solid/{app}
    public Dictionary<string, object?>? GetApplication(string app)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            SELECT res_type, resource_name, resource_desc, dt_creation
            FROM Application
            WHERE resource_name = @app
            LIMIT 1;
        ";
        command.Parameters.AddWithValue("@app", app);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return new Dictionary<string, object?>
        {
            ["res-type"] = reader.GetString(0),
            ["resource-name"] = reader.GetString(1),
            ["resource-desc"] = NullableString(reader, 2),
            ["dt-creation"] = reader.GetString(3)
        };
    }

    /* // GET /api/solid/{app}  (solid-discovery) -> caminhos dos channels; null se a application não existir
    public List<string>? GetChannelPaths(string app)
    {
        using var connection = OpenConnection();

        int? applicationId = GetApplicationId(connection, app);
        if (applicationId is null)
            return null;

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT resource_name FROM Channel WHERE application_id = @applicationId ORDER BY id";
        command.Parameters.AddWithValue("@applicationId", applicationId.Value);

        return ReadPaths(command, $"/api/solid/{Uri.EscapeDataString(app)}/");
    } */

    // POST /api/solid
    public Dictionary<string, object?> CreateApplication(string? name, string? description)
    {
        string finalName = string.IsNullOrWhiteSpace(name) ? $"application-{Guid.NewGuid():N}" : name.Trim();
        string creationTime = Now();

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            INSERT INTO Application (res_type, resource_name, resource_desc, dt_creation)
            VALUES ('application', @name, @description, @creationTime)
            ON CONFLICT(resource_name) DO NOTHING;
        ";
        command.Parameters.AddWithValue("@name", finalName);
        command.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
        command.Parameters.AddWithValue("@creationTime", creationTime);

        // Nome já existente -> acrescenta sufixo único
        if (command.ExecuteNonQuery() == 0)
        {
            finalName = $"{finalName}-{Guid.NewGuid():N}";
            command.Parameters["@name"].Value = finalName;
            command.ExecuteNonQuery();
        }

        return new Dictionary<string, object?>
        {
            ["res-type"] = "application",
            ["resource-name"] = finalName,
            ["resource-desc"] = description,
            ["dt-creation"] = creationTime
        };
    }

    // PUT /api/solid/{app}
    public Dictionary<string, object?>? UpdateApplication(string app, string? description)
    {
        using (var connection = OpenConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText =
            @"
                UPDATE Application
                SET resource_desc = @description
                WHERE resource_name = @app;
            ";
            command.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
            command.Parameters.AddWithValue("@app", app);

            if (command.ExecuteNonQuery() == 0)
                return null;
        }

        return GetApplication(app);
    }

    // DELETE /api/solid/{app}  (em cascata: channels, data-records e subscriptions)
    public bool DeleteApplication(string app)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Application WHERE resource_name = @app;";
        command.Parameters.AddWithValue("@app", app);

        return command.ExecuteNonQuery() > 0;
    }

    private static int? GetApplicationId(SqliteConnection connection, string app)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id FROM Application WHERE resource_name = @app LIMIT 1;";
        command.Parameters.AddWithValue("@app", app);

        object? result = command.ExecuteScalar();
        return result is null || result == DBNull.Value ? null : Convert.ToInt32(result);
    }

    // ------------------------------------------------------------------
    // CHANNEL
    // ------------------------------------------------------------------

    // POST /api/solid/{app}   (null se a application não existir)
    public Dictionary<string, object?>? CreateChannel(string app, string? name, string? description)
    {
        using var connection = OpenConnection();

        int? applicationId = GetApplicationId(connection, app);
        if (applicationId is null)
            return null;

        string finalName = string.IsNullOrWhiteSpace(name) ? $"channel-{Guid.NewGuid():N}" : name.Trim();
        string creationTime = Now();

        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            INSERT INTO Channel (res_type, resource_name, resource_desc, dt_creation, application_id)
            VALUES ('channel', @name, @description, @creationTime, @applicationId)
            ON CONFLICT(application_id, resource_name) DO NOTHING;
        ";
        command.Parameters.AddWithValue("@name", finalName);
        command.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
        command.Parameters.AddWithValue("@creationTime", creationTime);
        command.Parameters.AddWithValue("@applicationId", applicationId.Value);

        if (command.ExecuteNonQuery() == 0)
        {
            finalName = $"{finalName}-{Guid.NewGuid():N}";
            command.Parameters["@name"].Value = finalName;
            command.ExecuteNonQuery();
        }

        return new Dictionary<string, object?>
        {
            ["res-type"] = "channel",
            ["resource-name"] = finalName,
            ["resource-desc"] = description,
            ["dt-creation"] = creationTime
        };
    }

    // GET /api/solid/{app}/{ch}
    public Dictionary<string, object?>? GetChannel(string app, string ch)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            SELECT c.res_type, c.resource_name, c.resource_desc, c.dt_creation
            FROM Channel c
            JOIN Application a ON a.id = c.application_id
            WHERE a.resource_name = @app AND c.resource_name = @ch
            LIMIT 1;
        ";
        command.Parameters.AddWithValue("@app", app);
        command.Parameters.AddWithValue("@ch", ch);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return new Dictionary<string, object?>
        {
            ["res-type"] = reader.GetString(0),
            ["resource-name"] = reader.GetString(1),
            ["resource-desc"] = NullableString(reader, 2),
            ["dt-creation"] = reader.GetString(3)
        };
    }

    // GET /api/solid/{app}/{ch}  (solid-discovery: data-record)
    public List<string> GetDataRecordPaths(ChannelRef channel)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT resource_name FROM Data_record WHERE channel_id = @id ORDER BY id;";
        command.Parameters.AddWithValue("@id", channel.Id);

        return ReadPaths(command, BasePath(channel) + "/");
    }

    // GET /api/solid/{app}/{ch}  (solid-discovery: subscription)
    public List<string> GetSubscriptionPaths(ChannelRef channel)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT resource_name FROM Subscription WHERE channel_id = @id ORDER BY id;";
        command.Parameters.AddWithValue("@id", channel.Id);

        return ReadPaths(command, BasePath(channel) + "/subs/");
    }

    // PUT /api/solid/{app}/{ch}
    public Dictionary<string, object?>? UpdateChannel(string app, string ch, string? description)
    {
        using (var connection = OpenConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText =
            @"
                UPDATE Channel
                SET resource_desc = @description
                WHERE resource_name = @ch
                  AND application_id = (SELECT id FROM Application WHERE resource_name = @app);
            ";
            command.Parameters.AddWithValue("@description", (object?)description ?? DBNull.Value);
            command.Parameters.AddWithValue("@ch", ch);
            command.Parameters.AddWithValue("@app", app);

            if (command.ExecuteNonQuery() == 0)
                return null;
        }

        return GetChannel(app, ch);
    }

    // DELETE /api/solid/{app}/{ch}  (em cascata: data-records e subscriptions)
    public bool DeleteChannel(string app, string ch)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            DELETE FROM Channel
            WHERE resource_name = @ch
              AND application_id = (SELECT id FROM Application WHERE resource_name = @app);
        ";
        command.Parameters.AddWithValue("@ch", ch);
        command.Parameters.AddWithValue("@app", app);

        return command.ExecuteNonQuery() > 0;
    }

    // Resolve application + channel (comparação exata)
    public ChannelRef? FindChannel(string app, string ch)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            SELECT c.id, a.resource_name, c.resource_name
            FROM Application a
            JOIN Channel c ON c.application_id = a.id
            WHERE a.resource_name = @app
              AND c.resource_name = @ch
            LIMIT 1;
        ";
        command.Parameters.AddWithValue("@app", app);
        command.Parameters.AddWithValue("@ch", ch);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return new ChannelRef(reader.GetInt32(0), reader.GetString(1), reader.GetString(2));
    }

    private static string BasePath(ChannelRef channel) =>
        $"/api/solid/{Uri.EscapeDataString(channel.AppName)}/{Uri.EscapeDataString(channel.ChannelName)}";

    // ------------------------------------------------------------------
    // DATA-RECORD
    // ------------------------------------------------------------------

    // POST /api/solid/{app}/{ch}  (res-type = data-record)
    public Dictionary<string, object?> CreateDataRecord(
        ChannelRef channel, string? name, string contentType, string content, string? dtExpiration)
    {
        string finalName = string.IsNullOrWhiteSpace(name) ? $"dr-{Guid.NewGuid():N}" : name.Trim();
        string creationTime = Now();

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            INSERT INTO Data_record (res_type, resource_name, content_type, content, dt_creation, dt_expiration, channel_id)
            VALUES ('data-record', @resource_name, @content_type, @content, @dt_creation, @dt_expiration, @channel_id)
            ON CONFLICT(channel_id, resource_name) DO NOTHING;
        ";
        command.Parameters.AddWithValue("@resource_name", finalName);
        command.Parameters.AddWithValue("@content_type", contentType);
        command.Parameters.AddWithValue("@content", content);
        command.Parameters.AddWithValue("@dt_creation", creationTime);
        command.Parameters.AddWithValue("@dt_expiration", string.IsNullOrEmpty(dtExpiration) ? DBNull.Value : dtExpiration);
        command.Parameters.AddWithValue("@channel_id", channel.Id);

        if (command.ExecuteNonQuery() == 0)
        {
            finalName = $"{finalName}-{Guid.NewGuid():N}";
            command.Parameters["@resource_name"].Value = finalName;
            command.ExecuteNonQuery();
        }

        return new Dictionary<string, object?>
        {
            ["res-type"] = "data-record",
            ["resource-name"] = finalName,
            ["content-type"] = contentType,
            ["content"] = content,
            ["dt-creation"] = creationTime,
            ["dt-expiration"] = dtExpiration ?? string.Empty
        };
    }

    // GET /api/solid/{app}/{ch}/{dr}
    public Dictionary<string, object?>? GetDataRecord(string app, string ch, string dr)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            SELECT dr.res_type, dr.resource_name, dr.content_type, dr.content,
                   dr.dt_creation, dr.dt_expiration
            FROM Data_record dr
            JOIN Channel c     ON c.id = dr.channel_id
            JOIN Application a ON a.id = c.application_id
            WHERE a.resource_name = @app
            AND c.resource_name = @ch
            AND dr.resource_name = @dr
            LIMIT 1;
        ";
        command.Parameters.AddWithValue("@app", app);
        command.Parameters.AddWithValue("@ch", ch);
        command.Parameters.AddWithValue("@dr", dr);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return new Dictionary<string, object?>
        {
            ["res-type"] = reader.GetString(0),
            ["resource-name"] = reader.GetString(1),
            ["content-type"] = reader.GetString(2),
            ["content"] = reader.GetString(3),
            ["dt-creation"] = reader.GetString(4),
            ["dt-expiration"] = NullableString(reader, 5) ?? string.Empty
        };
    }

    // DELETE /api/solid/{app}/{ch}/{dr}
    public bool DeleteDataRecord(string app, string ch, string dr)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            DELETE FROM Data_record
            WHERE resource_name = @dr
              AND channel_id IN (
                SELECT c.id
                FROM Channel c
                JOIN Application a ON a.id = c.application_id
                WHERE a.resource_name = @app
                  AND c.resource_name = @ch
              );
        ";
        command.Parameters.AddWithValue("@app", app);
        command.Parameters.AddWithValue("@ch", ch);
        command.Parameters.AddWithValue("@dr", dr);

        return command.ExecuteNonQuery() > 0;
    }

    // R10: data-records cuja dt-expiration já passou (sem dt-expiration nunca expiram).
    // datetime() converte para UTC, por isso também aceita datas antigas gravadas com fuso horário.
    public List<(string App, string Channel, string Name)> GetExpiredDataRecords()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            SELECT a.resource_name, c.resource_name, d.resource_name
            FROM Data_record d
            JOIN Channel c     ON c.id = d.channel_id
            JOIN Application a ON a.id = c.application_id
            WHERE datetime(d.dt_expiration) < datetime('now');
        ";

        var expired = new List<(string App, string Channel, string Name)>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            expired.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));

        return expired;
    }

    // ------------------------------------------------------------------
    // SUBSCRIPTION
    // ------------------------------------------------------------------

    // POST /api/solid/{app}/{ch}  (res-type = subscription)
    public Dictionary<string, object?> CreateSubscription(
        ChannelRef channel, string? name, int evt, string endpoint, string? dtExpiration)
    {
        string finalName = string.IsNullOrWhiteSpace(name) ? $"sub-{Guid.NewGuid():N}" : name.Trim();
        string creationTime = Now();

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            INSERT INTO Subscription (res_type, resource_name, evt, endpoint, dt_creation, dt_expiration, channel_id)
            VALUES ('subscription', @resource_name, @evt, @endpoint, @dt_creation, @dt_expiration, @channel_id)
            ON CONFLICT(channel_id, resource_name) DO NOTHING;
        ";
        command.Parameters.AddWithValue("@resource_name", finalName);
        command.Parameters.AddWithValue("@evt", evt);
        command.Parameters.AddWithValue("@endpoint", endpoint);
        command.Parameters.AddWithValue("@dt_creation", creationTime);
        command.Parameters.AddWithValue("@dt_expiration", string.IsNullOrEmpty(dtExpiration) ? DBNull.Value : dtExpiration);
        command.Parameters.AddWithValue("@channel_id", channel.Id);

        if (command.ExecuteNonQuery() == 0)
        {
            finalName = $"{finalName}-{Guid.NewGuid():N}";
            command.Parameters["@resource_name"].Value = finalName;
            command.ExecuteNonQuery();
        }

        return new Dictionary<string, object?>
        {
            ["res-type"] = "subscription",
            ["resource-name"] = finalName,
            ["evt"] = evt,
            ["endpoint"] = endpoint,
            ["dt-creation"] = creationTime,
            ["dt-expiration"] = dtExpiration ?? string.Empty
        };
    }

    public List<string> GetSubscriptionEndpoints(int channelId, int evt)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            SELECT DISTINCT endpoint
            FROM Subscription
            WHERE channel_id = @channelId AND evt = @evt;
        ";
        command.Parameters.AddWithValue("@channelId", channelId);
        command.Parameters.AddWithValue("@evt", evt);

        var endpoints = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            endpoints.Add(reader.GetString(0));

        return endpoints;
    }

    // GET /api/solid/{app}/{ch}/subs/{sub}
    public Dictionary<string, object?>? GetSubscription(string app, string ch, string sub)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            SELECT s.res_type, s.resource_name, s.evt, s.endpoint,
                   s.dt_creation, s.dt_expiration
            FROM Subscription s
            JOIN Channel c     ON c.id = s.channel_id
            JOIN Application a ON a.id = c.application_id
            WHERE a.resource_name = @app
            AND c.resource_name = @ch
            AND s.resource_name = @sub
            LIMIT 1;
        ";
        command.Parameters.AddWithValue("@app", app);
        command.Parameters.AddWithValue("@ch", ch);
        command.Parameters.AddWithValue("@sub", sub);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return new Dictionary<string, object?>
        {
            ["res-type"] = reader.GetString(0),
            ["resource-name"] = reader.GetString(1),
            ["evt"] = reader.GetInt32(2),
            ["endpoint"] = reader.GetString(3),
            ["dt-creation"] = reader.GetString(4),
            ["dt-expiration"] = NullableString(reader, 5) ?? string.Empty
        };
    }

    // DELETE /api/solid/{app}/{ch}/subs/{sub}
    public bool DeleteSubscription(string app, string ch, string sub)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
        @"
            DELETE FROM Subscription
            WHERE id IN (
                SELECT s.id
                FROM Subscription s
                JOIN Channel c     ON c.id = s.channel_id
                JOIN Application a ON a.id = c.application_id
                WHERE a.resource_name = @app
                AND c.resource_name = @ch
                AND s.resource_name = @sub
            );
        ";
        command.Parameters.AddWithValue("@app", app);
        command.Parameters.AddWithValue("@ch", ch);
        command.Parameters.AddWithValue("@sub", sub);

        return command.ExecuteNonQuery() > 0;
    }

    // R10: apaga as subscriptions cuja dt-expiration já passou
    public void DeleteExpiredSubscriptions()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Subscription WHERE datetime(dt_expiration) < datetime('now');";
        command.ExecuteNonQuery();
    }

    public List<string> Discover(string resType, string? app = null)
    {
        string filter = app is null ? "" : " WHERE a.resource_name = @app";

        string sql = resType switch
        {
            "application" =>
                "SELECT a.resource_name FROM Application a" + filter + " ORDER BY a.id",

            "channel" =>
                @"SELECT a.resource_name, c.resource_name
                  FROM Channel c
                  JOIN Application a ON a.id = c.application_id" + filter + " ORDER BY c.id",

            "data-record" =>
                @"SELECT a.resource_name, c.resource_name, d.resource_name
                  FROM Data_record d
                  JOIN Channel c     ON c.id = d.channel_id
                  JOIN Application a ON a.id = c.application_id" + filter + " ORDER BY d.id",

            // O nó virtual 'subs' faz parte do caminho das subscriptions
            "subscription" =>
                @"SELECT a.resource_name, c.resource_name, 'subs', s.resource_name
                  FROM Subscription s
                  JOIN Channel c     ON c.id = s.channel_id
                  JOIN Application a ON a.id = c.application_id" + filter + " ORDER BY s.id",

            _ => throw new ArgumentException($"Tipo de recurso inválido: {resType}")
        };

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (app is not null)
            command.Parameters.AddWithValue("@app", app);

        var paths = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            // Junta as colunas (app, channel, ...) num caminho: /api/solid/app1/channel1/dr1
            var parts = new List<string>();
            for (int i = 0; i < reader.FieldCount; i++)
                parts.Add(Uri.EscapeDataString(reader.GetString(i)));

            paths.Add("/api/solid/" + string.Join("/", parts));
        }

        return paths;
    }
}