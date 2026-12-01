using System.Data;

namespace Sistema_ERP;

internal static class AgregarProductoApartadoValidacion
{
    internal static (DataRowView Producto, int Unidades) Validar(DataRowView? producto, int cantidad, int existentes)
    {
        if (producto is null) throw new ArgumentException("Selecciona un producto.");
        int unidades = AgregarProductoVentaValidacion.Cantidad(cantidad, existentes, (int)producto["Disponible"]);
        return (producto, unidades);
    }
}
