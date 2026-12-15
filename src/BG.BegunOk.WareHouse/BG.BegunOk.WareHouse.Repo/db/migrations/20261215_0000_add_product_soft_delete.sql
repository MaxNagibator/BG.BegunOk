-- liquibase formatted sql
-- changeset begunok:20261215_0000_add_product_soft_delete
ALTER TABLE public.products ADD COLUMN is_deleted boolean NOT NULL DEFAULT false;
