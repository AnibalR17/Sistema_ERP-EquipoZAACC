namespace Sistema_ERP;

internal sealed class ErrorCampoValidacion(string campo, string mensaje) : ArgumentException(mensaje)
{
    internal string Campo { get; } = campo;

    internal static void Comprobar(string campo, Action validacion)
    {
        try { validacion(); }
        catch (ArgumentException ex) { throw new ErrorCampoValidacion(campo, ex.Message); }
    }
}
