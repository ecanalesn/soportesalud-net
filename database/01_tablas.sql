-- =====================================================================
-- SoporteSalud · Tablas
-- Las fechas se guardan en UTC (TIMESTAMP sin zona); la aplicación las
-- muestra en la zona horaria configurada (Europe/Madrid por defecto).
-- =====================================================================

-- Prioridades y sus objetivos de servicio (SLA), en horas naturales.
-- Los mismos valores están en Domain/Priority.cs: si se cambian aquí, hay que cambiarlos también allí.
CREATE TABLE prioridades (
    codigo            VARCHAR2(10)      NOT NULL,
    nombre            VARCHAR2(20 CHAR) NOT NULL,
    orden             NUMBER(2)         NOT NULL,
    horas_respuesta   NUMBER(4)         NOT NULL,
    horas_resolucion  NUMBER(4)         NOT NULL,
    CONSTRAINT prioridades_pk PRIMARY KEY (codigo),
    CONSTRAINT prioridades_horas_ck CHECK (horas_respuesta > 0 AND horas_resolucion >= horas_respuesta)
);

INSERT INTO prioridades (codigo, nombre, orden, horas_respuesta, horas_resolucion) VALUES ('CRITICA', 'Crítica', 1,  1,   4);
INSERT INTO prioridades (codigo, nombre, orden, horas_respuesta, horas_resolucion) VALUES ('ALTA',    'Alta',    2,  4,  24);
INSERT INTO prioridades (codigo, nombre, orden, horas_respuesta, horas_resolucion) VALUES ('MEDIA',   'Media',   3,  8,  72);
INSERT INTO prioridades (codigo, nombre, orden, horas_respuesta, horas_resolucion) VALUES ('BAJA',    'Baja',    4, 24, 120);

CREATE TABLE tickets (
    id                    NUMBER GENERATED ALWAYS AS IDENTITY,
    -- Bloqueo optimista: cada cambio de estado suma 1 y la aplicación envía la versión que vio
    version               NUMBER(10)          DEFAULT 0 NOT NULL,
    titulo                VARCHAR2(120 CHAR)  NOT NULL,
    descripcion           VARCHAR2(2000 CHAR),
    solicitante           VARCHAR2(80 CHAR)   NOT NULL,
    area                  VARCHAR2(30)        NOT NULL,
    prioridad             VARCHAR2(10)        NOT NULL,
    estado                VARCHAR2(10)        DEFAULT 'ABIERTO' NOT NULL,
    tecnico               VARCHAR2(80 CHAR),
    creado_en             TIMESTAMP           NOT NULL,
    primera_respuesta_en  TIMESTAMP,
    resuelto_en           TIMESTAMP,
    CONSTRAINT tickets_pk PRIMARY KEY (id),
    CONSTRAINT tickets_prioridad_fk FOREIGN KEY (prioridad) REFERENCES prioridades (codigo),
    CONSTRAINT tickets_area_ck CHECK (area IN ('HISTORIA_CLINICA', 'CITA_PREVIA', 'RECETA_ELECTRONICA',
                                               'EQUIPOS_MEDICOS', 'PUESTOS_TRABAJO', 'ACCESOS', 'OTROS')),
    CONSTRAINT tickets_estado_ck CHECK (estado IN ('ABIERTO', 'EN_CURSO', 'RESUELTO')),
    -- Cada estado lleva sus marcas de tiempo: la base de datos no admite combinaciones imposibles
    CONSTRAINT tickets_estado_fechas_ck CHECK (
           (estado = 'ABIERTO'  AND primera_respuesta_en IS NULL     AND resuelto_en IS NULL)
        OR (estado = 'EN_CURSO' AND primera_respuesta_en IS NOT NULL AND resuelto_en IS NULL)
        OR (estado = 'RESUELTO' AND primera_respuesta_en IS NOT NULL AND resuelto_en IS NOT NULL)),
    CONSTRAINT tickets_orden_fechas_ck CHECK (primera_respuesta_en >= creado_en AND resuelto_en >= primera_respuesta_en)
);

COMMENT ON TABLE  tickets                      IS 'Incidencias técnicas de la red de clínicas';
COMMENT ON COLUMN tickets.version              IS 'Bloqueo optimista: se incrementa en cada cambio';
COMMENT ON COLUMN tickets.creado_en            IS 'Alta del ticket (UTC)';
COMMENT ON COLUMN tickets.primera_respuesta_en IS 'Un técnico se lo asigna, o se resuelve directamente (UTC)';
COMMENT ON COLUMN tickets.resuelto_en          IS 'Resolución; se borra al reabrir (UTC)';

-- Listado (filtros por estado y prioridad, orden por fecha) y panel (actividad de un mes)
CREATE INDEX tickets_estado_prioridad_ix ON tickets (estado, prioridad);
CREATE INDEX tickets_creado_en_ix        ON tickets (creado_en);
CREATE INDEX tickets_resuelto_en_ix      ON tickets (resuelto_en);

COMMIT;
