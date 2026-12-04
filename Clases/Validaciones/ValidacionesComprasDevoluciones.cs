using Sistema_ERP.Clases;
using System.Data;
using System.Globalization;

namespace Sistema_ERP;
internal static class AgregarLineaCompraValidacion
{
    internal static decimal Costo(string texto)
    {
        if (!ImporteMonetario.TryParse(texto, out decimal costo))
            throw new ArgumentException("Indica un costo positivo como 12.50 o 12,50, con hasta dos decimales, sin moneda ni separadores de miles.");
        ValidacionDatos.Importe(costo);
        return costo;
    }

    internal static decimal Subtotal(int cantidad, decimal costo)
    {
        if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser un entero positivo.");
        ValidacionDatos.Importe(costo);
        return ValidacionDatos.SumarImportes(0, cantidad * costo);
    }

    internal static (DataRowView Producto, int Cantidad, decimal Costo) Validar(DataRowView? producto, string unidades, string precio,
        DataTable carrito, DataRow? seleccionada, bool actualizar)
    {
        if (producto is null) throw new ArgumentException("Selecciona un producto activo.");
        if (!int.TryParse(unidades.Trim(), NumberStyles.None, CultureInfo.CurrentCulture, out int cantidad))
            throw new ArgumentException("La cantidad debe ser un entero positivo.");
        decimal costo = Costo(precio), subtotal = Subtotal(cantidad, costo);
        if (actualizar && seleccionada is null) throw new ArgumentException("Selecciona una línea para actualizarla.");
        int id = (int)producto["id_producto"];
        if (carrito.AsEnumerable().Any(f => f != seleccionada && f.Field<int>("id_producto") == id))
            throw new ArgumentException("El producto ya está en el detalle. Selecciona su línea y pulsa Actualizar línea.");
        decimal total = subtotal;
        foreach (var fila in carrito.AsEnumerable().Where(f => f != seleccionada))
            total = ValidacionDatos.SumarImportes(total, fila.Field<decimal>("Subtotal"));
        return (producto, cantidad, costo);
    }
}

internal static class AnularCompraValidacion
{
    internal static void Estado(string estado)
    {
        if (estado is not ("BORRADOR" or "CONFIRMADA")) throw new InvalidOperationException("La compra ya está anulada.");
    }
    internal static void Motivo(string motivo)
    {
        RegistrarMotivoValidacion.Validar(motivo);
    }
}

internal static class AnularDevolucionValidacion
{
    internal static void Estado(string? estado)
    {
        if (estado == "ANULADA") throw new InvalidOperationException("La devolución ya está anulada.");
    }
}

internal static class ConsultarCompraValidacion
{
    internal static void Existe(int filas)
    {
        if (filas != 1) throw new InvalidOperationException("La compra ya no existe. Recarga el listado.");
    }

    internal static void VersionActual(bool existe, byte[]? actual, byte[] esperada)
    {
        if (!existe || actual is null || !ValidacionDatos.MismaVersion(actual, esperada))
            throw new InvalidOperationException("La compra cambió en otra ventana. Recárgala antes de guardar o cambiar su estado.");
    }
    internal static void Seleccion(int id)
    {
        if (!ValidacionDatos.IdValido(id)) throw new ArgumentException("Selecciona una compra.");
    }

    internal static void Version(int id, byte[]? version)
    {
        Seleccion(id);
        if (version is not { Length: 32 }) throw new ArgumentException("Selecciona una compra y recárgala antes de operar.");
    }
}

internal static class ConsultarDevolucionValidacion
{
    internal static void Existe(int filas)
    {
        if (filas != 1) throw new InvalidOperationException("La devolución ya no existe.");
    }

    internal static DataRow VersionActual(DataTable datos, byte[] version)
    {
        if (datos.Rows.Count != 1 || !ValidacionDatos.MismaVersion((byte[])datos.Rows[0]["version_fila"], version))
            throw new InvalidOperationException("La devolución cambió. Actualiza la lista antes de continuar.");
        return datos.Rows[0];
    }
}

internal static class GuardarCompraValidacion
{
    internal static void Confirmar(string estado)
    {
        ValidacionDatos.Estado(estado, "BORRADOR", "Solo se puede confirmar una compra en BORRADOR.");
    }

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

internal static class GuardarDevolucionValidacion
{
    internal static void Borrador(string? estado)
    {
        ValidacionDatos.Estado(estado, "BORRADOR", "Solo se confirma una devolución en borrador.");
    }

    internal static void VentaConfirmada(bool confirmada)
    {
        if (!confirmada) throw new InvalidOperationException("Selecciona una venta confirmada.");
    }

    internal static void Editable(string? estado, int original, int venta)
    {
        Borrador(estado);
        if (original != venta) throw new InvalidOperationException("Solo puedes editar el borrador y no puedes cambiar su factura.");
    }
    internal static ArgumentException ErrorCantidad() => new("La cantidad a devolver debe ser un número entero.");
    internal static bool CantidadValida(string? texto) => int.TryParse(texto, out int n) && n >= 0;

    internal static void EdicionTerminada(bool edicionTerminada)
    {
        if (!edicionTerminada) throw new ArgumentException("Corrige la cantidad a devolver antes de guardar.");
    }

    internal static (int Venta, LineaDevolucion[] Lineas) Captura(int? venta, DataTable lineas)
    {
        if (!ValidacionDatos.IdValido(venta)) throw new ArgumentException("Selecciona una factura confirmada.");
        var seleccionadas = new List<LineaDevolucion>();
        foreach (DataRow linea in lineas.Rows)
        {
            if (linea.RowState == DataRowState.Deleted) continue;
            if (linea["Devolver"] is not int cantidad) throw ErrorCantidad();
            if (linea["Disponible"] is not int disponible)
                throw new ArgumentException("No se pudo comprobar la cantidad disponible. Actualiza la factura antes de continuar.");
            if (cantidad < 0 || cantidad > disponible)
                throw new ArgumentException("La cantidad a devolver debe estar entre cero y la cantidad disponible.");
            if (cantidad > 0)
            {
                if (linea["Id"] is not int id || id <= 0 || linea["Reintegrar"] is not bool reintegrar)
                    throw new ArgumentException("Revisa el producto y si se debe reintegrar al inventario antes de guardar.");
                seleccionadas.Add(new(id, cantidad, reintegrar));
            }
        }
        return (venta!.Value, seleccionadas.ToArray());
    }

    internal static void Validar(IReadOnlyCollection<LineaDevolucion> lineas)
    {
        ValidacionDatos.Lineas(lineas, l => l.DetalleVenta, l => l.Cantidad,
            "Selecciona al menos un producto y una cantidad positiva a devolver, sin repetir líneas.");
    }
}

internal static class ReembolsarDevolucionValidacion
{
    internal static void Estado(string? estado)
    {
        ValidacionDatos.Estado(estado, "CONFIRMADA", "Primero confirma la devolución.");
    }

    internal static void Pendiente(decimal pendiente)
    {
        if (pendiente <= 0) throw new InvalidOperationException("La devolución ya está reembolsada.");
    }

    internal static void Aplicado(decimal pendiente)
    {
        if (pendiente > 0) throw new InvalidOperationException("Los pagos de la venta no tienen suficiente saldo reembolsable.");
    }
}
