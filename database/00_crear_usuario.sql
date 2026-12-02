-- =====================================================================
-- SoporteSalud · Usuario de la aplicación
-- Solo hace falta si NO usas docker-compose (que ya crea el usuario).
-- Ejecutar como SYSTEM en la base de datos conectable (PDB):
--   sqlplus system/<contraseña>@//localhost:1521/FREEPDB1 @database/00_crear_usuario.sql
-- Con Oracle XE 21c, la PDB se llama XEPDB1 en lugar de FREEPDB1.
-- =====================================================================
CREATE USER soporte IDENTIFIED BY soporte
    DEFAULT TABLESPACE users
    QUOTA UNLIMITED ON users;

-- Lo justo para crear y usar sus propios objetos
GRANT CREATE SESSION, CREATE TABLE, CREATE VIEW, CREATE PROCEDURE TO soporte;
