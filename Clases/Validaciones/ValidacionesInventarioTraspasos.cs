using System.Data;

namespace Sistema_ERP;
internal static class ConsultarInventarioValidacion
{
    internal static int Tienda(int? tienda) => tienda ?? throw new ArgumentException("Registra una tienda antes de consultar inventario.");
    internal static void Fechas(DateTime desde, DateTime hasta)
    {
        ConsultarHistorialValidacion.Fechas(desde, hasta);
    }
}

internal static class ConsultarTraspasoValidacion
{
    internal static DataRowView Seleccion(DataRowView? fila) => fila ?? throw new InvalidOperationException("Seleccione una solicitud.");
}

internal static class GuardarMinimoInventarioValidacion
{
    internal static void VersionActual(byte[]? actual, byte[]? version)
    {
        if (!ValidacionDatos.MismaVersion(actual, version))
            throw new InvalidOperationException("El inventario cambió. Actualiza la pantalla antes de guardar.");
    }
    internal static void Validar(int tienda, int producto, int minimo)
    {
        if (!ValidacionDatos.IdValido(tienda) || !ValidacionDatos.IdValido(producto) || minimo < 0) throw new ArgumentException("Selecciona tienda y producto e indica un mínimo no negativo.");
    }
}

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
    internal static LineaTraspaso[] Captura(DataTable datos, DataTable productos)
    {
        var lineas = new List<LineaTraspaso>();
        int numero = 0;
        foreach (DataRow fila in datos.Rows)
        {
            if (fila.RowState == DataRowState.Deleted || FilaVacia(fila)) continue;
            numero++;
            if (fila["id_producto"] is not int producto || producto <= 0)
                throw new ArgumentException($"Fila {numero}: selecciona un producto.");
            if (fila["cantidad"] is not int cantidad || cantidad <= 0)
                throw new ArgumentException($"Fila {numero}: la cantidad debe ser un número entero mayor que cero.");
            if (fila["precio_referencia"] is not decimal precio)
                throw new ArgumentException($"Fila {numero}: indica un precio de referencia numérico, igual o mayor que cero.");
            ValidacionDatos.Importe(precio, $"El precio de referencia de la fila {numero}", permitirCero: true);
            var disponible = productos.AsEnumerable().FirstOrDefault(p => p.Field<int>("id_producto") == producto);
            Disponibilidad(cantidad, disponible?.Field<int?>("disponible") ?? 0,
                Convert.ToString(disponible?["nombre"]) ?? $"producto de la fila {numero}");
            lineas.Add(new(producto, cantidad, precio));
        }
        return lineas.ToArray();
    }

    internal static void Disponibilidad(int cantidad, int disponible, string producto)
    {
        if (disponible <= 0)
            throw new ArgumentException($"No hay existencias disponibles de «{producto}» en la tienda de origen.");
        if (cantidad > disponible)
            throw new ArgumentException($"La cantidad de «{producto}» supera las existencias disponibles en origen ({disponible} unidades).");
    }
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

internal static class ResolverTraspasoValidacion
{
    internal static void Validar(int id, byte[]? version, string estado, string motivo)
    {
        GuardarTraspasoValidacion.Edicion(id, version);
        if (estado is not ("CANCELADO" or "APROBADO" or "RECHAZADO" or "EN_TRANSITO" or "RECIBIDO")) throw new ArgumentException("Estado inválido.");
        RegistrarMotivoValidacion.Validar(motivo, obligatorio: estado is "CANCELADO" or "RECHAZADO");
    }

    internal static void Transicion(string anterior, string siguiente)
    {
        bool permitido = siguiente switch
        {
            "EN_TRANSITO" => anterior == "APROBADO",
            "RECIBIDO" => anterior == "EN_TRANSITO",
            "CANCELADO" => anterior is "PENDIENTE" or "APROBADO",
            _ => anterior == "PENDIENTE"
        };
        if (!permitido) throw new InvalidOperationException("El estado actual no permite esta operación.");
    }

    internal static void Pendiente(string estado)
    {
        ValidacionDatos.Estado(estado, "PENDIENTE", "Solo se pueden modificar solicitudes pendientes.");
    }
}
