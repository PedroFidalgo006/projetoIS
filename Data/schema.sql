-- SOLID - Esquema da base de dados SQLite
PRAGMA foreign_keys = ON;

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

-- Unicidade do resource_name dentro do recurso-pai
CREATE UNIQUE INDEX IF NOT EXISTS UX_Application ON Application(resource_name);
CREATE UNIQUE INDEX IF NOT EXISTS UX_Channel ON Channel(application_id, resource_name);
CREATE UNIQUE INDEX IF NOT EXISTS UX_Data_record ON Data_record(channel_id, resource_name);
CREATE UNIQUE INDEX IF NOT EXISTS UX_Subscription ON Subscription(channel_id, resource_name);