-- Empties every stagepass table and resets identity counters back to 1.
-- Schema, indexes and constraints stay; re-run m01-seed.sql afterwards.
-- Usage: \i /dml-lab/sql/reset.sql   (database: hello)
begin;

TRUNCATE TABLE
    stagepass.booking,
    stagepass.follower,
    stagepass.event,
    stagepass.venue,
    stagepass.users
RESTART IDENTITY;

commit;
