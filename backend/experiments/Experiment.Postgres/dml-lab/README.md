# Project: StagePass, a ticketing backend that survives concurrency

Source: _The Art of PostgreSQL_, Part VII "Data Manipulation and Concurrency Control" (chapters 34–40, book pages 291–347).

Goal: build the database layer of a small event-ticketing app (like District, BookMyShow or Insider). The book uses tweets and retweets. Here you use **events** and **"interested" clicks**. A viral concert gets thousands of clicks per second, which is the same hot-row problem as the book's retweet counter. Every chapter of Part VII becomes one milestone. For each milestone you show the SQL **and** the proof (output, timing, error message).

Write the SQL scripts and the C# code **yourself**. Claude reviews them; Claude does not write them. The only files given to you are the partner CSVs in `data/` (milestone M11).

Run everything against the Postgres 18 container from `../compose.yaml` (`docker compose up -d`). Use a separate database (yours is `dml_learn`). `dml-lab/` is bind-mounted at `/lab`, so scripts run as `\i /lab/sql/…`.

---

## Definition of done

1. **Scripts:** one file per milestone in `sql/` (`m01-insert.sql`, `m02-update.sql`, …). Each script runs cleanly from scratch with `psql -f`. Experiments that should leave nothing behind end with `rollback;`.
2. **Two-session experiments:** for every experiment that needs two `psql` windows, write a short timeline in `learning.md`, like this:
   ```text
   t1  A: begin isolation level repeatable read;
   t2  B: ...
   t3  A: commit;      -> B gets ERROR 40001
   ```
3. **C# tools:** two console programs next to the web app: `StagePass.Bench` (M7) and `StagePass.CacheDaemon` (M10).
4. **The log:** one session entry in my Postgres log (`~/brain/sources/postgres-learning-log.md`) per milestone with **prediction, proof, break it**, the same as in my networking log (`~/brain/sources/backend-networking.md`).
5. **The learning artifact:** one page, _"Why my 'interested' counter doesn't fall over"_. It follows one click from the HTTP request to the number on screen, and uses your own benchmark numbers. You write it; Claude reviews it and helps publish it.

When you can't explain a step without notes, that step is not done.

---

## Where to spend your time

Not every milestone is worth the same for backend work. Spend your time in this order:

| Priority | Milestones | Why | Budget |
| --- | --- | --- | --- |
| **Core** | M6, M7, M11, M12, Capstone | Overbooking and lost updates, hot rows, import pipelines, production failure modes. These are the bugs you will meet at work and the topics of system-design interviews. Do every step, including "break it". | Most of your time |
| **Medium** | M8, M10, M9.1–9.4 | The *ideas* (cache invalidation, event-driven updates, why a counter trigger brings the hot row back) are core. The specific tools are used less in industry, where Redis plus an outbox table or Kafka is more common. Do them, but don't polish. | ~1 session each |
| **Fast** | M1 (rest), M2, M3, M4, M5.1 | Daily habits (`returning`, double-check keys, safe deletes, MVCC basics) that you already half know. Write the scripts, keep the log short. | M2–M5 together in ~1 session |
| **Optional** | M5.2b–5.3 (table swap), M9.5 (event triggers) | Niche. Partitioning with `drop partition` is the modern answer to "delete old logs". | Skip unless curious |

Seed data is setup, not the lesson. Ask Claude for it.

---

## Book coverage map

| Book section (chapter)                              | Milestone |
| --------------------------------------------------- | --------- |
| 34 Another Small Application: normal forms          | M0        |
| 35.1 Insert Into, multi-row `values`, `copy`        | M1        |
| 35.2 Insert Into … Select, CTE + `cross join`       | M1        |
| 35.3 Update, `returning`, "double check" key        | M2        |
| 35.4 Inserting rows from a parameterised select     | M1        |
| 35.5 Delete, data-modifying CTE, anti-join          | M3        |
| 35.6 Tuples and Rows (MVCC, `xmin`/`xmax`)          | M4        |
| 35.7 Truncate (MVCC-safe, rollback)                 | M5        |
| 35.8 Delete but keep a few rows (table swap)        | M5        |
| 36.1–36.2 Isolation levels, phenomena, SSI          | M6        |
| 36.3 Concurrent updates and isolation               | M6        |
| 36.4 Modeling for concurrency (update → insert)     | M7        |
| 36.5 Putting concurrency to the test (benchmark)    | M7        |
| 37 Views, materialized views, `refresh concurrently`| M8        |
| 38.1 Transactional event-driven processing          | M9        |
| 38.2 Trigger and counters anti-pattern (the race)   | M9        |
| 38.3 Fixing it with `on conflict do update`         | M9        |
| 38.4 Event triggers (read only)                     | M9 extra  |
| 39.1–39.2 `listen`/`notify`, `pg_notify` trigger    | M10       |
| 39.3 Notifications and cache maintenance (daemon)   | M10       |
| 39.4–39.5 Limitations, driver support               | M10       |
| 40.1 Batch update: temp table, `update … from`      | M11       |
| 40.2 Concurrency patterns, `lock table`             | M11       |
| 40.3 `on conflict do nothing`                       | M11       |
| (beyond the book) timeouts, deadlocks, EF Core, migrations, pooling | M12 |

Things marked **(beyond the book)** come from the PostgreSQL docs. They fill gaps you will need in a real backend.

---

## M0: Model it (chapter 34) (Done)

1. On paper, here is the flat table a "quick prototype" would use:
   `booking_export(booking_id, booked_on date, booked_hour time, user_handle, user_bio, user_city, event_title, event_starts_at, venue_name, venue_city, venue_capacity, seats, interested_count)`.
   For each normal form (1NF, 2NF, 3NF), name the column(s) that break it and say why. Then name one **concurrency** reason the flat design hurts (the book's argument: a bio change rewrites every row).
2. Write `sql/m00-schema.sql`. Put it in schema `stagepass` and do it all in **one transaction**. You need at least these tables:
   - `users(userid, handle unique, display_name, bio, city)`
   - `follower(follower, following)`: composite primary key
   - `venue(venueid integer primary key, name, city, capacity, phone, website, opened)`: `venueid` comes **from the partner** (see M11), so it is not generated
   - `event(eventid, venueid → venue, organizer → users, title, starts_at timestamptz, interested bigint default 0, going bigint default 0)`: yes, counters on the row. That is deliberate. You remove them in M7.
   - `booking(bookingid, eventid, userid, seats int check (seats > 0), booked_at timestamptz default now())`
3. Load the August venues first (see M11 step 1, plain `\copy` is enough for now) so that events have venues.

## M1: Insert (35.1, 35.2, 35.4)
1. Insert one user with `default` for the key and `returning userid`. Then insert ~30 users with a **single** multi-row `values`. Give some of them bios like `'fan of #arijit'`, `'crew of #prateek'`, `'organizer'`. (Done)
2. **Insert … select:** fill `follower` from the bios. "fan of #x" follows the user whose handle is `x`. Use `substring(bio from '…')` with a capture group, like the book. Run the `select` alone first and check it. (Done)
3. **CTE + cross join:** every member of a crew (`bio ~ '#crew'`) follows **every** organizer in their own city. Write it as `with crew as (…) insert into … select … cross join …`. (Done)
4. Insert 40 events by selecting from `venue` and `users`, not with hand-typed ids. (Done)
5. **Bulk load timing** (book tip: "consider using copy"). In C#, insert 100 000 bookings four ways and record the wall time for each:
   a) one `INSERT` per row in autocommit, b) one `INSERT` per row inside one transaction, c) multi-row `INSERT` of 1 000 rows per statement, d) `COPY` via Npgsql `BeginBinaryImport`.
   Before you run it, **predict** the ranking and the order of magnitude. Explain the gap between a) and b) in terms of WAL flushes at commit. (Done: a 315 529 ms, b 27 078 ms, c 2 710 ms, d 1 988 ms)

## M2: Update (35.3)

1. In an explicit transaction, set one user's `display_name` using **both** the surrogate key and the natural value (`where userid = :id and handle = :handle`), with `returning *`. Then `rollback`, and do it again with `commit`. (Done)
2. **Break it:** in session B, rename that handle and commit. Then run A's update again. It reports `UPDATE 0`. Write down why that result is a feature.(Done)
3. A set-based update that uses existing data: every user without a `display_name` gets one derived from `handle` (for example `arijit_singh` → `Arijit Singh`, using `initcap` and `replace`, or `case` + `substring`). Use `returning` to check it. *(PG 18 bonus: try `returning old.display_name, new.display_name` to see both before and after values in one statement.)* (DONE)
4. **(beyond the book)** `update … from`: raise `venue.capacity` by 10% for venues that host more than 3 events, with a join to an aggregated subquery. Compare it with the `update … from batch` you will write in M11.(DONE)

## M3: Delete (35.5)

1. Insert 6 test users by mistake ("users from another app"). Delete one with `where userid = … and handle = …` and `returning *`, inside `begin … commit`.(DONE)
2. Delete **all** users that have no bookings, no events and no followers, as a **data-modifying CTE** that returns a one-row summary: `min(userid), max(userid), count(*), array_agg(handle)`. From now on, this is your default pattern for any interactive delete. (Statement:

WITH deleted as (
delete from stagepass.users u where not exists (select 1 from stagepass.booking b where b.userid=u.userid)
and not exists (select 1 from stagepass.event e where e.organizer = u.userid)...
returning *
)) ()
3. **(beyond the book)** the same thing written as `delete … using …` (the join form that the book only points to in the docs). (Delete using let's reference another table)
4. **Break it:** try to delete a user who organises an event. Read the FK error, then decide: `on delete restrict`, `cascade` or `set null`? Write the reason in the log. (Cascade deletes the associated row also, set null sets that column with null, if there is no constraint that the column can not contain not null.)
5. **(beyond the book) Unindexed FK delete trap:** inside a rolled-back transaction, `drop index stagepass.booking_eventid;` and run `explain analyze delete from stagepass.event where eventid = 1;` (after M1.5 or with some bookings). Notice Postgres does a sequential scan on `booking` to verify the FK constraint. That is why FK columns need explicit indexes.

## M4: Tuples vs rows (35.6)

1. `select ctid, xmin, xmax, * from stagepass.event where eventid = 1;`
- A **tuple** is one physical version of a row; `ctid` = (page, offset) is where it sits. One logical row can have many tuples over time.
- `xmin`: txid that created the tuple. `xmax`: txid that deleted/updated it (0 = still current).
- UPDATE writes a new tuple and sets the old one's `xmax`. DELETE only sets `xmax`; no new tuple.
2. Session A: `begin; update event set title = title || '!' where eventid = 1;` Do not commit yet.
   Session B: run the same select. **Predict** before you look: which `ctid`/`xmin`/`xmax` does B see? Then commit A and look again.
- A (uncommitted) sees its own new tuple: new `ctid`, `xmin` = A's txid, `xmax` = 0.
- B sees the old tuple, old `ctid`/`xmin`, but `xmax` = A's txid. A writes `xmax` on the old tuple immediately; B checks that A hasn't committed and still treats the tuple as live.
- After A commits, B's next statement takes a fresh snapshot (Read Committed) and sees the new tuple.

3. Update the same row 10 times, then check `n_dead_tup`, `n_tup_upd`, and `n_tup_hot_upd` in `pg_stat_user_tables`. Run `vacuum (verbose) stagepass.event;` and read the output. Compare `n_tup_hot_upd` when updating an unindexed column (`title` or `interested`) vs an indexed column (`venueid` or `organizer`) — this is a **HOT (Heap-Only Tuple)** update, and it explains why updating indexed columns causes index bloat.
- `n_tup_upd` counts all updates; `n_tup_hot_upd` counts the HOT ones (a subset); `n_dead_tup` estimates dead tuples waiting for vacuum.
- Index entries point at a `ctid`. Every update makes a new tuple at a new `ctid`, so normally every index needs a new entry.
- HOT needs: no indexed column changed AND room on the same page. Then the new tuple is chained from the old one on the same page, indexes keep pointing at the old `ctid` and follow the chain: **no index entries are written**.
- Updating `title`: HOT, `n_tup_hot_upd` goes up, indexes unchanged.
- Updating `venueid`: not HOT. **Every** index (pkey, venueid, organizer) gets a new entry and the old entries become dead. That's index bloat.
- `vacuum` removes dead tuples (`n_dead_tup` goes to 0) and dead index entries.
- HOT chains can also be pruned on page access without vacuum, so `n_dead_tup` may drop after a plain `select`.
- `n_tup_hot_upd / n_tup_upd` = share of updates that skipped index writes. Low ratio = index write amplification and index bloat pressure. Note: non-HOT ≠ "indexed column changed" only; an unindexed update also goes non-HOT if the page is full (fix: lower `fillfactor`, e.g. 90).
- The ratio is a hint, not a bloat measurement. Measure bloat directly with `n_dead_tup` vs `n_live_tup`, or the `pgstattuple` extension.

```sql
select relname, n_tup_upd, n_tup_hot_upd,
       round(100.0 * n_tup_hot_upd / nullif(n_tup_upd, 0), 1) as hot_pct,
       n_live_tup, n_dead_tup, last_vacuum, last_autovacuum
from pg_stat_user_tables
where schemaname = 'stagepass';
```

### Can I run vacuum anytime? Does it block?
- Plain `VACUUM` takes a `SHARE UPDATE EXCLUSIVE` lock: **SELECT/INSERT/UPDATE/DELETE keep running**. It blocks only DDL (`ALTER TABLE`, `CREATE INDEX CONCURRENTLY`), and another vacuum/analyze on the same table.
- Its cost is I/O and CPU, throttled by `vacuum_cost_delay`/`vacuum_cost_limit` (autovacuum is throttled by default; manual vacuum is not).
- One catch: at the end it may truncate empty pages at the end of the file, which briefly takes an `ACCESS EXCLUSIVE` lock. Avoid with `vacuum (truncate false)`.
- Plain vacuum marks space reusable inside the table; it does **not** shrink the file. `VACUUM FULL` rewrites the table and shrinks it, but takes `ACCESS EXCLUSIVE`: **blocks all reads and writes**. Not for live production (use `pg_repack` instead).
- Vacuum can't remove tuples that an open transaction might still see. A long-running or idle-in-transaction session holds back cleanup on every table; check `pg_stat_activity` for old `xact_start`.

### Does it help in production?
- Autovacuum already does this automatically; it starts when dead tuples exceed `autovacuum_vacuum_threshold + autovacuum_vacuum_scale_factor * n_live_tup` (50 + 20% by default).
- Manual `vacuum (analyze)` helps after a big batch update/delete, so space is reusable and stats are fresh straight away.
- For hot, update-heavy tables, tune autovacuum per table instead of running it by hand: `alter table … set (autovacuum_vacuum_scale_factor = 0.02);`.
- Watch `n_dead_tup` and `last_autovacuum`: if dead tuples keep growing and autovacuum never finishes, look for long transactions first.

4. In one sentence of your own words: what is the difference between a **row** and a **tuple**?
- A row is the logical record a query returns; a tuple is one physical, versioned copy of it on disk. Updates create new tuples for the same row.

## M5: Truncate and keep a few (35.7, 35.8)

1. Run the book's experiment: `count(*)`, then `begin; truncate …; rollback;`, then `count(*)` again. Truncate is DDL and still MVCC-safe.
-  With truncate and rollback data comes back.
2. Create `stagepass.audit_log(id, at timestamptz, payload jsonb)` with 2 000 000 rows spread over 90 days (`generate_series`). Keep only the last 7 days, in two ways, timing each one:
   a) `delete … where at < now() - interval '7 days'`, then `vacuum`, and check the table size (`pg_total_relation_size`) before and after;
   b) the swap: `create table … (like … including all)`, `insert … select`, `drop`, `alter … rename`, all in one transaction.
3. **Break it:** while b) is running (put a `pg_sleep(20)` before `commit`), run `select count(*) from stagepass.audit_log` in session B. It blocks. In session C, find the `AccessExclusiveLock` in `pg_locks` joined with `pg_stat_activity`. Then write down when you would pick a) and when b). *(If you already ran `E4: TRUNCATE vs DELETE` in `../lock-lab`, reuse those notes instead of repeating.)*
**DONE**

## M6: Isolation and locking (36.1–36.3)

Run `\set ON_ERROR_ROLLBACK off` in both sessions first (the book explains why).

1. **Read committed, same row:** A and B both run `update event set interested = interested + 1 where eventid = 1 returning interested;`. A holds its transaction open, B blocks, A commits. What does B return? Was any increment lost?(DONE: No increment lost)
2. **Repeatable read, same row:** repeat with `start transaction isolation level repeatable read;`. Get `ERROR: could not serialize access due to concurrent update`, then type `commit;` and see `ROLLBACK`.(Done)
3. **Serializable:** repeat step 2. The error message is the same. (Done)
4. **Non-repeatable read:** A runs `select interested … ` twice. Between the two, B updates and commits. Do it under `read committed`, then under `repeatable read`. (Under read committed snapshot is taken at the beginning of the query , while in case of repeatable read snapshot is taken at the beginning of the first query)
5. **Phantom read** is not possible in Postgres at RR. Show it: A counts bookings for event 1 twice, while B inserts a booking in between.(In case of repeatable read snapshot is taken at the beginning of the first query so the result of a read query remains same)
6. **Write skew (beyond the book: this is what SSI is for):** give event 1 a venue with `capacity = 10`. A and B each run
   `select coalesce(sum(seats),0) from booking where eventid = 1` → see 8 → `insert … seats = 2` → commit.
   Under `repeatable read` both commit and the event is **overbooked**. Under `serializable` one of them gets `40001`. Explain why RR can't catch this but SSI can. (DONE)
7. **Retry loop:** in C#, write a `BookSeats(eventId, userId, seats)` that runs at `Serializable`. It catches `PostgresException` with `SqlState == "40001"` and retries up to 5 times with jitter. Fire 50 parallel bookings at a capacity-10 event. Prove that `sum(seats) <= capacity` every time. (DONE: 10/10 runs booked exactly 10/10 seats, 0 gave up, up to 4 attempts)
8. **(beyond the book)** do step 6 again with `select … for update` (or `for no key update`) on the **`event`** row at `read committed`, which gives the same safety with a different cost. Why lock `event` rather than `venue`? (Locking `venue` would serialize bookings across *different* events sharing that venue.) Also check the difference between `for update` and `for no key update` when child tables hold `for key share` locks via foreign keys. Which approach (SSI vs row lock) would you pick for a ticketing app? (DONE)

## M7: Model for concurrency and benchmark it (36.4–36.5)

1. Create `stagepass.reaction_t as enum ('interested','going','un-interested','un-going')` and
   `stagepass.reaction(id bigserial pk, eventid → event, userid → users, at timestamptz default now(), action reaction_t, unique(eventid, at, action))`.
   Yes, that `unique` is wrong on purpose.
2. Write the read query that turns reactions back into counters with `count(*) filter (where …) - count(*) filter (where …)`.
3. **`StagePass.Bench`** (C#): `bench <workers> <clicksPerWorker> <eventId>`. Each worker opens its own connection, sets `application_name = 'worker N'`, and loops. It runs two phases:
   - **update:** `update event set interested = interested + 1 where eventid = $1`
   - **insert:** `insert into reaction(eventid, userid, action) values ($1, $2, 'interested')`

   Print the elapsed seconds and the number of successful clicks per phase, and count errors by SQLSTATE.
4. Run `100 10`, `100 50`, `100 100` on **one** event. Then run the insert phase first and watch for `23505 duplicate key … reaction_eventid_at_action_key`. Explain it (timestamp precision is microseconds), then drop the constraint and run again.
5. While the update phase is running, query `pg_stat_activity` for `wait_event_type = 'Lock'` and screenshot it. This is the "waiting in line" the book talks about.
6. Put the numbers in a table in `learning.md`. Then spread the clicks over 1 000 different events and run both phases again. Does the gap close? Why?

## M8: Computing and caching in SQL (37)

1. `create table … as select …`: a snapshot cache. Ask yourself: how do you update it?
2. View `stagepass.event_with_counters`: always correct, computed on every read. Show `explain analyze` on it after M7 has created around a million reactions.
3. Schema `spcache`. Create the materialized view `spcache.event` from that view, plus a **unique index** on `eventid`.
4. Run the bench again, then query the matview. It is stale. Then `refresh materialized view concurrently spcache.event;`.
5. **Break it:** drop the unique index and try `refresh … concurrently`. Read the error. Then, during a long plain `refresh` (no `concurrently`), try to read the matview from session B. What blocks, and what doesn't?
6. Write the cache-invalidation **policy** for StagePass as one sentence (for example, "trending page ≤ 60 s stale") and schedule it. A C# `PeriodicTimer` or `pg_cron` is fine.

## M9: Triggers (38)

All of these are `begin; … rollback;` scripts, the way the book develops triggers.

1. `spcache.daily_counters(day date pk, interested, un_interested, going, un_going)` with the book's **naive** PL/pgSQL trigger: `update … where day = current_date; if not found then insert …`. `AFTER INSERT ON reaction FOR EACH ROW`.
2. **Reproduce the race** deterministically with two sessions on an empty `daily_counters`:
   A: `begin; insert into reaction …;` (the trigger found no row and inserted one, so A now holds the new key)
   B: `begin; insert into reaction …;` (the trigger finds no row, its insert **blocks** on A's uncommitted key)
   A: `commit;` → B gets `duplicate key value violates unique constraint "daily_counters_pkey"`.
   Write the timeline and explain each line.
3. Fix it with `insert … on conflict (…) do update set … = counters.x + 1` (the book's per-event `spcache.counters` version, with `de-` actions decrementing). Run the same two-session test again: no error.
4. Now run `StagePass.Bench` (insert phase) **with** the fixed trigger installed. Compare against M7: you turned every insert back into an update on one hot row. That's the anti-pattern, in numbers.
5. **Extra:** read "A Table Rewrite Event Trigger Example" in the docs, then write an event trigger that logs every `ALTER TABLE` in schema `stagepass` to a table.

## M10: Listen / notify cache daemon (39)

1. Two psql sessions: `listen interested;` / `notify interested, 'hi';`. Try a JSON payload. **Break it:** send a payload over 8 000 bytes.
2. Trigger `spcache.tg_notify_counters()` that reads the channel name from `TG_ARGV[0]` and sends `pg_notify(channel, row_to_json(payload)::text)` with `{eventid, interested, going}` deltas of +1/-1/0.
3. Reproduce the book's **folding** surprise: 7 inserts in one statement give fewer notifications. Then send separate statements. Read the `NOTIFY` docs paragraph and explain it.
4. Also test: notify inside a transaction that **rolls back**. What does the listener get?
5. **`StagePass.CacheDaemon`** (C#, Npgsql). It must do these steps **in this order**:
   1. connect and `LISTEN "stagepass.reaction"`;
   2. reset the in-memory cache from `stagepass.event_with_counters` (the single source of truth);
   3. handle `conn.Notification` events as they arrive (`await conn.WaitAsync(ct)` in a loop) and update a `Dictionary<long, Counter>` of current totals (or a separate pending-deltas map);
   4. every 5 s, materialize the dirty entries into `spcache.counters` with **one** query: `json_each($1)` + `json_populate_record(null::spcache.counters, value)` + `insert … on conflict (eventid) do update`. **Watch the math:** if you flush *totals* from the dictionary, overwrite (`set interested = excluded.interested`); if you flush *deltas* (clearing the delta map on flush), add (`set interested = counters.interested + excluded.interested`). Mixing totals with `+ excluded` will double-count on every flush.

   Log lines like the book's Go daemon (`Cache initialized with N entries`, `Received event …`, `Materializing N events`).
6. **Break it:** stop the daemon, run the bench, then start the daemon again. Prove that the counters are still correct, and explain why steps (1) before (2) matter: what is lost if you reset first and listen second?
7. In `learning.md`, say why `listen`/`notify` is fine for a cache and **not** fine for a job queue. **(beyond the book)** build a small job-queue experiment using `select … for update skip locked` (two concurrent workers claiming jobs from a `stagepass.job` table without double-processing or blocking each other).

## M11: Batch update from partner CSVs (40)

The venue partner sends a **full snapshot** every month, not a diff: `data/venues.2026-08-01.csv`, `…-09-01.csv`, `…-10-01.csv`. Columns: `venueid,name,city,capacity,phone,website,opened`. An empty field means NULL.

1. Load August into `stagepass.venue` with `\copy … with csv header`.
2. `sql/m11-venue-sync.sql`: in one transaction,
   - `create temp table batch (like stagepass.venue including all) on commit drop;`
   - `\copy batch from …`
   - CTE `upd`: `update venue set (…) = (batch.…) from batch where … and (venue.…) <> (batch.…) returning venueid`
   - CTE `ins`: `insert into venue select … from batch where not exists (…) returning venueid`
   - final `select (select count(*) from upd) as updates, (select count(*) from ins) as inserts;`
3. Apply September. Ground truth: September has **58 changed** venues and **40 new** ones. Your script reports fewer updates. Find the bug: look at what `<>` does when one side is NULL. Fix it **(beyond the book)** with `is distinct from`, roll back, apply again, and get `58 | 40`.
4. Run the script a second time with the same file. It should report `0 | 0`. That is the point of the row comparison.
5. **Break it:** two sessions apply October at the same time (put `select pg_sleep(10);` between the CTE query and `commit`). One gets `duplicate key value violates unique constraint "venue_pkey"`. Explain it in terms of snapshots.
6. Fix A: `lock table stagepass.venue in share row exclusive mode;` at the start. Re-run the race and write down what the second session does now.
7. Fix B: remove the lock and add `on conflict (venueid) do nothing` to `ins`. Re-run the race. What do the two sessions' counts add up to? Also verify three common `on conflict` gotchas in `psql`: (a) `do nothing` returns *no row* in `returning` for skipped rows, (b) `do nothing` still burns `identity`/`serial` sequence values on tables with generated keys, and (c) partial unique indexes work as conflict targets (`on conflict (col) where ...`).
8. **(beyond the book)** venues missing from the new snapshot: add a third CTE that soft-deletes them (`closed_at`). Is that safe if the partner sends a truncated file? Add a guard.
9. **(beyond the book — Postgres 17/18)** rewrite the entire venue sync (update, insert, and soft-delete) as a single `merge into stagepass.venue using batch ... when matched and (...) is distinct from (...) then update ... when not matched then insert ... when not matched by source then update set closed_at = now() returning merge_action(), venueid`. Compare its concurrency behavior under the two-session race against `on conflict`.

## M12: Production failure modes (beyond the book)

The book teaches what Postgres guarantees. This milestone covers what goes wrong when real application code meets those guarantees. The code is C# unless the step says otherwise.

1. **Timeouts.** Hold a row lock in session A (`begin; update event … where eventid = 1;`), then call `POST /events/1/bookings` (or your `BookSeats`).
   - Without timeouts, the request hangs **forever**. Show that.
   - Set `lock_timeout = '2s'` and `statement_timeout = '5s'` (per connection string, per role with `alter role … set`, or per transaction with `set local`). Show the SQLSTATE you now get (`55P03` / `57014`) and map it to an HTTP status.
   - Leave session A `idle in transaction` and find it in `pg_stat_activity`. Then set `idle_in_transaction_session_timeout` and watch Postgres kill it. Why is a forgotten open transaction worse than a slow query? (Think back to M4: vacuum.)
2. **Deadlocks.** Two sessions transfer seats between two bookings in opposite order (A: lock booking 1 then 2; B: lock 2 then 1). Get `ERROR: deadlock detected` (`40P01`) and read the `DETAIL` lines. Fix it by **always locking in a fixed order** (`order by bookingid … for update`). Then prove the fix with 50 parallel transfers in C#. Should your M6.7 retry loop also retry on `40P01`?
3. **Optimistic concurrency in EF Core.** Map `event` to an EF Core entity and use Postgres's `xmin` system column as the concurrency token (`.IsRowVersion()` with Npgsql's EF provider). Two `DbContext`s load the same event, both change `title`, both `SaveChanges()`. Catch `DbUpdateConcurrencyException`. Look at the SQL that EF generates (`where eventid = @p and xmin = @p`). This is M2's "double check" key, done automatically. When is optimistic (this) better than pessimistic (`for update`, M6.8)?
4. **Migrations on a busy table.** *(Note: `../lock-lab` already covers `ALTER TABLE` lock queues and `lock_timeout` — reuse those notes if done.)* While `StagePass.Bench` is inserting into `reaction`:
   - `create index on reaction (userid)` blocks the writers. Show the lock in `pg_locks`. Then use `create index concurrently` and show that the writers keep going. Why can't `concurrently` run inside `begin … commit`?
   - Add a `not null` column with a default (fast since PG 11, so check why). Then add a `check` constraint the safe way: `add constraint … not valid`, then `validate constraint` in a separate step. Compare the locks each step takes.
5. **Connection pooling.** Add PgBouncer (in `transaction` pool mode) to `compose.yaml` and point the bench at it.
   - Run the bench with more workers than `max_connections` with and without PgBouncer.
   - Then try `StagePass.CacheDaemon` through PgBouncer. `listen` breaks: explain why in transaction mode. Also explain what happens to a session-level `set lock_timeout` or a `set application_name`. Which connections must bypass the pooler?
   - Compare with Npgsql's own client-side pool (`Max Pool Size`). Why do you often need both?
6. **Find the slow query.** Enable `pg_stat_statements` (`shared_preload_libraries` in compose, then `create extension`). Run the capstone load test, then list the top 5 queries by `total_exec_time`. Is the M8 view or the M7 counter read near the top? Fix the worst one and show the before and after.
7. **Integration test.** Write one xUnit test with Testcontainers (`Testcontainers.PostgreSql`) that starts a fresh Postgres, runs `m00-schema.sql`, fires 50 parallel `BookSeats` at a capacity-10 event, and asserts `sum(seats) <= capacity`. Your M6 proof becomes a regression test that runs in CI.

---

## Capstone: wire it into the web app

Add these endpoints to `Experiment.Postgres` (`Program.cs`):

- `POST /events/{id}/interest`: one `insert` into `reaction`, no counter update.
- `GET /events/{id}`: reads counters from `spcache.counters`, which `StagePass.CacheDaemon` maintains.
- `POST /events/{id}/bookings`: the serializable retry loop from M6.7. It returns `409` when the event is full.

Then load-test `POST /interest` and `POST /bookings` at the same time (with `bombardier`, `k6` or your bench). Check that nobody gets overbooked and that the counters converge within your M8 policy.

## Learning artifact

_"Why my 'interested' counter doesn't fall over"_: one page. It follows a single click through: HTTP → `insert into reaction` → trigger → `pg_notify` → daemon → `spcache.counters` → `GET`. It shows your M7 and M9 numbers next to each other, and the M6 overbooking timeline. You write it; Claude reviews it and helps publish it.
