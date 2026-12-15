CREATE TABLE guests (
    id uuid PRIMARY KEY,
    display_name text NOT NULL CHECK (length(display_name) BETWEEN 1 AND 24),
    token_hash bytea NOT NULL UNIQUE CHECK (octet_length(token_hash) = 32)
);

CREATE TABLE challenges (
    week date PRIMARY KEY CHECK (extract(isodow FROM week) = 1),
    starts_at timestamptz NOT NULL CHECK (starts_at = (week::timestamp AT TIME ZONE 'UTC')),
    ends_at timestamptz NOT NULL CHECK (ends_at = starts_at + interval '168 hours'),
    seed integer NOT NULL,
    schema_version integer NOT NULL,
    generator_version text NOT NULL,
    content_version text NOT NULL,
    rules_version text NOT NULL,
    -- BYTEA retains whitespace, escaping and key order across restarts.
    payload bytea NOT NULL,
    map_hash text NOT NULL CHECK (map_hash = encode(sha256(payload), 'hex')),
    UNIQUE (week, map_hash, rules_version)
);
CREATE FUNCTION immutable_challenge() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'Published challenges are immutable';
END; $$;
CREATE TRIGGER prevent_change BEFORE UPDATE OR DELETE ON challenges
    FOR EACH ROW EXECUTE FUNCTION immutable_challenge();

CREATE TABLE attempts (
    id uuid PRIMARY KEY,
    player uuid NOT NULL REFERENCES guests,
    week date NOT NULL,
    map_hash text NOT NULL,
    rules_version text NOT NULL,
    FOREIGN KEY (week, map_hash, rules_version) REFERENCES challenges (week, map_hash, rules_version),
    started_at timestamptz NOT NULL,
    expires_at timestamptz NOT NULL CHECK (expires_at > started_at),
    elapsed_ms integer CHECK (elapsed_ms > 0),
    proof jsonb,
    receipt jsonb,
    CHECK ((elapsed_ms IS NULL AND proof IS NULL AND receipt IS NULL) OR
           (elapsed_ms IS NOT NULL AND proof IS NOT NULL AND receipt IS NOT NULL))
);
CREATE INDEX player_attempts ON attempts (player, week);

CREATE TABLE bests (
    week date NOT NULL REFERENCES challenges,
    player uuid NOT NULL REFERENCES guests,
    elapsed_ms integer NOT NULL CHECK (elapsed_ms > 0),
    attempt uuid NOT NULL UNIQUE REFERENCES attempts,
    PRIMARY KEY (week, player)
);
CREATE INDEX bests_by_time ON bests (week, elapsed_ms, player);
