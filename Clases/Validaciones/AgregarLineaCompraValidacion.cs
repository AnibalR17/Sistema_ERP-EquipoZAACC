using System.Data;
using System.Globalization;

namespace Sistema_ERP;

internal static class AgregarLineaCompraValidacion
{
    internal static decimal Costo(string texto)
    {
        if (!ImporteMonetario.TryParse(texto, out decimal costo))
            throw new ArgumentException("Indica un costo positivo como 12.50 o 12,50, con hasta dos decimales, sin moneda ni separadores de miles.");
        RegistrarImporteValidacion.Validar(costo);
        return costo;
    }

    internal static decimal Subtotal(int cantidad, decimal costo)
    {
        if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser un entero positivo.");
        RegistrarImporteValidacion.Validar(costo);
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
