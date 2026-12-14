-- liquibase formatted sql
-- changeset begunok:20261214_2300_move_warehouse_to_public
ALTER TABLE warehouse.inventory SET SCHEMA public;
DROP SCHEMA warehouse;

--rollback CREATE SCHEMA warehouse;
--rollback ALTER TABLE public.inventory SET SCHEMA warehouse;
