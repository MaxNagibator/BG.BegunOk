CREATE TABLE public.warehouse (
    id integer PRIMARY KEY CHECK (id = 1),
    name varchar(120) NOT NULL,
    latitude double precision NOT NULL CHECK (latitude BETWEEN -90 AND 90),
    longitude double precision NOT NULL CHECK (longitude BETWEEN -180 AND 180)
);
