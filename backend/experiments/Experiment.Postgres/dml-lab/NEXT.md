# Next steps (resume file)

> **2026-11-21 RESET:** the overall plan and priority order live in the backend-track plan in my private notes (`~/brain/projects/backend-track.md`). Check it before resuming here.

Started: 2026-10-21

## Status

| Milestone                                                  | Priority | State       |
| ---------------------------------------------------------- | -------- | ----------- |
| M0 model + schema                                          | Fast     | Done        |
| M1 insert (+ bulk load timing)                             | Fast     | 1.1–1.4 done |
| M2 update                                                  | Fast     |             |
| M3 delete                                                  | Fast     |             |
| M4 tuples vs rows                                          | Fast     |             |
| M5 truncate / keep a few                                   | Fast (5.1 only) |      |
| M6 isolation + locking (+ retry loop)                      | **Core** |             |
| M7 model for concurrency + `StagePass.Bench`               | **Core** |             |
| M8 views + materialized views                              | Medium   |             |
| M9 triggers (race + fix)                                   | Medium   |             |
| M10 listen/notify + `StagePass.CacheDaemon`                | Medium   |             |
| M11 batch update from partner CSVs                         | **Core** |             |
| M12 production failure modes                               | **Core** |             |
| Capstone endpoints                                         | **Core** |             |
| Artifact: "Why my 'interested' counter doesn't fall over"  |          |             |

## Next session: finish M1, then M2–M5 in one go

1. Add `select setseed(0.42);` to `m01-seed.sql` (`\copy` of August venues is already in place), reset, and check: 20 followers, 40 events.
2. M1.5: write your predicted seconds for a/b/c/d in `learning.md` (measure round trip with `\timing` and flush rate with `pg_test_fsync` first), then write the C# bulk-load benchmark.
3. M2–M5 (Fast): one script each, short log entries. Skip M5.2b–5.3.
4. Then start M6, the first Core milestone. Take your time there.
