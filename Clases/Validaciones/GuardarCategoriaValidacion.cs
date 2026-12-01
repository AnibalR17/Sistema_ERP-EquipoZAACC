namespace Sistema_ERP;

internal static class GuardarCategoriaValidacion
{
    internal static void NombreConsultable(string nombre) => ValidacionDatos.Nombre(nombre.Trim(), "Nombre de la categoría", maximo: 100);
    internal static void NombreDisponible(bool existe)
    {
        if (existe) throw new ErrorCampoValidacion("Nombre", "Ya existe una categoría con ese nombre, posiblemente inactiva.");
    }
    internal static void Validar(string nombre, string? descripcion, int? id = null)
    {
        NombreConsultable(nombre);
        Descripcion(descripcion);
        if (id.HasValue) ValidacionDatos.IdPositivo(id.Value, "idCategoria");
    }

    internal static void Captura(string nombre, string descripcion)
    {
        ErrorCampoValidacion.Comprobar("Nombre", () => NombreConsultable(nombre));
        Descripcion(descripcion);
    }

    private static void Descripcion(string? descripcion) => ValidacionDatos.Texto(descripcion?.Trim(), 300, "La descripción", false);
}
