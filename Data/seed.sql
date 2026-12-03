-- SOLID - Dados de exemplo obrigatórios pelo enunciado
-- Executar depois de schema.sql.

PRAGMA foreign_keys = ON;

INSERT OR IGNORE INTO Application (res_type, resource_name, resource_desc, dt_creation)
VALUES ('application', 'app1', 'Main application', '2026-11-20T00:00:00');

INSERT OR IGNORE INTO Channel (res_type, resource_name, resource_desc, dt_creation, application_id)
SELECT 'channel', 'channel1', 'Main channel', '2026-11-20T00:00:00', id
FROM Application WHERE resource_name = 'app1';

INSERT OR IGNORE INTO Data_record
    (res_type, resource_name, content_type, content, dt_creation, dt_expiration, channel_id)
SELECT 'data-record', 'dr1', 'application/json', '{"humidity":50}',
       '2026-11-20T00:00:00', NULL, c.id
FROM Channel c JOIN Application a ON a.id = c.application_id
WHERE a.resource_name = 'app1' AND c.resource_name = 'channel1';

INSERT OR IGNORE INTO Subscription
    (res_type, resource_name, evt, endpoint, dt_creation, dt_expiration, channel_id)
SELECT 'subscription', 'sub1', 1, 'http://localhost:5000/notifications',
       '2026-11-20T00:00:00', NULL, c.id
FROM Channel c JOIN Application a ON a.id = c.application_id
WHERE a.resource_name = 'app1' AND c.resource_name = 'channel1';