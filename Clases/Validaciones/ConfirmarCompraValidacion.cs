namespace Sistema_ERP;

internal static class ConfirmarCompraValidacion
{
    internal static void Estado(string estado)
    {
        ValidacionDatos.Estado(estado, "BORRADOR", "Solo se puede confirmar una compra en BORRADOR.");
    }
}
