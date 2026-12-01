namespace Sistema_ERP;

internal static class ConfirmarDevolucionValidacion
{
    internal static void Estado(string? estado)
    {
        ValidacionDatos.Estado(estado, "BORRADOR", "Solo se confirma una devolución en borrador.");
    }
}
