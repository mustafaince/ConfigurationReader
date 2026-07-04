CREATE TABLE IF NOT EXISTS configurations (
    id BIGSERIAL PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    type VARCHAR(50) NOT NULL,
    value TEXT NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    application_name VARCHAR(200) NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_configurations_application_name_name UNIQUE (application_name, name)
);

CREATE INDEX IF NOT EXISTS ix_configurations_application_active
    ON configurations (application_name, is_active);

INSERT INTO configurations (name, type, value, is_active, application_name)
VALUES
    ('SiteName', 'string', 'soty.io', TRUE, 'SERVICE-A'),
    ('IsBasketEnabled', 'bool', '1', TRUE, 'SERVICE-B'),
    ('MaxItemCount', 'int', '50', FALSE, 'SERVICE-A')
ON CONFLICT (application_name, name) DO NOTHING;
