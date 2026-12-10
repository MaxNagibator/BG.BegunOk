--liquibase formatted sql
--changeset begunok:20261210_2200_create_auth_users dbms:postgresql
CREATE TABLE public.users (
    id uuid PRIMARY KEY,
    email text NOT NULL,
    normalized_email text NOT NULL UNIQUE,
    password_hash text NOT NULL,
    account_type text NOT NULL CHECK (account_type IN ('customer', 'employee')),
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (id, account_type)
);

CREATE TABLE public.permissions (
    code text PRIMARY KEY
);

INSERT INTO public.permissions (code) VALUES ('orders.manage'), ('warehouse.manage');

CREATE TABLE public.employee_permissions (
    user_id uuid NOT NULL,
    account_type text NOT NULL DEFAULT 'employee' CHECK (account_type = 'employee'),
    permission text NOT NULL REFERENCES public.permissions (code),
    PRIMARY KEY (user_id, permission),
    FOREIGN KEY (user_id, account_type) REFERENCES public.users (id, account_type) ON DELETE CASCADE
);

--rollback DROP TABLE public.employee_permissions;
--rollback DROP TABLE public.permissions;
--rollback DROP TABLE public.users;
