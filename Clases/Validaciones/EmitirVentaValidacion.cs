using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal static class EmitirVentaValidacion
{
    internal static void PrecioActual(object? precio, decimal esperado)
    {
        if (precio is null || precio == DBNull.Value) throw new InvalidOperationException("Un producto no está activo o no tiene existencias suficientes. Recarga el catálogo.");
        if (Convert.ToDecimal(precio) != esperado) throw new InvalidOperationException("El precio de un producto cambió. Actualiza los catálogos y vuelve a agregar los productos.");
    }
    internal static (int Tienda, int Cliente, int Metodo) Captura(int? tienda, int? cliente, int? metodo, int productos)
    {
        if (!ValidacionDatos.IdValido(tienda) || !ValidacionDatos.IdValido(cliente) || !ValidacionDatos.IdValido(metodo) || productos <= 0)
            throw new ArgumentException("Selecciona tienda, cliente, pago y agrega productos.");
        return (tienda!.Value, cliente!.Value, metodo!.Value);
    }

    internal static void Total(decimal total, bool efectivo, decimal recibido)
    {
        RegistrarImporteValidacion.Validar(total);
        if (efectivo)
        {
            ValidacionDatos.Importe(recibido, "El monto recibido", permitirCero: true);
            if (recibido < total) throw new ArgumentException("El monto recibido es insuficiente.");
        }
    }
    internal static void Validar(int tienda, int cliente, int metodo, decimal recibido, string referencia, string observaciones, IReadOnlyCollection<LineaVenta> lineas)
    {
        Captura(tienda, cliente, metodo, lineas.Count);
        CrearApartadoValidacion.Lineas(lineas);
        RegistrarPagoValidacion.LongitudReferencia(referencia);
        ValidacionDatos.Texto(observaciones, 500, "Observaciones", false);
        ValidacionDatos.Importe(recibido, "El monto recibido", permitirCero: true);
    }
}
