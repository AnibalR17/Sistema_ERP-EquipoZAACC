namespace Sistema_ERP;

internal static class BuscarContenidoValidacion
{
    internal static void Validar(string texto, int? tienda)
    {
        ValidacionDatos.Longitud(texto, 150, "La búsqueda");
        if (tienda is <= 0) throw new ArgumentException("Selecciona una tienda válida.");
    }

    internal static void Detalle(int id)
    {
        if (!ValidacionDatos.IdValido(id)) throw new ArgumentException("Selecciona un registro para ver su detalle.");
    }
}
