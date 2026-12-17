begin;
\copy stagepass.venue from '/dml-lab/data/venues.2026-08-01.csv' with csv header
INSERT INTO stagepass.users(userid,handle,display_name,bio,city)
VALUES(default,'kiran_pratyush','Pratyush Kiran Rout',
'organizer','Bengaluru'
) ON CONFLICT DO NOTHING RETURNING userid;

INSERT INTO stagepass.users (handle, display_name, bio, city)
VALUES
  -- artists
  ('arijit_singh',    'Arijit Singh',    'artist',                     'Kolkata'),
  ('prateek_kuhad',   'Prateek Kuhad',   'artist',                     'Delhi'),
  ('anuv_jain',       NULL,              'artist',                     'Mumbai'),
  ('ritviz',          NULL,              'artist',                     'Pune'),
  ('divine',          'DIVINE',          'artist',                     'Mumbai'),
  -- organizers
  ('bluefrog_events', 'BlueFrog Events', 'organizer',                  'Mumbai'),
  ('echoes_live',     NULL,              'organizer',                  'Bengaluru'),
  ('capital_gigs',    'Capital Gigs',    'organizer',                  'Delhi'),
  ('deccan_nights',   NULL,              'organizer',                  'Pune'),
  -- crew
  ('lights_ravi',     NULL,              'stage #crew, lights',        'Bengaluru'),
  ('sound_meera',     'Meera',           'stage #crew, sound',         'Bengaluru'),
  ('rigger_sam',      NULL,              '#crew, rigging',             'Mumbai'),
  ('stage_anita',     'Anita',           '#crew, stage manager',       'Mumbai'),
  ('backline_kabir',  NULL,              '#crew, backline',            'Delhi'),
  ('visuals_nisha',   NULL,              '#crew, visuals',             'Pune'),
  ('roadie_arjun',    'Arjun',           '#crew, roadie',              'Goa'),
  -- fans
  ('neha_k',          NULL,              'fan of #arijit_singh',       'Kolkata'),
  ('rahul_m',         'Rahul M',         'fan of #arijit_singh',       'Bengaluru'),
  ('sneha_p',         NULL,              'fan of #prateek_kuhad',      'Delhi'),
  ('vikram_s',        'Vikram S',        'fan of #prateek_kuhad',      'Pune'),
  ('ananya_r',        NULL,              'fan of #anuv_jain',          'Mumbai'),
  ('rohan_d',         'Rohan D',         'fan of #anuv_jain',          'Hyderabad'),
  ('isha_t',          NULL,              'fan of #ritviz',             'Pune'),
  ('karan_v',         'Karan V',         'fan of #divine',             'Mumbai'),
  ('pooja_n',         NULL,              'fan of #divine and #ritviz', 'Chennai'),
  ('aditya_b',        'Aditya B',        'fan of #arijit_singh',       'Bhubaneswar'),
  ('meghna_j',        NULL,              'fan of #prateek_kuhad',      'Jaipur'),
  ('siddharth_g',     NULL,              'big fan of #taylor_swift',   'Goa'),
  ('tanvi_k',         'Tanvi K',         'just here for the music',    'Hyderabad')
RETURNING userid, handle;

-- SELECT f2.handle,f1.handle from 
-- stagepass.users f1
-- inner join stagepass.users f2
-- on f1.handle = substring(f2.bio from '(?:(?:very big )?fan of )?#([a-zA-Z0-9_]+)')
-- where f2.bio like '%fan of%' or f2.bio like 'fan of %';

-- Inserting into follower both fan and crew
INSERT INTO stagepass.follower(follower,following)
SELECT 
    fan.userid,
    artist.userid
FROM stagepass.users fan
CROSS JOIN lateral regexp_matches(fan.bio, '#(\w+)', 'g') as m(captures)
JOIN stagepass.users artist on artist.handle = m.captures[1]
WHERE fan.bio ILIKE '%fan of%';

WITH crew as (
    SELECT city,userid from stagepass.users WHERE bio ILIKE '%#crew%'
)
INSERT INTO stagepass.follower(follower,following)
SELECT c.userid,organizer.userid FROM crew c
JOIN stagepass.users organizer 
on c.city = organizer.city and organizer.bio = 'organizer';

-- Inserting events
WITH organizer_venue AS (
    SELECT 
        organizer.userid,
        venue.venueid,
        venue.name AS venuename
    FROM stagepass.users organizer
    CROSS JOIN LATERAL (
        SELECT venue.venueid, venue.name 
        FROM stagepass.venue venue
        WHERE venue.city = organizer.city
        ORDER BY random()
        LIMIT 8
    ) venue
    WHERE organizer.bio = 'organizer'
),
artist AS (
    SELECT coalesce(array_agg(coalesce(display_name, handle)), ARRAY['TBD']) AS names
    FROM stagepass.users
    WHERE bio = 'artist'
)
INSERT INTO stagepass.event (venueid, organizer, title, starts_at)
SELECT 
    ov.venueid,
    ov.userid,
    format('%s live at %s', artist.names[1 + floor(random() * cardinality(artist.names))::INT], ov.venuename),
    date_trunc('hour', now() + random() * INTERVAL '90 days')
FROM organizer_venue ov
CROSS JOIN artist;


COMMIT;
