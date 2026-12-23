ALTER TABLE public.deliveries
    ADD COLUMN picker_id uuid,
    DROP CONSTRAINT deliveries_check,
    ADD CONSTRAINT deliveries_workflow_check CHECK (
        (status = 'new' AND manager_id IS NULL AND picker_id IS NULL AND courier_id IS NULL AND delivered_at IS NULL) OR
        (status = 'processing' AND manager_id IS NOT NULL AND picker_id IS NULL AND courier_id IS NULL AND delivered_at IS NULL) OR
        (status = 'ready' AND (manager_id IS NOT NULL OR picker_id IS NOT NULL) AND courier_id IS NULL AND delivered_at IS NULL) OR
        (status = 'assigned' AND (manager_id IS NOT NULL OR picker_id IS NOT NULL) AND courier_id IS NOT NULL AND delivered_at IS NULL) OR
        (status = 'delivered' AND (manager_id IS NOT NULL OR picker_id IS NOT NULL) AND courier_id IS NOT NULL AND delivered_at IS NOT NULL)
    );
