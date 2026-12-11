--liquibase formatted sql
--changeset begunok:20261211_2230_add_delivery_addresses dbms:postgresql
CREATE TABLE public.delivery_addresses (
    user_id uuid NOT NULL REFERENCES public.users(id) ON DELETE CASCADE,
    address varchar(240) NOT NULL,
    PRIMARY KEY (user_id, address)
);
--rollback DROP TABLE public.delivery_addresses;
