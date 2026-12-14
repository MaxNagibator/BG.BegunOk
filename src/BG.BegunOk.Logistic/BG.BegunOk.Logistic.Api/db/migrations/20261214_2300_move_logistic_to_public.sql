-- liquibase formatted sql
-- changeset begunok:20261214_2300_move_logistic_to_public
ALTER TABLE logistic.deliveries SET SCHEMA public;
DROP SCHEMA logistic;

--rollback CREATE SCHEMA logistic;
--rollback ALTER TABLE public.deliveries SET SCHEMA logistic;
