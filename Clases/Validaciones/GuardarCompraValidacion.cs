using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal static class GuardarCompraValidacion
{
    internal static void Estado(string estado)
    {
        ValidacionDatos.Estado(estado, "BORRADOR", "Solo se pueden editar compras en BORRADOR.");
    }
    internal static void Version(int? id, byte[]? version)
    {
        if (id.HasValue) ConsultarCompraValidacion.Version(id.Value, version);
    }
    internal static (int Proveedor, int Tienda) Captura(bool lineaPendiente, int? proveedor, int? tienda)
    {
        if (lineaPendiente) throw new ArgumentException("Agrega o actualiza la línea en edición antes de guardar el borrador.");
        return Seleccion(proveedor, tienda);
    }

    private static (int Proveedor, int Tienda) Seleccion(int? proveedor, int? tienda)
    {
        if (!ValidacionDatos.IdValido(proveedor) || !ValidacionDatos.IdValido(tienda)) throw new ArgumentException("Selecciona proveedor y tienda.");
        return (proveedor!.Value, tienda!.Value);
    }

    internal static void Validar(int proveedor, int tienda, string factura, string observaciones, IReadOnlyCollection<LineaCompra> lineas)
    {
        Seleccion(proveedor, tienda);
        ValidacionDatos.Texto(factura.Trim(), 50, "Número de factura", true);
        ValidacionDatos.Texto(observaciones, 500, "Observaciones", false);
        ValidacionDatos.Lineas(lineas, l => l.Producto, l => l.Cantidad,
            "Agrega productos sin repetir y con cantidades enteras positivas.");
        decimal total = 0;
        foreach (var linea in lineas)
            total = ValidacionDatos.SumarImportes(total, AgregarLineaCompraValidacion.Subtotal(linea.Cantidad, linea.Costo));
    }
}
