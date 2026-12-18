CREATE TABLE public.catalog_products (
    id text PRIMARY KEY,
    article varchar(80) NOT NULL UNIQUE,
    name varchar(160) NOT NULL,
    category varchar(80) NOT NULL,
    size varchar(80) NOT NULL,
    price integer NOT NULL CHECK (price BETWEEN 1 AND 1000000),
    icon varchar(16) NOT NULL,
    color varchar(16) NOT NULL,
    revision bigint NOT NULL DEFAULT 1 CHECK (revision > 0),
    is_deleted boolean NOT NULL DEFAULT false
);

CREATE TABLE public.catalog_outbox (
    product_id text PRIMARY KEY REFERENCES public.catalog_products(id),
    article varchar(80) NOT NULL,
    name varchar(160) NOT NULL,
    revision bigint NOT NULL,
    next_attempt_at timestamptz NOT NULL DEFAULT now()
);

INSERT INTO public.catalog_products (id, article, name, category, size, price, icon, color) VALUES
    ('milk', 'milk', 'Молоко 3,2%', 'Молочное', '930 мл', 129, '🥛', 'blue'),
    ('croissant', 'croissant', 'Круассан сливочный', 'Выпечка', '75 г', 99, '🥐', 'peach'),
    ('banana', 'banana', 'Бананы', 'Овощи и фрукты', '500 г', 119, '🍌', 'yellow'),
    ('avocado', 'avocado', 'Авокадо Хасс', 'Овощи и фрукты', '1 шт.', 159, '🥑', 'green'),
    ('yogurt', 'yogurt', 'Йогурт с черникой', 'Молочное', '140 г', 79, '🫐', 'lilac'),
    ('bread', 'bread', 'Хлеб на закваске', 'Выпечка', '350 г', 149, '🍞', 'peach'),
    ('tomato', 'tomato', 'Томаты черри', 'Овощи и фрукты', '250 г', 169, '🍅', 'rose'),
    ('juice', 'juice', 'Сок апельсиновый', 'Напитки', '1 л', 189, '🍊', 'yellow');

INSERT INTO public.catalog_outbox (product_id, article, name, revision)
SELECT id, article, name, revision FROM public.catalog_products;
