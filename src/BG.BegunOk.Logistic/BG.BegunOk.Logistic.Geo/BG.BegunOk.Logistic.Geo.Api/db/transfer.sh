#!/bin/sh
set -eu
umask 077
source_database=begunok_logistic
target_database=begunok_logistic_geo
psql_source() { psql -X -v ON_ERROR_STOP=1 -d "$source_database" "$@"; }
psql_target() { psql -X -v ON_ERROR_STOP=1 -d "$target_database" "$@"; }

if [ "$(psql_source -Atc "SELECT to_regclass('public.courier_positions') IS NOT NULL")" != t ]; then
    exit 0
fi

work=$(mktemp -d)
trap 'rm -f "$work/positions.csv" "$work/destinations.csv"; rmdir "$work"' EXIT
psql_source -c "COPY (SELECT courier_id, latitude, longitude, updated_at FROM public.courier_positions) TO STDOUT WITH CSV" > "$work/positions.csv"
psql_source -c "COPY (SELECT customer_id, order_id, destination_latitude, destination_longitude FROM public.deliveries WHERE destination_latitude IS NOT NULL) TO STDOUT WITH CSV" > "$work/destinations.csv"

psql_target <<SQL
BEGIN;
CREATE TEMP TABLE copied_positions (LIKE public.courier_positions);
CREATE TEMP TABLE copied_destinations (LIKE public.delivery_destinations);
\copy copied_positions FROM '$work/positions.csv' CSV
\copy copied_destinations FROM '$work/destinations.csv' CSV
INSERT INTO public.courier_positions
SELECT * FROM copied_positions
ON CONFLICT (courier_id) DO UPDATE SET latitude = EXCLUDED.latitude, longitude = EXCLUDED.longitude,
    updated_at = EXCLUDED.updated_at
WHERE EXCLUDED.updated_at > courier_positions.updated_at;
INSERT INTO public.delivery_destinations SELECT * FROM copied_destinations ON CONFLICT DO NOTHING;
COMMIT;
SQL

psql_source <<'SQL'
BEGIN;
ALTER TABLE public.courier_positions RENAME TO courier_positions_before_geo;
ALTER TABLE public.deliveries RENAME COLUMN destination_latitude TO destination_latitude_before_geo;
ALTER TABLE public.deliveries RENAME COLUMN destination_longitude TO destination_longitude_before_geo;
COMMIT;
SQL
