using System.Data;

namespace Sistema_ERP;

internal static class GuardarTraspasoValidacion
{
    internal static void Edicion(int id, byte[]? version)
    {
        ValidacionDatos.IdPositivo(id);
        ArgumentNullException.ThrowIfNull(version);
    }

    internal static void UsuarioActivo(bool activo)
    {
        if (!activo) throw new ArgumentException("Seleccione un usuario activo.");
    }
    internal static bool FilaVacia(DataRow fila) => fila.Table.Columns.Cast<DataColumn>().All(c => fila.IsNull(c) || fila[c] is string texto && string.IsNullOrWhiteSpace(texto));
    internal static void Validar(int origen, int destino, string observaciones, IReadOnlyCollection<LineaTraspaso> lineas)
    {
        if (!ValidacionDatos.IdValido(origen) || !ValidacionDatos.IdValido(destino) || origen == destino)
            throw new ArgumentException("Seleccione dos tiendas distintas.");
        ValidacionDatos.Texto(observaciones, 500, "Observaciones", false);
        ValidacionDatos.Lineas(lineas, l => l.Producto, l => l.Cantidad,
            "Agregue productos sin repetir, con cantidades enteras positivas.");
        foreach (var linea in lineas) ValidacionDatos.Importe(linea.Precio, "El precio de referencia", permitirCero: true);
    }
}
