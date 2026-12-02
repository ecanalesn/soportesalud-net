-- =====================================================================
-- SoporteSalud · Vista para informes
-- Cada ticket con sus plazos de SLA y si los cumple. Sirve para sacar
-- informes con SQL (ver consultas_informes.sql) sin repetir los cálculos.
-- =====================================================================
CREATE OR REPLACE VIEW v_tickets_sla AS
SELECT t.id,
       t.titulo,
       t.area,
       t.prioridad,
       p.nombre                                                   AS prioridad_nombre,
       p.orden                                                    AS prioridad_orden,
       t.estado,
       t.solicitante,
       t.tecnico,
       t.creado_en,
       t.primera_respuesta_en,
       t.resuelto_en,
       t.creado_en + NUMTODSINTERVAL(p.horas_respuesta, 'HOUR')   AS limite_respuesta,
       t.creado_en + NUMTODSINTERVAL(p.horas_resolucion, 'HOUR')  AS limite_resolucion,
       -- Horas con un decimal (NULL si aún no ha ocurrido)
       ROUND((CAST(t.primera_respuesta_en AS DATE) - CAST(t.creado_en AS DATE)) * 24, 1) AS horas_respuesta,
       ROUND((CAST(t.resuelto_en AS DATE) - CAST(t.creado_en AS DATE)) * 24, 1)          AS horas_resolucion,
       -- 'S' si se cumplió (o, si sigue pendiente, si todavía está en plazo)
       CASE WHEN NVL(t.primera_respuesta_en, SYS_EXTRACT_UTC(SYSTIMESTAMP))
                 <= t.creado_en + NUMTODSINTERVAL(p.horas_respuesta, 'HOUR')
            THEN 'S' ELSE 'N' END                                 AS sla_respuesta_ok,
       CASE WHEN NVL(t.resuelto_en, SYS_EXTRACT_UTC(SYSTIMESTAMP))
                 <= t.creado_en + NUMTODSINTERVAL(p.horas_resolucion, 'HOUR')
            THEN 'S' ELSE 'N' END                                 AS sla_resolucion_ok
  FROM tickets t
  JOIN prioridades p ON p.codigo = t.prioridad;
