# Lock lab notes

> **2026-11-21 RESET:** the overall plan and priority order live in the backend-track plan in my private notes (`~/brain/projects/backend-track.md`). Check it before resuming here.

Write each prediction **before** the run. Don't edit it afterwards; add a "what actually happened" line under it instead.

## E0: Baseline

Prediction: skipped.

Result (`summary.txt`, `results/baseline-20261024-114234`): 17 997 requests in 60 s (~300/s, the full offered rate), 0 failed.
p50 0.71 ms, p99 3.86 ms, p99.9 5.41 ms, max 6.52 ms. 0 stalled seconds, 0 lock waiters.
By script: reads avg 0.75 ms (sd 0.25), updates avg 2.96 ms (sd 0.69).

Why are updates ~4x slower than reads, and why does that make p99 ≈ update latency?:

## E1: The ALTER on its own

Prediction (add column):

Prediction (alter column type):

Result:

Explanation:

## E2: The freeze

Prediction (shape of the three panels):

Prediction (do the reads block?):

Prediction (worst latency, number of waiters):

`lock-queue.sql` output at ~t = 20 s:

```text
```

Mechanism (≤ 5 sentences):

So what?:

## E3: The fix

Prediction:

Result:

Why the worst latency lands where it does:

`LOCK_TIMEOUT=100ms` vs `5s` (predict, then result):

Migration checklist rule:

## E4: TRUNCATE vs DELETE

Prediction (t5, t6):

Result:

Explanation:

Break it (A reads the table first):

So what?:
