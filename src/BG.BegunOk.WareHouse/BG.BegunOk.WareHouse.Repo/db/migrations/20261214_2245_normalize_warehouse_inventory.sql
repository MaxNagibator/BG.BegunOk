-- liquibase formatted sql
-- changeset begunok:20261214_2245_normalize_warehouse_inventory
LOCK TABLE public.inventory IN ACCESS EXCLUSIVE MODE;

CREATE TABLE public.products (
    id text PRIMARY KEY,
    name text,
    available integer NOT NULL CHECK (available >= 0)
);

CREATE TABLE public.suppliers (
    id uuid PRIMARY KEY,
    name text NOT NULL,
    contact text
);

CREATE TABLE public.allocations (
    customer_id uuid NOT NULL,
    request_id uuid NOT NULL,
    expires_at timestamptz,
    PRIMARY KEY (customer_id, request_id)
);

CREATE TABLE public.allocation_items (
    customer_id uuid NOT NULL,
    request_id uuid NOT NULL,
    product_id text NOT NULL REFERENCES public.products (id),
    quantity integer NOT NULL CHECK (quantity > 0),
    PRIMARY KEY (customer_id, request_id, product_id),
    FOREIGN KEY (customer_id, request_id) REFERENCES public.allocations (customer_id, request_id)
);

CREATE TABLE public.supplier_movements (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    supplier_id uuid NOT NULL REFERENCES public.suppliers (id),
    product_id text NOT NULL REFERENCES public.products (id),
    quantity integer NOT NULL CHECK (quantity > 0),
    inbound boolean NOT NULL,
    occurred_at timestamptz NOT NULL
);

INSERT INTO public.products (id, name, available)
SELECT stock.key, inventory.state->'Records'->'Products'->>stock.key, stock.value::integer
FROM public.inventory
CROSS JOIN LATERAL jsonb_each_text(NULLIF(state->'Available', 'null'::jsonb)) AS stock;

INSERT INTO public.suppliers (id, name, contact)
SELECT supplier.key::uuid, supplier.value->>'Name', supplier.value->>'Contact'
FROM public.inventory
CROSS JOIN LATERAL jsonb_each(state->'Records'->'Suppliers') AS supplier;

INSERT INTO public.allocations (customer_id, request_id, expires_at)
SELECT (entry->>'Customer')::uuid, (entry->>'Request')::uuid, (entry->'Value'->>'ExpiresAt')::timestamptz
FROM public.inventory
CROSS JOIN LATERAL jsonb_array_elements(state->'Allocations') AS allocation(entry);

INSERT INTO public.allocation_items (customer_id, request_id, product_id, quantity)
SELECT (entry->>'Customer')::uuid, (entry->>'Request')::uuid, item.key, item.value::integer
FROM public.inventory
CROSS JOIN LATERAL jsonb_array_elements(state->'Allocations') AS allocation(entry)
CROSS JOIN LATERAL jsonb_each_text(entry->'Value'->'Items') AS item;

INSERT INTO public.supplier_movements (supplier_id, product_id, quantity, inbound, occurred_at)
SELECT (entry->>'SupplierId')::uuid, entry->>'ProductId', (entry->>'Quantity')::integer,
       (entry->>'Inbound')::boolean, (entry->>'At')::timestamptz
FROM public.inventory
CROSS JOIN LATERAL jsonb_array_elements(state->'Records'->'SupplierMovements')
    WITH ORDINALITY AS movement(entry, position)
ORDER BY position;

ALTER TABLE public.inventory ADD COLUMN initialized boolean NOT NULL DEFAULT false;
UPDATE public.inventory SET initialized = state->'Available' IS DISTINCT FROM 'null'::jsonb;
ALTER TABLE public.inventory DROP COLUMN state;
