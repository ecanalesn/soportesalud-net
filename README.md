# 🏥 SoporteSalud .NET: Panel de Incidencias con Oracle

![.NET 10](https://img.shields.io/badge/.NET-10-512bd4)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512bd4)
![Oracle 23ai](https://img.shields.io/badge/Oracle-23ai%20Free-f80000)
![PL/SQL](https://img.shields.io/badge/PL%2FSQL-paquete%20pkg__tickets-f80000)

## 📋 Descripción del Proyecto
SoporteSalud es una aplicación web para gestionar las incidencias técnicas de una red de clínicas médicas (Clínica Centro, Norte y Sur). El personal sanitario y de recepción da de alta tickets con prioridad, área y estado (abierto, en curso, resuelto), y el equipo técnico los atiende. Cada prioridad tiene objetivos de SLA de primera respuesta y de resolución. Un panel de indicadores para dirección muestra los tiempos, el cumplimiento de SLA y la evolución diaria, y genera un informe mensual para Excel.

Es la versión **C# / ASP.NET Core + Oracle** del **módulo de incidencias** de [SoporteSalud](https://github.com/ecanalesn/soportesalud), que hice antes con Java y Spring Boot. No incluye el módulo de Vigencias (certificados del personal). La funcionalidad de incidencias es la misma; cambia dónde viven las reglas de negocio:

> [!NOTE]
> **Las reglas de negocio están en la base de datos**, en el paquete PL/SQL `pkg_tickets`: altas, cambios de estado, validaciones y bloqueo optimista. La aplicación .NET no hace ni un `INSERT` ni un `UPDATE`: llama a los procedimientos con ODP.NET y traduce sus errores a respuestas HTTP. Es el reparto habitual en muchas aplicaciones corporativas sobre Oracle.

## ✨ Características Principales
- 🎫 **Gestión de Tickets**: alta con validación, listado paginado con búsqueda y filtros, y detalle con los cambios de estado (*Abierto → En curso*: un técnico se lo asigna y cuenta como primera respuesta; *En curso → Resuelto*; *Resuelto → En curso*: reabrir).
- 🔒 **Bloqueo Optimista**: cada formulario envía la versión del ticket que se estaba viendo; si otra persona lo ha cambiado mientras tanto, el cambio se rechaza con un aviso en lugar de pisarlo.
- ⏱️ **SLA por Prioridad**: guardados en la tabla `PRIORIDADES`.

  | Prioridad | Primera respuesta | Resolución |
  |---|---|---|
  | Crítica | 1 h | 4 h |
  | Alta | 4 h | 24 h |
  | Media | 8 h | 72 h |
  | Baja | 24 h | 120 h |

- 📊 **Panel Mensual**: tickets creados, resueltos y pendientes (con los que están fuera de SLA), media y mediana de respuesta y de resolución, cumplimiento de SLA por prioridad, evolución diaria y tickets por área con Chart.js.
- 📄 **Informe Mensual en CSV**: se abre con doble clic en Excel en español (punto y coma, coma decimal y BOM UTF-8).
- 🧾 **Consultas para Informes**: la vista `V_TICKETS_SLA` y ejemplos de SQL para responder preguntas de dirección (cumplimiento del mes, tickets fuera de plazo, carga por técnico…).
- 🔌 **API REST** con errores en formato estándar RFC 9457.

## 🛠️ Tecnologías Utilizadas
- **Base de datos**: Oracle Database 23ai Free (vale también XE 21c), PL/SQL
- **Backend**: C# 14, .NET 10, ASP.NET Core MVC, ODP.NET (`Oracle.ManagedDataAccess.Core`)
- **Frontend**: vistas Razor, Bootstrap 5 y Chart.js 4
- **Pruebas**: xUnit en .NET y un script de pruebas en PL/SQL para el paquete
- **Entorno local**: Docker Compose con la imagen `gvenzl/oracle-free`

## 🗄️ Base de Datos (Oracle)

```text
database/
├── 00_crear_usuario.sql      # Usuario SOPORTE (solo si no usas Docker)
├── 01_tablas.sql             # PRIORIDADES y TICKETS, con restricciones e índices
├── 02_pkg_tickets.pks        # Especificación del paquete
├── 03_pkg_tickets.pkb        # Cuerpo del paquete
├── 04_vistas.sql             # V_TICKETS_SLA, para informes
├── 05_datos_demo.sql         # 300 tickets de ejemplo generados con PL/SQL
├── instalar.sql              # Ejecuta todo en orden
├── desinstalar.sql           # Borra los objetos para empezar de cero
├── pruebas_pkg_tickets.sql   # Pruebas de las reglas de negocio (con ROLLBACK)
└── consultas_informes.sql    # Consultas de ejemplo para dirección
```

### Modelo
- **PRIORIDADES**: código, nombre y horas objetivo de respuesta y de resolución.
- **TICKETS**: título, descripción, solicitante, área, prioridad (clave ajena a `PRIORIDADES`), estado, técnico, versión y las marcas de tiempo de creación, primera respuesta y resolución, en UTC. Las restricciones `CHECK` impiden combinaciones imposibles (por ejemplo, un ticket resuelto sin fecha de resolución, o una respuesta anterior a la creación).

### Paquete `pkg_tickets`

| Procedimiento | Qué hace |
|---|---|
| `crear` | Valida los datos y da de alta el ticket (`RETURNING id INTO`) |
| `iniciar` | *Abierto → En curso*: asigna el técnico y registra la primera respuesta |
| `resolver` | *→ Resuelto*. Si no había primera respuesta, la resolución cuenta como tal |
| `reabrir` | *Resuelto → En curso*, conservando la primera respuesta |
| `obtener` | Un ticket, en un `SYS_REFCURSOR` |
| `buscar` | Listado filtrado y paginado (`OFFSET … FETCH`), con el total en un parámetro `OUT` |
| `activos_entre` | Los tickets con actividad en un periodo, para el panel |

Cada cambio bloquea la fila con `SELECT … FOR UPDATE`, comprueba la versión y la incrementa. Los procedimientos no hacen `COMMIT`: la transacción la decide quien llama. Los errores de negocio se lanzan con `RAISE_APPLICATION_ERROR` y la aplicación los traduce:

| Código | Significado | HTTP |
|---|---|---|
| `ORA-20001` | El ticket no existe | 404 |
| `ORA-20002` | Cambio de estado no permitido | 409 |
| `ORA-20003` | Otra persona ha modificado el ticket (bloqueo optimista) | 409 |
| `ORA-20004` | Datos no válidos | 400 |

## 📁 Estructura de la Aplicación .NET
```text
src/SoporteSalud.Web/
├── Domain/          # Ticket, prioridades (SLA), estados, áreas, formulario de alta
├── Data/            # Llamadas a pkg_tickets con ODP.NET y traducción de errores ORA-200xx
├── Metrics/         # Cálculo de indicadores (clase pura) e informe CSV
├── Controllers/     # Vistas (panel y tickets) y API REST (Api/)
├── Presentation/    # Formato de fechas y cifras, filtro de errores, modelos de vista
├── Views/           # Vistas Razor
└── wwwroot/         # CSS y JavaScript de las gráficas
tests/SoporteSalud.Tests/   # Pruebas xUnit (sin base de datos)
```

## 🚀 Instalación y Ejecución

### Requisitos
- [SDK de .NET 10](https://dotnet.microsoft.com/download)
- Oracle: con [Docker Desktop](https://www.docker.com/products/docker-desktop/) (recomendado) o instalando [Oracle Database 23ai Free](https://www.oracle.com/database/free/)

### 1. Arrancar Oracle con el esquema instalado
```bash
docker compose up -d
docker compose logs -f oracle     # esperar a "DATABASE IS READY TO USE!" (la primera vez, unos minutos)
```
El contenedor crea el usuario `soporte` (contraseña `soporte`) en la base de datos `FREEPDB1` y ejecuta `database/instalar.sql`, que crea las tablas, el paquete, la vista y los 300 tickets de demostración.

<details>
<summary>Sin Docker (Oracle instalado en el equipo)</summary>

```bash
sqlplus system/<contraseña>@//localhost:1521/FREEPDB1 @database/00_crear_usuario.sql
sqlplus soporte/soporte@//localhost:1521/FREEPDB1 @database/instalar.sql
```
También se puede abrir `instalar.sql` en SQL Developer y ejecutarlo como script (F5). Con Oracle XE 21c la base de datos se llama `XEPDB1`: cámbialo también en `appsettings.json`.
</details>

### 2. Arrancar la aplicación
```bash
dotnet run --project src/SoporteSalud.Web
```
Aplicación disponible en `http://localhost:5080`.

| URL | Qué hay |
|---|---|
| http://localhost:5080 | Panel de indicadores |
| http://localhost:5080/tickets | Listado de tickets |
| http://localhost:5080/api/metrics | Indicadores del mes en JSON |
| http://localhost:5080/health | Estado de la conexión con Oracle y del paquete |

La cadena de conexión está en `src/SoporteSalud.Web/appsettings.json` (`ConnectionStrings:Oracle`). La zona horaria del panel, en `SoporteSalud:TimeZone` (por defecto `Europe/Madrid`).

### 3. Ejecutar las pruebas
```bash
dotnet test                                                                    # pruebas xUnit
sqlplus soporte/soporte@//localhost:1521/FREEPDB1 @database/pruebas_pkg_tickets.sql   # pruebas del paquete PL/SQL
```
Las pruebas de PL/SQL comprueban las transiciones de estado, las validaciones, el bloqueo optimista y la búsqueda, y lo deshacen todo al terminar con `ROLLBACK`.

## ☁️ Despliegue en Render
Render no tiene Oracle, así que la base de datos va en **Oracle Autonomous Database** (nivel gratuito *Always Free* de Oracle Cloud) y la aplicación, en Render con el `Dockerfile` del repositorio.

1. **Base de datos**: crear una Autonomous Database *Always Free*. En *Red*, añadir a la lista de acceso las IP de salida de Render (en el servicio de Render: *Connect → Outbound*) y poner *Autenticación mTLS* en *No necesaria* para conectar con TLS sin wallet.
2. **Esquema**: en *Database Actions → SQL*, conectado como `ADMIN`, crear el usuario (en Autonomous Database el tablespace es `DATA` y la contraseña debe ser robusta):
   ```sql
   CREATE USER soporte IDENTIFIED BY "<contraseña robusta>" DEFAULT TABLESPACE data QUOTA UNLIMITED ON data;
   GRANT CREATE SESSION, CREATE TABLE, CREATE VIEW, CREATE PROCEDURE TO soporte;
   ```
   Después, conectado como `soporte`, ejecutar como script (F5) los ficheros de `database/` del 01 al 05, en orden.
3. **Render**: *New → Web Service*, elegir este repositorio (Render detecta el `Dockerfile`) y añadir la variable de entorno `ConnectionStrings__Oracle` con la cadena TLS que da Oracle en *Conexión a base de datos* (perfil `_low`):
   ```text
   User Id=soporte;Password=<contraseña>;Data Source=(description=(retry_count=20)(retry_delay=3)(address=(protocol=tcps)(port=1521)(host=<host>))(connect_data=(service_name=<servicio>_low.adb.oraclecloud.com))(security=(ssl_server_dn_match=yes)))
   ```
   Como *Health Check Path*, `/health`.

> [!NOTE]
> En el plan gratuito, Render duerme el servicio tras 15 minutos sin visitas (la primera carga tarda), y Oracle para la base de datos Always Free tras 7 días sin uso: se vuelve a arrancar desde la consola de Oracle Cloud.

## 🔌 API REST

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/tickets?status=&priority=&q=&page=&size=` | Listado paginado con filtros |
| `GET` | `/api/tickets/{id}` | Un ticket |
| `POST` | `/api/tickets` | Alta → `201 Created` con cabecera `Location` |
| `POST` | `/api/tickets/{id}/start` | Pasar a *en curso*. Cuerpo: `{"assignee": "…", "version": 0}` (versión opcional) |
| `POST` | `/api/tickets/{id}/resolve?version=` | Resolver (versión opcional) |
| `POST` | `/api/tickets/{id}/reopen?version=` | Reabrir (versión opcional) |
| `GET` | `/api/metrics?month=AAAA-MM` | Indicadores del mes (por defecto, el actual) |
| `GET` | `/reports/monthly.csv?month=AAAA-MM` | Informe mensual en CSV |

```bash
curl -i -X POST http://localhost:5080/api/tickets \
     -H "Content-Type: application/json" \
     -d '{"title":"La receta no aparece en la farmacia","requester":"Dra. Paula Gil","category":"RECETA_ELECTRONICA","priority":"ALTA"}'
```

## 📐 Cálculo de los Indicadores
- **Primera respuesta**: de la creación hasta que un técnico se asigna el ticket.
- **Resolución**: de la creación a la resolución. Cuenta en el mes en que se resuelve, aunque se creara antes.
- **Cumplimiento de SLA**: porcentaje de tickets dentro del objetivo de su prioridad.
- **Media y mediana**: se muestran las dos, porque unos pocos tickets atascados disparan la media y la mediana refleja mejor el caso típico.
- Las horas son naturales (24×7). Las fechas se guardan en UTC y los días se agrupan en la zona horaria configurada, incluido el cambio de hora.

El cálculo está en [`MetricsCalculator`](src/SoporteSalud.Web/Metrics/MetricsCalculator.cs), una clase sin base de datos ni reloj del sistema: la hora llega de un `TimeProvider` inyectado, así que las pruebas usan un reloj fijo.

## 🗺️ Posibles Mejoras
- Historial de cambios de estado con un trigger o una tabla de auditoría.
- Pruebas del paquete con utPLSQL e integración continua con Oracle en un contenedor.
- Inicio de sesión con perfiles de técnico y de personal de la clínica.
- SLA en horario laboral (sin noches, fines de semana ni festivos), calculado en PL/SQL.

**Desarrollado por**: Estefanía Canales · **Fecha**: 02/12/2026
