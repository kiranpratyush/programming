begin;
DROP SCHEMA IF EXISTS stagepass cascade;

CREATE SCHEMA stagepass;

CREATE TABLE stagepass.users(
    userid bigint PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    handle text NOT NULL UNIQUE,
    display_name text,
    bio text,
    city text
);
CREATE TABLE stagepass.follower(
    follower bigint references stagepass.users(userid),
    following bigint references stagepass.users(userid),
    PRIMARY KEY(follower,following),
    CHECK (follower <> following)
);
CREATE TABLE stagepass.venue(
    venueid bigint PRIMARY KEY,
    name text NOT NULL,
    city text NOT NULL,
    capacity integer NOT NULL,
    phone text,
    website text,
    opened integer NOT NULL,
    CHECK (opened > 1799 and opened < 2101 ),
    CHECK (capacity >0)
);
CREATE TABLE stagepass.event (
    eventid bigint PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    venueid bigint NOT NULL references stagepass.venue(venueid),
    organizer bigint NOT NULL references stagepass.users(userid),
    title text NOT NULL ,
    starts_at  timestamptz NOT NULL,
    interested bigint NOT NULL default 0,
    going bigint NOT NULL default 0
);
-- User can book multiple bookings on the same event
CREATE TABLE stagepass.booking(
    bookingid bigint PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    eventid bigint NOT NULL references stagepass.event(eventid),
    userid bigint NOT NULL references stagepass.users(userid),
    seats int NOT NULL CHECK (seats > 0),
    booked_at timestamptz NOT NULL default now()
);

CREATE INDEX booking_eventid on stagepass.booking(eventid);
CREATE INDEX booking_userid on stagepass.booking(userid);
CREATE INDEX event_venueid on stagepass.event(venueid);
CREATE INDEX event_organizer on stagepass.event(organizer);
CREATE INDEX following_follower on stagepass.follower(following,follower);

commit;
