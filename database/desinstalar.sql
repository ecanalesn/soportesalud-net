-- =====================================================================
-- SoporteSalud · Borra todos los objetos del esquema (¡y sus datos!)
-- Para empezar de cero: @database/desinstalar.sql y luego @database/instalar.sql
-- =====================================================================
DROP VIEW v_tickets_sla;
DROP PACKAGE pkg_tickets;
DROP TABLE tickets PURGE;
DROP TABLE prioridades PURGE;
