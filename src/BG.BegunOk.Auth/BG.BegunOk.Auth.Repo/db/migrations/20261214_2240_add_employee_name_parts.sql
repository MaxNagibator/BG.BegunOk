--liquibase formatted sql
--changeset begunok:20261214_2240_add_employee_name_parts dbms:postgresql
ALTER TABLE public.users ADD COLUMN last_name text, ADD COLUMN first_name text, ADD COLUMN middle_name text;

--rollback ALTER TABLE public.users DROP COLUMN middle_name, DROP COLUMN first_name, DROP COLUMN last_name;
