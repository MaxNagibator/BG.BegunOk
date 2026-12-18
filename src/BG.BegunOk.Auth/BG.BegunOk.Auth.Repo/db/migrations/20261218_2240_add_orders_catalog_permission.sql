INSERT INTO public.permissions (code) VALUES ('orders.catalog.manage') ON CONFLICT (code) DO NOTHING;
