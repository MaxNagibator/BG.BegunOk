--liquibase formatted sql
--changeset begunok:20261211_2200_add_full_name dbms:postgresql
ALTER TABLE public.users ADD COLUMN full_name varchar(160);
--rollback ALTER TABLE public.users DROP COLUMN full_name;
