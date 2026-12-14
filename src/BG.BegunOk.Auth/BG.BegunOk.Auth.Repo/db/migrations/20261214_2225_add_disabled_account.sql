--liquibase formatted sql
--changeset begunok:20261214_2225_add_disabled_account dbms:postgresql
ALTER TABLE public.users ADD COLUMN disabled boolean NOT NULL DEFAULT false;
--rollback ALTER TABLE public.users DROP COLUMN disabled;
