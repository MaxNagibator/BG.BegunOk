--liquibase formatted sql
--changeset begunok:20261221_2206_add_delivery_history splitStatements:false
ALTER TABLE public.deliveries
    DROP CONSTRAINT deliveries_workflow_check,
    ADD COLUMN last_actor_id uuid,
    ADD CONSTRAINT deliveries_workflow_check CHECK (
        (status = 'new' AND manager_id IS NULL AND courier_id IS NULL AND delivered_at IS NULL) OR
        (status = 'processing' AND manager_id IS NOT NULL AND courier_id IS NULL AND delivered_at IS NULL) OR
        (status = 'ready' AND (manager_id IS NOT NULL OR picker_id IS NOT NULL) AND courier_id IS NULL AND delivered_at IS NULL) OR
        (status = 'assigned' AND courier_id IS NOT NULL AND delivered_at IS NULL) OR
        (status = 'delivered' AND courier_id IS NOT NULL AND delivered_at IS NOT NULL)
    );

CREATE TABLE public.delivery_history (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    customer_id uuid NOT NULL,
    order_id uuid NOT NULL,
    occurred_at timestamptz NOT NULL DEFAULT clock_timestamp(),
    previous_status text,
    status text NOT NULL,
    actor_id uuid,
    manager_id uuid,
    picker_id uuid,
    courier_id uuid,
    is_imported boolean NOT NULL DEFAULT false,
    FOREIGN KEY (customer_id, order_id) REFERENCES public.deliveries (customer_id, order_id)
);
CREATE INDEX delivery_history_by_order ON public.delivery_history (customer_id, order_id, id);

INSERT INTO public.delivery_history (customer_id, order_id, status, manager_id, picker_id, courier_id, is_imported)
SELECT customer_id, order_id, status, manager_id, picker_id, courier_id, true FROM public.deliveries;

CREATE FUNCTION public.record_delivery_history() RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    previous text;
BEGIN
    IF NEW.picker_id IS NULL AND NEW.courier_id IS NULL THEN
        IF TG_OP = 'INSERT' THEN
            RAISE EXCEPTION 'A new delivery requires a picker';
        ELSIF OLD.picker_id IS NOT NULL OR OLD.courier_id IS NOT NULL THEN
            RAISE EXCEPTION 'A delivery cannot lose its responsible employee';
        END IF;
    END IF;
    IF TG_OP = 'UPDATE' THEN
        IF (OLD.status, OLD.manager_id, OLD.picker_id, OLD.courier_id, OLD.delivered_at)
            IS NOT DISTINCT FROM (NEW.status, NEW.manager_id, NEW.picker_id, NEW.courier_id, NEW.delivered_at) THEN
            RETURN NEW;
        END IF;
        previous := OLD.status;
    END IF;
    INSERT INTO public.delivery_history
        (customer_id, order_id, previous_status, status, actor_id, manager_id, picker_id, courier_id)
    VALUES (NEW.customer_id, NEW.order_id, previous, NEW.status, NEW.last_actor_id, NEW.manager_id,
        NEW.picker_id, NEW.courier_id);
    RETURN NEW;
END;
$$;

CREATE TRIGGER record_delivery_history
AFTER INSERT OR UPDATE ON public.deliveries
FOR EACH ROW EXECUTE FUNCTION public.record_delivery_history();
