-- liquibase formatted sql
-- changeset begunok:20261214_2300_move_customers_to_public
ALTER TABLE customers.delivery_addresses SET SCHEMA public;
DROP SCHEMA customers;

--rollback CREATE SCHEMA customers;
--rollback ALTER TABLE public.delivery_addresses SET SCHEMA customers;
