namespace Sistema_ERP;

internal static class ExportarReciboValidacion
{
    internal static void Validar(string contenido)
    {
        ValidacionDatos.Obligatorio(contenido, "El contenido del recibo");
    }
}
