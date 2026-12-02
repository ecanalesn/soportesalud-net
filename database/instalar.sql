-- =====================================================================
-- SoporteSalud · Instalación completa del esquema
-- Ejecutar conectado como el usuario de la aplicación (soporte):
--   sqlplus soporte/soporte@//localhost:1521/FREEPDB1 @database/instalar.sql
-- En SQL Developer: abrir este fichero y "Ejecutar script" (F5).
-- =====================================================================
SET DEFINE OFF
SET SERVEROUTPUT ON
WHENEVER SQLERROR EXIT SQL.SQLCODE ROLLBACK

PROMPT == Tablas
@@01_tablas.sql

PROMPT == Paquete pkg_tickets
@@02_pkg_tickets.pks
@@03_pkg_tickets.pkb

PROMPT == Vistas
@@04_vistas.sql

PROMPT == Datos de demostración
@@05_datos_demo.sql

-- Si el cuerpo del paquete no compila, SHOW ERRORS lo muestra pero el script no falla:
-- se comprueba aquí para no dar la instalación por buena
DECLARE
    l_invalidos PLS_INTEGER;
BEGIN
    SELECT COUNT(*) INTO l_invalidos FROM user_objects WHERE status = 'INVALID';
    IF l_invalidos > 0 THEN
        RAISE_APPLICATION_ERROR(-20000, 'Hay ' || l_invalidos || ' objetos inválidos: revisa los errores de compilación');
    END IF;
END;
/

PROMPT == SoporteSalud instalado
