-- =====================================================================
-- SoporteSalud · Cuerpo del paquete pkg_tickets
-- =====================================================================
CREATE OR REPLACE PACKAGE BODY pkg_tickets AS

    -- ------------------------------------------------------------ utilidades privadas

    FUNCTION ahora RETURN TIMESTAMP IS
    BEGIN
        RETURN SYS_EXTRACT_UTC(SYSTIMESTAMP);
    END ahora;

    FUNCTION etiqueta_estado (p_estado IN tickets.estado%TYPE) RETURN VARCHAR2 IS
    BEGIN
        RETURN CASE p_estado
                   WHEN 'ABIERTO'  THEN 'abierto'
                   WHEN 'EN_CURSO' THEN 'en curso'
                   WHEN 'RESUELTO' THEN 'resuelto'
                   ELSE LOWER(p_estado)
               END;
    END etiqueta_estado;

    -- Quita espacios, comprueba que hay texto y que cabe en la columna
    FUNCTION texto_obligatorio (
        p_valor  IN VARCHAR2,
        p_campo  IN VARCHAR2,
        p_max    IN PLS_INTEGER) RETURN VARCHAR2
    IS
        l_valor VARCHAR2(4000 CHAR) := TRIM(p_valor);
    BEGIN
        IF l_valor IS NULL THEN
            RAISE_APPLICATION_ERROR(c_err_datos, p_campo || ' es obligatorio');
        END IF;
        IF LENGTH(l_valor) > p_max THEN
            RAISE_APPLICATION_ERROR(c_err_datos, p_campo || ': máximo ' || p_max || ' caracteres');
        END IF;
        RETURN l_valor;
    END texto_obligatorio;

    -- Bloquea la fila (SELECT ... FOR UPDATE) y comprueba que nadie la ha cambiado desde que el usuario la vio
    FUNCTION bloquear (
        p_id       IN tickets.id%TYPE,
        p_version  IN tickets.version%TYPE) RETURN tickets%ROWTYPE
    IS
        l_ticket tickets%ROWTYPE;
    BEGIN
        BEGIN
            SELECT * INTO l_ticket FROM tickets WHERE id = p_id FOR UPDATE;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                RAISE_APPLICATION_ERROR(c_err_no_existe, 'No existe el ticket #' || p_id);
        END;

        IF p_version IS NOT NULL AND l_ticket.version <> p_version THEN
            RAISE_APPLICATION_ERROR(c_err_concurrencia,
                'Otra persona ha modificado el ticket #' || p_id || ' mientras lo tenías abierto. Revisa su estado y vuelve a intentarlo.');
        END IF;
        RETURN l_ticket;
    END bloquear;

    -- ------------------------------------------------------------ cambios

    PROCEDURE crear (
        p_titulo       IN  tickets.titulo%TYPE,
        p_descripcion  IN  tickets.descripcion%TYPE,
        p_solicitante  IN  tickets.solicitante%TYPE,
        p_area         IN  tickets.area%TYPE,
        p_prioridad    IN  tickets.prioridad%TYPE,
        p_id           OUT tickets.id%TYPE)
    IS
        l_existe PLS_INTEGER;
    BEGIN
        IF p_area IS NULL OR p_area NOT IN ('HISTORIA_CLINICA', 'CITA_PREVIA', 'RECETA_ELECTRONICA',
                                            'EQUIPOS_MEDICOS', 'PUESTOS_TRABAJO', 'ACCESOS', 'OTROS') THEN
            RAISE_APPLICATION_ERROR(c_err_datos, 'Área no válida: ' || NVL(p_area, '(vacía)'));
        END IF;

        SELECT COUNT(*) INTO l_existe FROM prioridades WHERE codigo = p_prioridad;
        IF l_existe = 0 THEN
            RAISE_APPLICATION_ERROR(c_err_datos, 'Prioridad no válida: ' || NVL(p_prioridad, '(vacía)'));
        END IF;

        IF LENGTH(p_descripcion) > c_max_descripcion THEN
            RAISE_APPLICATION_ERROR(c_err_datos, 'La descripción: máximo ' || c_max_descripcion || ' caracteres');
        END IF;

        INSERT INTO tickets (titulo, descripcion, solicitante, area, prioridad, estado, creado_en)
        VALUES (texto_obligatorio(p_titulo, 'El título', c_max_titulo),
                TRIM(p_descripcion),
                texto_obligatorio(p_solicitante, 'El solicitante', c_max_persona),
                p_area,
                p_prioridad,
                'ABIERTO',
                ahora())
        RETURNING id INTO p_id;
    END crear;

    PROCEDURE iniciar (
        p_id       IN tickets.id%TYPE,
        p_tecnico  IN tickets.tecnico%TYPE,
        p_version  IN tickets.version%TYPE DEFAULT NULL)
    IS
        l_ticket  tickets%ROWTYPE := bloquear(p_id, p_version);
        l_tecnico tickets.tecnico%TYPE := texto_obligatorio(p_tecnico, 'El técnico asignado', c_max_persona);
    BEGIN
        IF l_ticket.estado <> 'ABIERTO' THEN
            RAISE_APPLICATION_ERROR(c_err_transicion,
                'Solo se puede empezar un ticket abierto (#' || p_id || ' está ' || etiqueta_estado(l_ticket.estado) || ')');
        END IF;

        UPDATE tickets
           SET estado               = 'EN_CURSO',
               tecnico              = l_tecnico,
               primera_respuesta_en = ahora(),
               version              = version + 1
         WHERE id = p_id;
    END iniciar;

    PROCEDURE resolver (
        p_id       IN tickets.id%TYPE,
        p_version  IN tickets.version%TYPE DEFAULT NULL)
    IS
        l_ticket tickets%ROWTYPE := bloquear(p_id, p_version);
        l_ahora  TIMESTAMP := ahora();
    BEGIN
        IF l_ticket.estado = 'RESUELTO' THEN
            RAISE_APPLICATION_ERROR(c_err_transicion, 'El ticket #' || p_id || ' ya está resuelto');
        END IF;

        UPDATE tickets
           SET estado               = 'RESUELTO',
               primera_respuesta_en = NVL(primera_respuesta_en, l_ahora),
               resuelto_en          = l_ahora,
               version              = version + 1
         WHERE id = p_id;
    END resolver;

    PROCEDURE reabrir (
        p_id       IN tickets.id%TYPE,
        p_version  IN tickets.version%TYPE DEFAULT NULL)
    IS
        l_ticket tickets%ROWTYPE := bloquear(p_id, p_version);
    BEGIN
        IF l_ticket.estado <> 'RESUELTO' THEN
            RAISE_APPLICATION_ERROR(c_err_transicion, 'Solo se puede reabrir un ticket resuelto');
        END IF;

        UPDATE tickets
           SET estado      = 'EN_CURSO',
               resuelto_en = NULL,
               version     = version + 1
         WHERE id = p_id;
    END reabrir;

    -- ------------------------------------------------------------ consultas

    PROCEDURE obtener (
        p_id      IN  tickets.id%TYPE,
        p_ticket  OUT SYS_REFCURSOR)
    IS
        l_existe PLS_INTEGER;
    BEGIN
        SELECT COUNT(*) INTO l_existe FROM tickets WHERE id = p_id;
        IF l_existe = 0 THEN
            RAISE_APPLICATION_ERROR(c_err_no_existe, 'No existe el ticket #' || p_id);
        END IF;

        OPEN p_ticket FOR
            SELECT id, version, titulo, descripcion, solicitante, area, prioridad, estado, tecnico,
                   creado_en, primera_respuesta_en, resuelto_en
              FROM tickets
             WHERE id = p_id;
    END obtener;

    PROCEDURE buscar (
        p_estado     IN  tickets.estado%TYPE,
        p_prioridad  IN  tickets.prioridad%TYPE,
        p_texto      IN  VARCHAR2,
        p_pagina     IN  PLS_INTEGER,
        p_tamano     IN  PLS_INTEGER,
        p_total      OUT PLS_INTEGER,
        p_tickets    OUT SYS_REFCURSOR)
    IS
        -- Se escapan % y _ para que el texto del usuario se busque tal cual
        l_patron VARCHAR2(400 CHAR) := CASE WHEN TRIM(p_texto) IS NOT NULL THEN
            '%' || REPLACE(REPLACE(REPLACE(LOWER(TRIM(p_texto)), '\', '\\'), '%', '\%'), '_', '\_') || '%' END;
        l_tamano PLS_INTEGER := LEAST(GREATEST(NVL(p_tamano, 20), 1), 100);
        l_desde  PLS_INTEGER := GREATEST(NVL(p_pagina, 0), 0) * l_tamano;
    BEGIN
        SELECT COUNT(*)
          INTO p_total
          FROM tickets t
         WHERE (p_estado IS NULL OR t.estado = p_estado)
           AND (p_prioridad IS NULL OR t.prioridad = p_prioridad)
           AND (l_patron IS NULL
                OR LOWER(t.titulo) LIKE l_patron ESCAPE '\'
                OR LOWER(t.solicitante) LIKE l_patron ESCAPE '\');

        OPEN p_tickets FOR
            SELECT t.id, t.version, t.titulo, t.descripcion, t.solicitante, t.area, t.prioridad, t.estado,
                   t.tecnico, t.creado_en, t.primera_respuesta_en, t.resuelto_en
              FROM tickets t
             WHERE (p_estado IS NULL OR t.estado = p_estado)
               AND (p_prioridad IS NULL OR t.prioridad = p_prioridad)
               AND (l_patron IS NULL
                    OR LOWER(t.titulo) LIKE l_patron ESCAPE '\'
                    OR LOWER(t.solicitante) LIKE l_patron ESCAPE '\')
             ORDER BY t.creado_en DESC, t.id DESC
            OFFSET l_desde ROWS FETCH NEXT l_tamano ROWS ONLY;
    END buscar;

    PROCEDURE activos_entre (
        p_desde    IN  TIMESTAMP,
        p_hasta    IN  TIMESTAMP,
        p_tickets  OUT SYS_REFCURSOR)
    IS
    BEGIN
        OPEN p_tickets FOR
            SELECT id, version, titulo, descripcion, solicitante, area, prioridad, estado, tecnico,
                   creado_en, primera_respuesta_en, resuelto_en
              FROM tickets
             WHERE creado_en < p_hasta
               AND (resuelto_en IS NULL OR resuelto_en >= p_desde);
    END activos_entre;

END pkg_tickets;
/

SHOW ERRORS PACKAGE BODY pkg_tickets
