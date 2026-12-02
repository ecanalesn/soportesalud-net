-- =====================================================================
-- SoporteSalud · Consultas de ejemplo para informes
-- Preguntas típicas de dirección respondidas con SQL sobre la vista v_tickets_sla.
-- Las fechas están en UTC; para agrupar por día en hora de Madrid se convierte con FROM_TZ.
-- =====================================================================

-- 1. Cumplimiento de SLA por prioridad de los tickets resueltos el mes pasado
SELECT prioridad_nombre                                                     AS prioridad,
       COUNT(*)                                                             AS resueltos,
       ROUND(AVG(horas_respuesta), 1)                                       AS respuesta_media_h,
       ROUND(AVG(horas_resolucion), 1)                                      AS resolucion_media_h,
       ROUND(100 * AVG(CASE sla_respuesta_ok  WHEN 'S' THEN 1 ELSE 0 END), 1) AS sla_respuesta_pct,
       ROUND(100 * AVG(CASE sla_resolucion_ok WHEN 'S' THEN 1 ELSE 0 END), 1) AS sla_resolucion_pct
  FROM v_tickets_sla
 WHERE resuelto_en >= ADD_MONTHS(TRUNC(SYS_EXTRACT_UTC(SYSTIMESTAMP), 'MM'), -1)
   AND resuelto_en <  TRUNC(SYS_EXTRACT_UTC(SYSTIMESTAMP), 'MM')
 GROUP BY prioridad_nombre, prioridad_orden
 ORDER BY prioridad_orden;

-- 2. Tickets pendientes que ya están fuera de plazo, de los más urgentes a los menos
SELECT id, titulo, prioridad_nombre AS prioridad, estado, tecnico,
       limite_resolucion,
       ROUND((CAST(SYS_EXTRACT_UTC(SYSTIMESTAMP) AS DATE) - CAST(limite_resolucion AS DATE)) * 24, 1) AS horas_de_retraso
  FROM v_tickets_sla
 WHERE estado <> 'RESUELTO'
   AND sla_resolucion_ok = 'N'
 ORDER BY prioridad_orden, limite_resolucion;

-- 3. Carga de trabajo por técnico: tickets en curso y resueltos en los últimos 30 días
SELECT NVL(tecnico, '(sin asignar)')                                          AS tecnico,
       SUM(CASE WHEN estado = 'EN_CURSO' THEN 1 ELSE 0 END)                   AS en_curso,
       SUM(CASE WHEN resuelto_en >= SYS_EXTRACT_UTC(SYSTIMESTAMP) - INTERVAL '30' DAY
                THEN 1 ELSE 0 END)                                            AS resueltos_30_dias
  FROM v_tickets_sla
 GROUP BY tecnico
 ORDER BY en_curso DESC, resueltos_30_dias DESC;

-- 4. Áreas con más incidencias en los últimos 90 días y su porcentaje sobre el total
SELECT area,
       COUNT(*)                                            AS tickets,
       ROUND(100 * RATIO_TO_REPORT(COUNT(*)) OVER (), 1)   AS porcentaje
  FROM tickets
 WHERE creado_en >= SYS_EXTRACT_UTC(SYSTIMESTAMP) - INTERVAL '90' DAY
 GROUP BY area
 ORDER BY tickets DESC;

-- 5. Tickets creados por día de la semana y franja horaria (hora de Madrid): ¿cuándo hay más carga?
SELECT TO_CHAR(local_creado, 'D')                                  AS dia_num,
       TO_CHAR(local_creado, 'Day', 'NLS_DATE_LANGUAGE=SPANISH')   AS dia,
       CASE WHEN EXTRACT(HOUR FROM local_creado) < 12 THEN 'Mañana' ELSE 'Tarde' END AS franja,
       COUNT(*)                                                    AS tickets
  FROM (SELECT FROM_TZ(creado_en, 'UTC') AT TIME ZONE 'Europe/Madrid' AS local_creado FROM tickets)
 GROUP BY TO_CHAR(local_creado, 'D'), TO_CHAR(local_creado, 'Day', 'NLS_DATE_LANGUAGE=SPANISH'),
          CASE WHEN EXTRACT(HOUR FROM local_creado) < 12 THEN 'Mañana' ELSE 'Tarde' END
 ORDER BY dia_num, franja;
