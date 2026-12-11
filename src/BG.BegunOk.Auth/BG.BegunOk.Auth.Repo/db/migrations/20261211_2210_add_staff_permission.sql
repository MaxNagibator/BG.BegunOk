--liquibase formatted sql
--changeset begunok:20261211_2210_add_staff_permission dbms:postgresql
INSERT INTO public.permissions (code) VALUES ('staff.manage');
--rollback DELETE FROM public.employee_permissions WHERE permission = 'staff.manage';
--rollback DELETE FROM public.permissions WHERE code = 'staff.manage';
