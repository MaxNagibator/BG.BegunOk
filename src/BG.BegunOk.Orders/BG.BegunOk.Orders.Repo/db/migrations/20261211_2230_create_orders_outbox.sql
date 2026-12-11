--liquibase formatted sql
--changeset begunok:20261211_2230_create_orders_outbox
create schema orders;

create table orders.orders (
    customer_id uuid not null,
    id uuid not null,
    payload jsonb not null,
    created_at timestamptz not null,
    primary key (customer_id, id)
);

create index orders_customer_created_at on orders.orders (customer_id, created_at desc);

create table orders.delivery_outbox (
    customer_id uuid not null,
    order_id uuid not null,
    payload jsonb not null,
    next_attempt_at timestamptz not null default now(),
    primary key (customer_id, order_id),
    foreign key (customer_id, order_id) references orders.orders (customer_id, id)
);

create index delivery_outbox_due on orders.delivery_outbox (next_attempt_at, customer_id, order_id);
