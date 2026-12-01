namespace Sistema_ERP;

internal static class CrearApartadoValidacion
{
    internal static (int Tienda, int Cliente) Seleccion(int? tienda, int? cliente)
    {
        if (!ValidacionDatos.IdValido(tienda)) throw new ErrorCampoValidacion("Tienda", "Selecciona una tienda.");
        if (!ValidacionDatos.IdValido(cliente)) throw new ErrorCampoValidacion("Cliente", "Selecciona un cliente existente y activo. Puedes usar Buscar cliente.");
        return (tienda!.Value, cliente!.Value);
    }

    internal static void Validar(int cliente, IReadOnlyCollection<LineaVenta> lineas)
    {
        if (!ValidacionDatos.IdValido(cliente)) throw new ArgumentException("Selecciona un cliente existente y activo para crear el apartado.");
        Lineas(lineas);
    }

    internal static void Lineas(IReadOnlyCollection<LineaVenta> lineas)
    {
        ValidacionDatos.Lineas(lineas, l => l.Producto, l => l.Cantidad, "Agrega productos sin repetir y con cantidades positivas.");
        foreach (var linea in lineas)
        {
            RegistrarImporteValidacion.Validar(linea.Precio);
            CalcularIsvValidacion.Validar(linea.TasaIsv);
        }
    }
}
