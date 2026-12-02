using System.Text.RegularExpressions;
using SoporteSalud.Web.Domain;

namespace SoporteSalud.Web.Data;

/// <summary>
/// Traduce los errores de negocio de pkg_tickets (RAISE_APPLICATION_ERROR) a excepciones de la aplicación.
/// Oracle los devuelve con el número en positivo (20001) y un mensaje como
/// "ORA-20001: No existe el ticket #5" seguido de la pila de llamadas (ORA-06512: at ...).
/// </summary>
public static partial class OracleErrors
{
    public const int NotFound = 20001;
    public const int InvalidTransition = 20002;
    public const int ConcurrentChange = 20003;
    public const int InvalidData = 20004;

    /// <returns>La excepción de la aplicación, o null si no es un error de negocio.</returns>
    public static Exception? Translate(int number, string message) => number switch
    {
        NotFound => new TicketNotFoundException(UserMessage(message)),
        InvalidTransition or ConcurrentChange => new TicketConflictException(UserMessage(message)),
        InvalidData => new InvalidTicketDataException(UserMessage(message)),
        _ => null
    };

    /// <summary>Se queda con el texto escrito en RAISE_APPLICATION_ERROR, sin el código ni la pila.</summary>
    public static string UserMessage(string message)
    {
        var match = FirstOraLine().Match(message);
        return match.Success ? match.Groups[1].Value.Trim() : message.Trim();
    }

    [GeneratedRegex(@"ORA-\d{5}: ([^\r\n]*)")]
    private static partial Regex FirstOraLine();
}
