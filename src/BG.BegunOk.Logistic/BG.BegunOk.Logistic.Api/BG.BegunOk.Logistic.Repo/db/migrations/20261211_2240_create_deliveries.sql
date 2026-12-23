--liquibase formatted sql
--changeset begunok:20261211_2240_create_deliveries
create schema logistic;

create table logistic.deliveries (
    customer_id uuid not null,
    order_id uuid not null,
    payload jsonb not null,
    received_at timestamptz not null default now(),
    primary key (customer_id, order_id)
);
