ALTER TABLE public.delivery_addresses RENAME TO delivery_addresses_before_map;
CREATE TABLE public.delivery_addresses (
    user_id uuid NOT NULL,
    address varchar(240) NOT NULL,
    PRIMARY KEY (user_id, address)
);
