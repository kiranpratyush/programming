# Backend track RESET (start here)

Reset date: 2026-11-21. Plan window: 2026-11-23 → 2027-01-03.
Lens: senior backend role. Answer everything as **what happened → why → fix → prevention / trade-off**.

## Current status

| Week | Focus | State |
|---|---|---|
| 0 | Re-entry warm-up quiz (below) | ▶️ **next** |
| 1 (Nov 23) | lock-lab E1–E4 | |
| 2 (Nov 30) | Redo 5 mock-interview Qs · dml-lab M1 + M2–M5 (one session) · EXPLAIN ANALYZE drills | |
| 3 (Dec 7) | dml-lab M6 (isolation + retry) · M7 (hot row + `StagePass.Bench`) | |
| 4 (Dec 14) | Network N6 DNAT + real Docker (close Phase B) · dml-lab M11 (CSV import) | |
| 5 (Dec 21) | Phase C part 1: nginx proxy/LB in compose, timeouts, retries, `tc netem` | |
| 6 (Dec 28) | Phase C part 2: connection pooling (app → PgBouncer → Postgres) · dml-lab M12 | |
| Jan | Capstone: "Why my 'interested' counter doesn't fall over" | |

Update the State column at the end of every session.

## Why a reset

Jul–Nov: about 2–3 weeks per topic, then a switch (ASP.NET auth → SQL → indexing → Kafka → isolation/locks → networking → dml-lab → lock-lab → Go side projects). The gap isn't forgetting. It's ~6 open loops plus 4 weeks away from Postgres and networking.
Mock interview (2026-10-25) pattern: **concepts right, answers incomplete.**

## Solid: refresh only, don't redo

- SQL semantics: clause order, NULL / three-valued logic, DISTINCT ON, NOT EXISTS (done)
- Indexing: B-tree, composite order, partial, covering, CONCURRENTLY / INVALID index
- Isolation: RC / RR / SSI, write skew, 40001 retries, FOR UPDATE vs Serializable, phantoms
- Lock theory: ACCESS EXCLUSIVE queueing, SKIP LOCKED queues, deadlock ordering
- L2/L3: subnetting, routing, ARP, netns/veth/bridge, netfilter hooks, conntrack, SNAT/MASQUERADE
- Go TCP plumbing (porthole Phase 1–3)

## Open loops, by priority

| # | Loop | Resume file | Effort |
|---|---|---|---|
| 1 | lock-lab E1–E4 | `experiments/Experiment.Postgres/lock-lab/notes.md` | 2 sessions |
| 2 | dml-lab Core: M6, M7, M11, M12 | `experiments/Experiment.Postgres/dml-lab/NEXT.md` | 5–6 sessions |
| 3 | Network Phase B close: N6 DNAT + Docker | `NetworkLab/02-virtual-network/NEXT.md` | 2 sessions |
| 4 | Network Phase C (stages 7, 8, 15–20) | `network.md` | 6–8 sessions |
| 5 | Redo 5 interview Qs in the 4-part format | `postgres.md` → "My mock-interview results" | 1 session |
| 6 | DNS D4/D6, porthole Phase 4, Snowflake LEARNING.md | various | parked |

## Gaps to work into the plan

- `EXPLAIN (ANALYZE, BUFFERS)` fluency (TODO since August)
- Connection pooling: PgBouncer, pool sizing, `idle in transaction`
- VACUUM, bloat, HOT updates
- Outbox pattern + idempotency keys (stage 21): ties Postgres to Kafka
- Observability: metrics, traces, p99 thinking
- Replication, read replicas, partitioning (concepts)

## Parked on purpose

- dml-lab M2–M5: one quick session. M8–M10: one session each, no polish. M5.2b–5.3, M9.5: skip.
- Network stages 9, 10, 11, 26 (HTTP/2, WebSocket, gRPC, QUIC): when a project needs them.
- Kafka deep dive: wait for the outbox lesson.
- B-tree/AVL animation in C#.
- **No new side projects until loops 1–3 are closed.**

## Session rules (unchanged)

1. Start from memory (10 min, notes closed).
2. Predict before every run. Don't edit the prediction; add a "what actually happened" line under it.
3. Break something and diagnose it.
4. Write the log in your own words. Claude reviews it and gives hints; Claude doesn't write your labs.

## Week 0: re-entry warm-up (30 min, notes closed)

Write your answers below, then mark each one ✅ / ❌ against your notes. The ❌ answers are the week-1 review list.

**Postgres**
1. `ALTER TABLE ... ADD COLUMN` is waiting on a lock. Why do plain SELECTs behind it also block?
2. `CREATE INDEX CONCURRENTLY` fails halfway. What's left behind, and how do you clean it up?
3. Two transfers deadlock. What's the real fix, and what's only the handling?
4. Why can't `SELECT ... FOR UPDATE` prevent double-booking a room slot? Give three fixes.
5. Under RR, when is the snapshot taken: at BEGIN or later?
6. Job-queue workers hang. Explain `SKIP LOCKED`, a worker crashing mid-job, and idempotency.

**Networking**
7. Draw the 5 netfilter hooks. Why is DNAT in PREROUTING and SNAT in POSTROUTING?
8. With NAT in place, why does the reply packet need no rule of its own?
9. Timeout vs refused vs "Network is unreachable": which packets do you see in each case?
10. Why does ARP never ask for a remote IP?

### My answers

1.
2.
3.
4.
5.
6.
7.
8.
9.
10.
