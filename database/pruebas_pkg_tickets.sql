-- =====================================================================
-- SoporteSalud · Pruebas del paquete pkg_tickets
-- Comprueba las reglas de negocio directamente en la base de datos:
-- transiciones de estado, validaciones, bloqueo optimista y búsqueda.
-- No deja rastro: todo se deshace con ROLLBACK al final.
--   sqlplus soporte/soporte@//localhost:1521/FREEPDB1 @database/pruebas_pkg_tickets.sql
-- =====================================================================
SET SERVEROUTPUT ON
SET DEFINE OFF

DECLARE
    l_id      tickets.id%TYPE;
    l_otro    tickets.id%TYPE;
    l_ticket  tickets%ROWTYPE;
    l_total   PLS_INTEGER;
    l_cursor  SYS_REFCURSOR;
    l_pruebas PLS_INTEGER := 0;

    PROCEDURE comprobar (p_condicion IN BOOLEAN, p_prueba IN VARCHAR2) IS
    BEGIN
        IF p_condicion IS NULL OR NOT p_condicion THEN
            RAISE_APPLICATION_ERROR(-20999, 'FALLA: ' || p_prueba);
        END IF;
        l_pruebas := l_pruebas + 1;
        DBMS_OUTPUT.PUT_LINE('  ok  ' || p_prueba);
    END comprobar;

    -- Se llama desde el bloque EXCEPTION, pasándole SQLCODE
    PROCEDURE comprobar_error (p_obtenido IN PLS_INTEGER, p_esperado IN PLS_INTEGER, p_prueba IN VARCHAR2) IS
    BEGIN
        comprobar(p_obtenido = p_esperado, p_prueba || ' (esperado ' || p_esperado || ', obtenido ' || p_obtenido || ')');
    END comprobar_error;

    FUNCTION leer (p_id IN tickets.id%TYPE) RETURN tickets%ROWTYPE IS
        l tickets%ROWTYPE;
    BEGIN
        SELECT * INTO l FROM tickets WHERE id = p_id;
        RETURN l;
    END leer;
BEGIN
    DBMS_OUTPUT.PUT_LINE('Pruebas de pkg_tickets');
    SAVEPOINT antes_de_las_pruebas;

    -- Alta
    pkg_tickets.crear('  Prueba pkg: 100% de CPU en el servidor  ', NULL, 'Dra. Prueba', 'PUESTOS_TRABAJO', 'ALTA', l_id);
    l_ticket := leer(l_id);
    comprobar(l_ticket.estado = 'ABIERTO' AND l_ticket.version = 0, 'un ticket nuevo está abierto, con versión 0');
    comprobar(l_ticket.titulo = 'Prueba pkg: 100% de CPU en el servidor', 'el título se guarda sin espacios a los lados');
    comprobar(l_ticket.primera_respuesta_en IS NULL AND l_ticket.resuelto_en IS NULL, 'un ticket nuevo no tiene respuesta ni resolución');

    BEGIN
        pkg_tickets.crear('Sin prioridad válida', NULL, 'Dra. Prueba', 'OTROS', 'URGENTISIMA', l_otro);
        comprobar(FALSE, 'una prioridad que no existe se rechaza');
    EXCEPTION WHEN OTHERS THEN
        comprobar_error(SQLCODE, pkg_tickets.c_err_datos, 'una prioridad que no existe se rechaza');
    END;

    BEGIN
        pkg_tickets.crear('   ', NULL, 'Dra. Prueba', 'OTROS', 'BAJA', l_otro);
        comprobar(FALSE, 'un título en blanco se rechaza');
    EXCEPTION WHEN OTHERS THEN
        comprobar_error(SQLCODE, pkg_tickets.c_err_datos, 'un título en blanco se rechaza');
    END;

    -- Transiciones no permitidas desde ABIERTO
    BEGIN
        pkg_tickets.reabrir(l_id);
        comprobar(FALSE, 'no se puede reabrir un ticket abierto');
    EXCEPTION WHEN OTHERS THEN
        comprobar_error(SQLCODE, pkg_tickets.c_err_transicion, 'no se puede reabrir un ticket abierto');
    END;

    BEGIN
        pkg_tickets.iniciar(l_id, '   ', 0);
        comprobar(FALSE, 'para empezar hace falta un técnico');
    EXCEPTION WHEN OTHERS THEN
        comprobar_error(SQLCODE, pkg_tickets.c_err_datos, 'para empezar hace falta un técnico');
    END;

    -- ABIERTO → EN_CURSO
    pkg_tickets.iniciar(l_id, 'Estefanía C.', 0);
    l_ticket := leer(l_id);
    comprobar(l_ticket.estado = 'EN_CURSO' AND l_ticket.tecnico = 'Estefanía C.', 'al empezar pasa a en curso con su técnico');
    comprobar(l_ticket.primera_respuesta_en IS NOT NULL AND l_ticket.version = 1, 'empezar registra la primera respuesta y sube la versión');

    -- Bloqueo optimista: alguien con la versión antigua no puede pisar el cambio
    BEGIN
        pkg_tickets.resolver(l_id, 0);
        comprobar(FALSE, 'un cambio con una versión antigua se rechaza');
    EXCEPTION WHEN OTHERS THEN
        comprobar_error(SQLCODE, pkg_tickets.c_err_concurrencia, 'un cambio con una versión antigua se rechaza');
    END;

    -- EN_CURSO → RESUELTO → EN_CURSO
    pkg_tickets.resolver(l_id, 1);
    l_ticket := leer(l_id);
    comprobar(l_ticket.estado = 'RESUELTO' AND l_ticket.resuelto_en IS NOT NULL, 'resolver lo pasa a resuelto');

    BEGIN
        pkg_tickets.resolver(l_id);
        comprobar(FALSE, 'no se puede resolver dos veces');
    EXCEPTION WHEN OTHERS THEN
        comprobar_error(SQLCODE, pkg_tickets.c_err_transicion, 'no se puede resolver dos veces');
    END;

    pkg_tickets.reabrir(l_id, 2);
    l_ticket := leer(l_id);
    comprobar(l_ticket.estado = 'EN_CURSO' AND l_ticket.resuelto_en IS NULL AND l_ticket.primera_respuesta_en IS NOT NULL,
              'reabrir vuelve a en curso, borra la resolución y conserva la primera respuesta');

    -- Resolver directamente un ticket abierto: la resolución cuenta como primera respuesta
    pkg_tickets.crear('Prueba pkg: consulta rápida', 'Se resuelve por teléfono', 'Clara Prueba', 'OTROS', 'BAJA', l_otro);
    pkg_tickets.resolver(l_otro);
    l_ticket := leer(l_otro);
    comprobar(l_ticket.primera_respuesta_en = l_ticket.resuelto_en, 'resolver sin empezar cuenta como primera respuesta');

    -- Consultas
    BEGIN
        pkg_tickets.obtener(-1, l_cursor);
        comprobar(FALSE, 'obtener un ticket que no existe da error');
    EXCEPTION WHEN OTHERS THEN
        comprobar_error(SQLCODE, pkg_tickets.c_err_no_existe, 'obtener un ticket que no existe da error');
    END;

    pkg_tickets.buscar(NULL, NULL, '100%', 0, 20, l_total, l_cursor);
    CLOSE l_cursor;
    comprobar(l_total = 1, 'el % del texto buscado se busca tal cual, no como comodín');

    pkg_tickets.buscar('RESUELTO', 'BAJA', 'prueba pkg', 0, 20, l_total, l_cursor);
    CLOSE l_cursor;
    comprobar(l_total = 1, 'la búsqueda combina estado, prioridad y texto sin distinguir mayúsculas');

    ROLLBACK TO antes_de_las_pruebas;
    DBMS_OUTPUT.PUT_LINE(l_pruebas || ' pruebas superadas');
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK TO antes_de_las_pruebas;
        RAISE;
END;
/
