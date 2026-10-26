SELECT 'CREATE DATABASE txn_lab'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'txn_lab')\gexec

\connect txn_lab

-- Lets the observer read every physical row version (dead ones too) later.
CREATE EXTENSION IF NOT EXISTS pageinspect;

CREATE TABLE IF NOT EXISTS accounts (
    id      int     PRIMARY KEY,
    owner   text    NOT NULL,
    balance numeric NOT NULL CHECK (balance >= 0)
);

INSERT INTO accounts (id, owner, balance) VALUES
    (1, 'alice', 1000),
    (2, 'bob',    500),
    (3, 'carol',  250)
ON CONFLICT (id) DO NOTHING;
