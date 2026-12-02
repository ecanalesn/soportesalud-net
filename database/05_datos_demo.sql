-- =====================================================================
-- SoporteSalud · Datos de demostración
-- Genera 300 tickets ficticios de los últimos 90 días, en horario laboral
-- (8:00–19:00 de lunes a viernes, hora de Madrid), con tiempos de respuesta
-- y resolución alrededor del objetivo de SLA: la mayoría lo cumple y alguno se pasa.
-- Usa una semilla fija. Si la tabla ya tiene tickets, no hace nada.
-- =====================================================================
SET SERVEROUTPUT ON

DECLARE
    c_tickets  CONSTANT PLS_INTEGER := 300;
    c_dias     CONSTANT PLS_INTEGER := 90;
    c_zona     CONSTANT VARCHAR2(30) := 'Europe/Madrid';

    TYPE t_textos IS TABLE OF VARCHAR2(200 CHAR);
    TYPE t_textos_por_clave IS TABLE OF t_textos INDEX BY VARCHAR2(30);
    TYPE t_horas_por_clave  IS TABLE OF NUMBER   INDEX BY VARCHAR2(30);

    l_areas  t_textos := t_textos('HISTORIA_CLINICA', 'CITA_PREVIA', 'RECETA_ELECTRONICA',
                                  'EQUIPOS_MEDICOS', 'PUESTOS_TRABAJO', 'ACCESOS', 'OTROS');
    l_solicitantes t_textos := t_textos(
        'Dra. Lucía Martín', 'Dr. Javier Romero', 'Marta Navarro (enfermería)', 'Sergio Torres (recepción)',
        'Dra. Paula Gil', 'Daniel Ortega (laboratorio)', 'Elena Rubio (enfermería)', 'Dr. Hugo Serrano',
        'Clara Molina (recepción)', 'Adrián Vidal (radiología)');
    l_sedes    t_textos := t_textos('Clínica Centro', 'Clínica Norte', 'Clínica Sur');
    l_tecnicos t_textos := t_textos('Estefanía C.', 'Andrés P.', 'Nuria L.');

    l_titulos          t_textos_por_clave;
    l_horas_respuesta  t_horas_por_clave;
    l_horas_resolucion t_horas_por_clave;

    l_ahora      TIMESTAMP := SYS_EXTRACT_UTC(SYSTIMESTAMP);
    l_hoy        DATE      := TRUNC(CAST(SYSTIMESTAMP AT TIME ZONE 'Europe/Madrid' AS DATE));
    l_existentes PLS_INTEGER;

    l_dia         DATE;
    l_titulo      VARCHAR2(120 CHAR);
    l_descripcion VARCHAR2(2000 CHAR);
    l_solicitante VARCHAR2(80 CHAR);
    l_area       VARCHAR2(30);
    l_prioridad  VARCHAR2(10);
    l_tirada     PLS_INTEGER;
    l_esperando  BOOLEAN;
    l_atascado   BOOLEAN;
    l_creado     TIMESTAMP;
    l_respondido TIMESTAMP;
    l_resuelto   TIMESTAMP;
    l_estado     VARCHAR2(10);
    l_tecnico    VARCHAR2(80 CHAR);
    l_resp_en    TIMESTAMP;
    l_res_en     TIMESTAMP;

    -- Entero al azar entre 0 y p_n - 1
    FUNCTION azar (p_n IN PLS_INTEGER) RETURN PLS_INTEGER IS
    BEGIN
        RETURN TRUNC(DBMS_RANDOM.VALUE(0, p_n));
    END azar;

    FUNCTION elegir (p_opciones IN t_textos) RETURN VARCHAR2 IS
    BEGIN
        RETURN p_opciones(azar(p_opciones.COUNT) + 1);
    END elegir;
BEGIN
    SELECT COUNT(*) INTO l_existentes FROM tickets;
    IF l_existentes > 0 THEN
        DBMS_OUTPUT.PUT_LINE('La tabla ya tiene ' || l_existentes || ' tickets: no se cargan datos de demostración.');
        RETURN;
    END IF;

    FOR p IN (SELECT codigo, horas_respuesta, horas_resolucion FROM prioridades) LOOP
        l_horas_respuesta(p.codigo)  := p.horas_respuesta;
        l_horas_resolucion(p.codigo) := p.horas_resolucion;
    END LOOP;

    l_titulos('HISTORIA_CLINICA') := t_textos(
        'No se guardan los cambios en la historia clínica del paciente',
        'Los resultados de la analítica no aparecen en la historia clínica',
        'El informe de alta no se genera en PDF',
        'Paciente duplicado en el sistema',
        'La historia clínica tarda más de un minuto en abrirse');
    l_titulos('CITA_PREVIA') := t_textos(
        'La agenda de un médico no muestra los huecos libres',
        'Los pacientes no reciben el SMS de recordatorio de cita',
        'Error al cambiar una cita desde recepción',
        'Citas duplicadas en la agenda de fisioterapia',
        'Los pacientes no pueden cancelar la cita desde la web');
    l_titulos('RECETA_ELECTRONICA') := t_textos(
        'No se puede firmar la receta electrónica',
        'La receta no aparece en la farmacia',
        'El buscador de medicamentos no encuentra un fármaco',
        'No se imprime la hoja de tratamiento para el paciente');
    l_titulos('EQUIPOS_MEDICOS') := t_textos(
        'El ecógrafo no envía las imágenes a la historia clínica',
        'El electrocardiógrafo no imprime el informe',
        'Las radiografías no se ven desde la consulta',
        'El tensiómetro digital no conecta con el ordenador',
        'La nevera de vacunas no envía las alertas de temperatura');
    l_titulos('PUESTOS_TRABAJO') := t_textos(
        'La impresora de etiquetas de muestras no imprime',
        'El ordenador de la consulta no arranca',
        'Sin conexión a internet en recepción',
        'El lector de tarjeta sanitaria no lee las tarjetas',
        'La pantalla de llamada de pacientes de la sala de espera no funciona');
    l_titulos('ACCESOS') := t_textos(
        'Alta de usuario para una médica de nueva incorporación',
        'Contraseña bloqueada tras varios intentos',
        'Certificado digital caducado: no se pueden firmar informes',
        'Permiso para consultar historias clínicas de otra especialidad');
    l_titulos('OTROS') := t_textos(
        'Formación sobre el nuevo programa de agenda',
        'Solicitud de un segundo monitor para recepción',
        'Duda sobre protección de datos al enviar informes por correo');

    DBMS_RANDOM.SEED(42);

    FOR i IN 1 .. c_tickets LOOP
        -- Un día laborable de los últimos c_dias, entre las 8:00 y las 19:00 hora de Madrid
        LOOP
            l_dia := l_hoy - azar(c_dias);
            CONTINUE WHEN TO_CHAR(l_dia, 'DY', 'NLS_DATE_LANGUAGE=ENGLISH') IN ('SAT', 'SUN');
            l_creado := SYS_EXTRACT_UTC(FROM_TZ(CAST(l_dia AS TIMESTAMP)
                                                + NUMTODSINTERVAL(8 * 60 + azar(11 * 60), 'MINUTE'), c_zona));
            EXIT WHEN l_creado < l_ahora;
        END LOOP;

        l_area := elegir(l_areas);
        l_tirada := azar(100);
        l_prioridad := CASE WHEN l_tirada < 8  THEN 'CRITICA'
                            WHEN l_tirada < 30 THEN 'ALTA'
                            WHEN l_tirada < 78 THEN 'MEDIA'
                            ELSE 'BAJA' END;

        -- Parte de los tickets de los últimos tres días sigue en cola esperando técnico,
        -- y alguno se queda atascado "en curso" (depende de otro equipo, falta información…)
        l_esperando := l_ahora - l_creado < INTERVAL '72' HOUR AND azar(100) < 50;
        l_atascado  := azar(100) < 3;

        l_estado  := 'ABIERTO';
        l_tecnico := NULL;
        l_resp_en := NULL;
        l_res_en  := NULL;

        l_respondido := l_creado + NUMTODSINTERVAL(l_horas_respuesta(l_prioridad) * (0.05 + DBMS_RANDOM.VALUE * 1.2), 'HOUR');
        IF NOT l_esperando AND l_respondido < l_ahora THEN
            l_estado  := 'EN_CURSO';
            l_tecnico := elegir(l_tecnicos);
            l_resp_en := l_respondido;

            l_resuelto := l_creado + NUMTODSINTERVAL(l_horas_resolucion(l_prioridad) * (0.15 + DBMS_RANDOM.VALUE * 1.15), 'HOUR');
            IF NOT l_atascado AND l_resuelto < l_ahora AND l_resuelto > l_respondido THEN
                l_estado := 'RESUELTO';
                l_res_en := l_resuelto;
            END IF;
        END IF;

        -- Las funciones locales (elegir, azar) no se pueden llamar desde SQL: se calculan antes del INSERT
        l_titulo      := elegir(l_titulos(l_area));
        l_descripcion := 'Sede: ' || l_sedes(MOD(i - 1, l_sedes.COUNT) + 1)
                         || '. Incidencia de ejemplo generada para la demostración.';
        l_solicitante := elegir(l_solicitantes);

        INSERT INTO tickets (titulo, descripcion, solicitante, area, prioridad, estado, tecnico,
                             creado_en, primera_respuesta_en, resuelto_en)
        VALUES (l_titulo, l_descripcion, l_solicitante, l_area, l_prioridad, l_estado, l_tecnico,
                l_creado, l_resp_en, l_res_en);
    END LOOP;

    COMMIT;
    DBMS_OUTPUT.PUT_LINE('Cargados ' || c_tickets || ' tickets de demostración.');
END;
/
