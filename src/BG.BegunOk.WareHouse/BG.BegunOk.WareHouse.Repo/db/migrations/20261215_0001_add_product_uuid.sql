-- liquibase formatted sql
-- changeset begunok:20261215_0001_add_product_uuid
ALTER TABLE public.products RENAME COLUMN id TO article;
ALTER TABLE public.products ADD COLUMN id uuid NOT NULL DEFAULT gen_random_uuid();
ALTER TABLE public.products ADD CONSTRAINT products_article_key UNIQUE (article);

ALTER TABLE public.allocation_items ADD COLUMN product_uuid uuid;
UPDATE public.allocation_items i SET product_uuid = p.id FROM public.products p WHERE i.product_id = p.article;
ALTER TABLE public.allocation_items ALTER COLUMN product_uuid SET NOT NULL;
ALTER TABLE public.allocation_items DROP COLUMN product_id;
ALTER TABLE public.allocation_items RENAME COLUMN product_uuid TO product_id;

ALTER TABLE public.supplier_movements ADD COLUMN product_uuid uuid;
UPDATE public.supplier_movements m SET product_uuid = p.id FROM public.products p WHERE m.product_id = p.article;
ALTER TABLE public.supplier_movements ALTER COLUMN product_uuid SET NOT NULL;
ALTER TABLE public.supplier_movements DROP COLUMN product_id;
ALTER TABLE public.supplier_movements RENAME COLUMN product_uuid TO product_id;

ALTER TABLE public.products DROP CONSTRAINT products_pkey;
ALTER TABLE public.products ADD CONSTRAINT products_pkey PRIMARY KEY (id);
ALTER TABLE public.allocation_items ADD PRIMARY KEY (customer_id, request_id, product_id);
ALTER TABLE public.allocation_items ADD FOREIGN KEY (product_id) REFERENCES public.products (id);
ALTER TABLE public.supplier_movements ADD FOREIGN KEY (product_id) REFERENCES public.products (id);
