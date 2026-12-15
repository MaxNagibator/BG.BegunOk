--liquibase formatted sql
--changeset begunok:20261214_2225_create_employees dbms:postgresql
CREATE TABLE public.employees (
    id uuid PRIMARY KEY,
    email text NOT NULL,
    disabled boolean NOT NULL DEFAULT false
);

--rollback DROP TABLE public.employees;
