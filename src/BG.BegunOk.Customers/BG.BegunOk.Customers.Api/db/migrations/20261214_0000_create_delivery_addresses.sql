--liquibase formatted sql
--changeset begunok:20261214_0000_create_delivery_addresses dbms:postgresql
CREATE SCHEMA customers;

CREATE TABLE customers.delivery_addresses (
    user_id uuid NOT NULL,
    address varchar(240) NOT NULL,
    PRIMARY KEY (user_id, address)
);

--rollback DROP TABLE customers.delivery_addresses;
--rollback DROP SCHEMA customers;
