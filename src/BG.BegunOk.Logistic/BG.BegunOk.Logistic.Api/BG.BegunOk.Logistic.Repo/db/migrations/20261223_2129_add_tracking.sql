CREATE TABLE public.courier_positions (
    courier_id uuid PRIMARY KEY,
    latitude double precision NOT NULL CHECK (latitude BETWEEN -90 AND 90),
    longitude double precision NOT NULL CHECK (longitude BETWEEN -180 AND 180),
    updated_at timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE public.deliveries
    ADD COLUMN destination_latitude double precision,
    ADD COLUMN destination_longitude double precision,
    ADD COLUMN picked_up_at timestamptz,
    ADD CHECK ((destination_latitude IS NULL AND destination_longitude IS NULL) OR
        (destination_latitude IS NOT NULL AND destination_longitude IS NOT NULL AND
         destination_latitude BETWEEN -90 AND 90 AND destination_longitude BETWEEN -180 AND 180));
