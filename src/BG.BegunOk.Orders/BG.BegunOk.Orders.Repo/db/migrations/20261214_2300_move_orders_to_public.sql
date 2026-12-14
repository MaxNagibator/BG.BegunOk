-- liquibase formatted sql
-- changeset begunok:20261214_2300_move_orders_to_public
ALTER TABLE orders.orders SET SCHEMA public;
ALTER TABLE orders.delivery_outbox SET SCHEMA public;
DROP SCHEMA orders;

--rollback CREATE SCHEMA orders;
--rollback ALTER TABLE public.orders SET SCHEMA orders;
--rollback ALTER TABLE public.delivery_outbox SET SCHEMA orders;
