-- liquibase formatted sql
-- changeset begunok:20261214_2200_create_warehouse_inventory
CREATE SCHEMA warehouse;

CREATE TABLE warehouse.inventory (
    id integer PRIMARY KEY CHECK (id = 1),
    state jsonb NOT NULL
);

INSERT INTO warehouse.inventory (id, state)
VALUES (1, '{"Available":null,"Allocations":[],"Records":{"Products":{},"Suppliers":{},"SupplierMovements":[]}}');
