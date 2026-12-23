ALTER TABLE public.deliveries
    ADD COLUMN status text NOT NULL DEFAULT 'new',
    ADD COLUMN manager_id uuid,
    ADD COLUMN courier_id uuid,
    ADD COLUMN delivered_at timestamptz,
    ADD CHECK (
        (status = 'new' AND manager_id IS NULL AND courier_id IS NULL AND delivered_at IS NULL) OR
        (status IN ('processing', 'ready') AND manager_id IS NOT NULL AND courier_id IS NULL AND delivered_at IS NULL) OR
        (status = 'assigned' AND manager_id IS NOT NULL AND courier_id IS NOT NULL AND delivered_at IS NULL) OR
        (status = 'delivered' AND manager_id IS NOT NULL AND courier_id IS NOT NULL AND delivered_at IS NOT NULL)
    );
CREATE INDEX deliveries_dispatch_queue ON public.deliveries (status, received_at);
CREATE INDEX deliveries_by_courier ON public.deliveries (courier_id, received_at);
