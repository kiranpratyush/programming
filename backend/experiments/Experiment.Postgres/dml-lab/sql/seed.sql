-- SQL practice: DDL + seed data with deliberate edge cases
-- Re-runnable: drops and recreates everything.

DROP TABLE IF EXISTS orders, banned, users, emp CASCADE;

-- ---------- DDL ----------

CREATE TABLE emp (
    id        INT PRIMARY KEY,
    name      TEXT NOT NULL,
    dept      TEXT,              -- nullable on purpose
    salary    INT,               -- nullable on purpose
    bonus     INT,               -- mostly NULL
    hired_at  DATE NOT NULL
);

CREATE TABLE users (
    id    INT PRIMARY KEY,
    name  TEXT NOT NULL,
    city  TEXT                   -- nullable on purpose
);

CREATE TABLE orders (
    id          INT PRIMARY KEY,
    user_id     INT NOT NULL REFERENCES users(id),
    status      TEXT,            -- 'paid' | 'pending' | 'refunded' | NULL
    amount      NUMERIC(10,2) NOT NULL,
    created_at  TIMESTAMP NOT NULL
);

CREATE TABLE banned (
    user_id  INT                 -- NO constraint: allows NULL (for the NOT IN trap)
);

-- ---------- SEED ----------

INSERT INTO emp (id, name, dept, salary, bonus, hired_at) VALUES
  (1,  'Asha',    'eng',   120000, 10000, '2021-01-10'),
  (2,  'Bharat',  'eng',   120000, NULL,  '2021-06-01'),  -- salary tie with Asha
  (3,  'Chitra',  'eng',   95000,  5000,  '2022-03-15'),
  (4,  'Dev',     'eng',   80000,  NULL,  '2023-07-20'),
  (5,  'Esha',    'sales', 70000,  15000, '2020-11-05'),
  (6,  'Farhan',  'sales', 70000,  NULL,  '2022-01-01'),  -- salary tie
  (7,  'Gita',    'sales', 65000,  NULL,  '2023-02-14'),
  (8,  'Hari',    'hr',    60000,  2000,  '2019-08-30'),
  (9,  'Isha',    'hr',    NULL,   NULL,  '2024-01-08'),  -- NULL salary
  (10, 'Jay',     NULL,    55000,  NULL,  '2024-05-01'),  -- NULL dept
  (11, 'Kiran',   NULL,    58000,  1000,  '2024-05-01');  -- NULL dept, same hire date as Jay

INSERT INTO users (id, name, city) VALUES
  (1, 'Ravi',   'Bengaluru'),
  (2, 'Sneha',  'Mumbai'),
  (3, 'Tarun',  'Bengaluru'),
  (4, 'Uma',    NULL),           -- NULL city
  (5, 'Vikram', 'Delhi'),        -- has only non-paid orders
  (6, 'Wasim',  'Pune');         -- has NO orders at all

INSERT INTO orders (id, user_id, status, amount, created_at) VALUES
  (1,  1, 'paid',     500.00, '2026-11-01 10:00'),
  (2,  1, 'paid',     250.00, '2026-11-05 09:30'),
  (3,  1, 'refunded', 250.00, '2026-11-05 09:30'),  -- same ts + amount as #2 (tiebreaker needed)
  (4,  2, 'paid',     900.00, '2026-11-02 14:00'),
  (5,  2, 'pending',  100.00, '2026-11-20 18:45'),
  (6,  3, 'paid',     300.00, '2026-11-03 11:15'),
  (7,  3, 'paid',     300.00, '2026-11-10 11:15'),  -- amount tie within user
  (8,  3, NULL,       150.00, '2026-11-12 08:00'),  -- NULL status
  (9,  4, 'paid',     1200.00,'2026-11-04 16:20'),
  (10, 5, 'pending',  400.00, '2026-11-06 12:00'),
  (11, 5, 'refunded', 400.00, '2026-11-08 12:00');

INSERT INTO banned (user_id) VALUES
  (1), (2), (NULL);              -- the NULL poisons NOT IN
