-- =====================================================================
-- SoporteSalud · Especificación del paquete pkg_tickets
-- Casos de uso sobre tickets. La aplicación no hace INSERT ni UPDATE:
-- todo cambio pasa por aquí, con sus validaciones y reglas de estado.
-- Los procedimientos no hacen COMMIT: la transacción la decide quien llama.
-- =====================================================================
CREATE OR REPLACE PACKAGE pkg_tickets AS

    -- Errores de negocio. La aplicación los traduce a HTTP:
    -- 20001 → 404, 20002 y 20003 → 409, 20004 → 400
    c_err_no_existe     CONSTANT PLS_INTEGER := -20001;
    c_err_transicion    CONSTANT PLS_INTEGER := -20002;
    c_err_concurrencia  CONSTANT PLS_INTEGER := -20003;
    c_err_datos         CONSTANT PLS_INTEGER := -20004;

    c_max_titulo        CONSTANT PLS_INTEGER := 120;
    c_max_descripcion   CONSTANT PLS_INTEGER := 2000;
    c_max_persona       CONSTANT PLS_INTEGER := 80;

    -- Alta de un ticket en estado ABIERTO
    PROCEDURE crear (
        p_titulo       IN  tickets.titulo%TYPE,
        p_descripcion  IN  tickets.descripcion%TYPE,
        p_solicitante  IN  tickets.solicitante%TYPE,
        p_area         IN  tickets.area%TYPE,
        p_prioridad    IN  tickets.prioridad%TYPE,
        p_id           OUT tickets.id%TYPE);

    -- ABIERTO → EN_CURSO: un técnico se lo asigna y cuenta como primera respuesta.
    -- p_version es la versión que vio el usuario (NULL = no comprobar).
    PROCEDURE iniciar (
        p_id       IN tickets.id%TYPE,
        p_tecnico  IN tickets.tecnico%TYPE,
        p_version  IN tickets.version%TYPE DEFAULT NULL);

    -- ABIERTO o EN_CURSO → RESUELTO. Si se resuelve sin pasar por EN_CURSO,
    -- la resolución cuenta también como primera respuesta.
    PROCEDURE resolver (
        p_id       IN tickets.id%TYPE,
        p_version  IN tickets.version%TYPE DEFAULT NULL);

    -- RESUELTO → EN_CURSO. La primera respuesta se conserva.
    PROCEDURE reabrir (
        p_id       IN tickets.id%TYPE,
        p_version  IN tickets.version%TYPE DEFAULT NULL);

    -- Un ticket (error 20001 si no existe)
    PROCEDURE obtener (
        p_id      IN  tickets.id%TYPE,
        p_ticket  OUT SYS_REFCURSOR);

    -- Listado paginado, del más reciente al más antiguo. Filtros opcionales (NULL = todos);
    -- p_texto busca en el título y en el solicitante. p_pagina empieza en 0.
    PROCEDURE buscar (
        p_estado     IN  tickets.estado%TYPE,
        p_prioridad  IN  tickets.prioridad%TYPE,
        p_texto      IN  VARCHAR2,
        p_pagina     IN  PLS_INTEGER,
        p_tamano     IN  PLS_INTEGER,
        p_total      OUT PLS_INTEGER,
        p_tickets    OUT SYS_REFCURSOR);

    -- Tickets con actividad en [p_desde, p_hasta): creados antes del final del periodo
    -- y sin resolver al empezarlo. Son los que necesita el panel de indicadores del mes.
    PROCEDURE activos_entre (
        p_desde    IN  TIMESTAMP,
        p_hasta    IN  TIMESTAMP,
        p_tickets  OUT SYS_REFCURSOR);

END pkg_tickets;
/
