--liquibase formatted sql
--changeset begunok:20261214_1200_add_employee_login dbms:postgresql
ALTER TABLE public.users ADD COLUMN login text, ADD COLUMN normalized_login text;
CREATE UNIQUE INDEX users_normalized_login_idx ON public.users
    ((COALESCE(normalized_login, CASE WHEN position('@' in normalized_email) = 0 THEN normalized_email END)));

--rollback DROP INDEX public.users_normalized_login_idx;
--rollback ALTER TABLE public.users DROP COLUMN normalized_login, DROP COLUMN login;
