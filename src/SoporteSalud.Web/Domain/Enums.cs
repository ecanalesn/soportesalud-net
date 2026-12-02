namespace SoporteSalud.Web.Domain;

// Los nombres de los valores son los mismos códigos que guarda la base de datos y que usa la API
// (por ejemplo, "EN_CURSO"): así no hace falta traducirlos en ningún sitio.

/// <summary>Área de la incidencia: los sistemas y equipos que usa el personal de una red de clínicas.</summary>
public enum Category
{
    HISTORIA_CLINICA,
    CITA_PREVIA,
    RECETA_ELECTRONICA,
    EQUIPOS_MEDICOS,
    PUESTOS_TRABAJO,
    ACCESOS,
    OTROS
}

/// <summary>Prioridad del ticket. Cada una tiene sus objetivos de servicio (SLA).</summary>
public enum Priority
{
    CRITICA,
    ALTA,
    MEDIA,
    BAJA
}

/// <summary>Estado del ticket: ABIERTO → EN_CURSO → RESUELTO (y RESUELTO → EN_CURSO al reabrir).</summary>
public enum Status
{
    ABIERTO,
    EN_CURSO,
    RESUELTO
}

public static class CategoryExtensions
{
    public static string Label(this Category category) => category switch
    {
        Category.HISTORIA_CLINICA => "Historia clínica electrónica",
        Category.CITA_PREVIA => "Agenda y cita previa",
        Category.RECETA_ELECTRONICA => "Receta electrónica",
        Category.EQUIPOS_MEDICOS => "Equipos médicos y pruebas diagnósticas",
        Category.PUESTOS_TRABAJO => "Ordenadores, impresoras y red",
        Category.ACCESOS => "Accesos y certificados digitales",
        _ => "Otros"
    };

    /// <summary>Nombre corto para las gráficas y el listado.</summary>
    public static string ShortLabel(this Category category) => category switch
    {
        Category.HISTORIA_CLINICA => "Historia clínica",
        Category.CITA_PREVIA => "Citas",
        Category.RECETA_ELECTRONICA => "Recetas",
        Category.EQUIPOS_MEDICOS => "Equipos médicos",
        Category.PUESTOS_TRABAJO => "Puestos y red",
        Category.ACCESOS => "Accesos",
        _ => "Otros"
    };
}

public static class PriorityExtensions
{
    public static string Label(this Priority priority) => priority switch
    {
        Priority.CRITICA => "Crítica",
        Priority.ALTA => "Alta",
        Priority.MEDIA => "Media",
        _ => "Baja"
    };

    /// <summary>Clase de color de Bootstrap para la etiqueta.</summary>
    public static string Badge(this Priority priority) => priority switch
    {
        Priority.CRITICA => "danger",
        Priority.ALTA => "warning",
        Priority.MEDIA => "primary",
        _ => "secondary"
    };

    // Los mismos valores que la tabla PRIORIDADES de la base de datos (database/01_tablas.sql)

    /// <summary>Tiempo máximo hasta la primera respuesta (paso a "en curso").</summary>
    public static TimeSpan ResponseTarget(this Priority priority) => priority switch
    {
        Priority.CRITICA => TimeSpan.FromHours(1),
        Priority.ALTA => TimeSpan.FromHours(4),
        Priority.MEDIA => TimeSpan.FromHours(8),
        _ => TimeSpan.FromHours(24)
    };

    /// <summary>Tiempo máximo hasta la resolución.</summary>
    public static TimeSpan ResolutionTarget(this Priority priority) => priority switch
    {
        Priority.CRITICA => TimeSpan.FromHours(4),
        Priority.ALTA => TimeSpan.FromHours(24),
        Priority.MEDIA => TimeSpan.FromHours(72),
        _ => TimeSpan.FromHours(120)
    };
}

public static class StatusExtensions
{
    public static string Label(this Status status) => status switch
    {
        Status.ABIERTO => "Abierto",
        Status.EN_CURSO => "En curso",
        _ => "Resuelto"
    };

    public static string Badge(this Status status) => status switch
    {
        Status.ABIERTO => "secondary",
        Status.EN_CURSO => "info",
        _ => "success"
    };
}
