## M0 
### M0.1. Note: If an attribute can exist independently from the assumed keyed attribute, then that attribute does not belong in that same table.

booking_id bigint primary key generated always as identity
booked_on date
booked_hour time
user_handle text
user_bio text
user_city text
event_title text
event_starts_at timestampz
venue_name text
venue_city text
venue_capacity integer
seats integer
interested_count integer

1NF: Table should not contain any duplicates. All the attributes should be atomic (i.e no compound data types like Array and `JSON`) 
I don't see any data types like JSON or Array is used here
booked_on+booked_hour is split, I think it should be booked_at of data type `timestampz`  should be used.

2NF : Here I don't see any partial dependencies.If there were a composite key (user_handle,event_title,booked_on,booked_hour):
- user_bio,user_city : depends on user_handle only
- event_starts_at,interested_count,seats : depends on the event_title
- venue_name,venue_city,venue_capacity does not depend on anything on the previous composite key.

3NF : Transitive dependency is present.
(user_bio,user_city)<-user_handle<-booking_id.
(event_starts_at,seats,interested_count) <- event_title <- booking_id
(venue_city,venue_capacity) <- venue_name <- booking_id

- Not only concurrency reason. In this design venue can not exist without booking, user can not exist without booking,event can not exist without booking.
- If the interested count is increased, the count needs to be reflected in all the bookings of that event. In case of Update all the booking rows of that particular event needs to be locked.
-With MVCC a new version of all those rows will be created.
- If a venue_name is changed all the bookings venue name should be changed.
- If a user_bio is changed, It needs to be reflected in all the bookings that user has done.
- Deletion anamoly: If all the bookings for a particular user is deleted,then the user cease to exist.

### M0.2.
How to copy the CSV to the table
\copy stagepass.venue from '/lab/data/venues.2026-08-01.csv' with csv header;
2. Schema is implemented in `./sql/m00-schema.sql`
3. Every member of a crew (bio contains #crew)
follows every organizer in their own city
4.

with organizer_venue as (
    select 
        organizer.userid,
        venue.venueid,
        venue.name as venuename
    from stagepass.users organizer
    cross join lateral (
        select venue.venueid, venue.name 
        from stagepass.venue venue
        where venue.city = organizer.city
        order by random()
        limit 8
    ) venue
    where organizer.bio = 'organizer'
),
artist as (
    select coalesce(array_agg(coalesce(display_name, handle)), array['TBD']) as names
    from stagepass.users
    where bio = 'artist'
)
insert into stagepass.event (venueid, organizer, title, starts_at)
select 
    ov.venueid,
    ov.userid,
    format('%s live at %s', artist.names[1 + floor(random() * cardinality(artist.names))::int], ov.venuename),
    date_trunc('hour', now() + random() * interval '90 days')
from organizer_venue ov
cross join artist;

5. I am ignoring the M1.5 will comeback after the completeion of other stages.

## M2: Update
1. Done, known as double check\
2. 
    a. Give the bug its name. Without the check, A’s update is a lost update, or stale write. A decided what to write based on data it read earlier, and that data changed before the write. Notice that user 17 is still the same person; only the handle changed. The danger isn’t hitting the wrong row. It’s writing a value that was derived from a fact that’s no longer true. In M2.3, you’ll derive display_name from handle. Writing that after a rename leaves the row inconsistent: the new handle with a display name built from the old one.

    b. UPDATE 0 is ambiguous, so 409 isn’t always the answer. Zero rows can mean two different things:
    the row changed, so the condition no longer matches → 409 Conflict;
    the row is gone, because someone deleted user 17 → 404 Not Found.

    To tell them apart, check whether the id still exists after you get 0 rows, or use returning and a follow-up select. Also look up HTTP’s built-in version of this pattern: the client sends If-Match: <etag>, and a mismatch returns 412 Precondition Failed. In M12.3, Postgres’s xmin column can serve as that ETag.

    c. The client should re-read, then decide. It should not automatically retry. Compare with M6.7, where you’ll retry 40001 errors automatically. That’s safe because the retried transaction re-reads everything itself. With 409, a person made a decision based on stale data, so the client should show the new data and let them decide again. A blind retry would just be the lost update again.
 

