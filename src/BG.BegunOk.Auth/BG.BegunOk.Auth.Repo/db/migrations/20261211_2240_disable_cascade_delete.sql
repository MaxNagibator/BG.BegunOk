--liquibase formatted sql
--changeset begunok:20261211_2240_disable_cascade_delete dbms:postgresql
ALTER TABLE public.employee_permissions
    DROP CONSTRAINT employee_permissions_user_id_account_type_fkey,
    ADD CONSTRAINT employee_permissions_user_id_account_type_fkey
        FOREIGN KEY (user_id, account_type) REFERENCES public.users (id, account_type) ON DELETE NO ACTION;

ALTER TABLE public.delivery_addresses
    DROP CONSTRAINT delivery_addresses_user_id_fkey,
    ADD CONSTRAINT delivery_addresses_user_id_fkey
        FOREIGN KEY (user_id) REFERENCES public.users (id) ON DELETE NO ACTION;

--rollback ALTER TABLE public.delivery_addresses DROP CONSTRAINT delivery_addresses_user_id_fkey, ADD CONSTRAINT delivery_addresses_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users (id) ON DELETE CASCADE;
--rollback ALTER TABLE public.employee_permissions DROP CONSTRAINT employee_permissions_user_id_account_type_fkey, ADD CONSTRAINT employee_permissions_user_id_account_type_fkey FOREIGN KEY (user_id, account_type) REFERENCES public.users (id, account_type) ON DELETE CASCADE;
