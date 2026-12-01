using Sistema_ERP.Clases;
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

internal static class AgregarProductoVentaValidacion
{
    internal static int Edicion(string? texto, int disponible)
    {
        if (!int.TryParse(texto, out int cantidad)) throw new ArgumentException("Escribe una cantidad entera mayor que cero.");
        return Cantidad(cantidad, 0, disponible);
    }

    internal static int Cantidad(int unidades, int existentes, int disponible)
    {
        if (unidades <= 0 || existentes < 0) throw new ArgumentException("La cantidad debe ser positiva y las unidades existentes no pueden ser negativas.");
        long total = (long)unidades + existentes;
        if (total > disponible) throw new ArgumentException("La cantidad supera la existencia disponible.");
        return (int)total;
    }
}

internal static class AsignarRtnVentaValidacion
{

    internal static string? Normalizar(string? rtn)
    {
        string valor = new((rtn ?? "").Where(c => c != '-' && !char.IsWhiteSpace(c)).ToArray());
        if (valor.Length == 0) return null;
        ValidacionDatos.NoSoloCeros(valor, "RTN");
        if (valor.Length != 14 || valor.Any(c => c is < '0' or > '9'))
            throw new ArgumentException("El RTN es opcional. Si lo ingresas, debe contener 14 dígitos; se permiten espacios y guiones.");
        return valor;
    }
}

internal static class CalcularIsvValidacion
{
    internal static void Validar(decimal tasa)
    {
        if (tasa is not (0m or 15m or 18m)) throw new ArgumentException("Selecciona ISV 15 %, 18 % o exento.");
    }
}

internal static class ConsultarApartadoValidacion
{
    internal static void Existe(int filas)
    {
        if (filas != 1) throw new InvalidOperationException("El apartado ya no existe.");
    }

    internal static DataRow VersionActual(DataTable datos, byte[] version, bool activo)
    {
        if (datos.Rows.Count != 1 || !ValidacionDatos.MismaVersion((byte[])datos.Rows[0]["version_fila"], version))
            throw new InvalidOperationException("El apartado cambió. Actualiza la lista antes de continuar.");
        var fila = datos.Rows[0];
        if (activo) ValidacionDatos.Estado(Convert.ToString(fila["estado"]), "ACTIVO", "El apartado ya no está activo.");
        return fila;
    }
}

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
            ValidacionDatos.Importe(linea.Precio);
            CalcularIsvValidacion.Validar(linea.TasaIsv);
        }
    }
}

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
        ValidacionDatos.Importe(total);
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

internal static class EntregarApartadoValidacion
{
    internal static void Captura(int metodo, decimal monto, decimal saldo, bool efectivo, string referencia, decimal recibido)
    {
        if (saldo > 0)
        {
            RegistrarAbonoApartadoValidacion.Validar(metodo, monto, saldo, efectivo, referencia);
            Importe(efectivo, recibido, saldo);
        }
    }

    internal static void Importe(bool efectivo, decimal recibido, decimal saldo)
    {
        if (efectivo)
        {
            EmitirVentaValidacion.Total(saldo, true, recibido);
        }
    }
}

internal static class ReembolsarApartadoValidacion
{
    internal static void Estado(string? estado)
    {
        if (estado is not ("CANCELADO" or "VENCIDO")) throw new InvalidOperationException("Primero cancela el apartado o márcalo como vencido.");
    }

    internal static void Total(decimal total)
    {
        if (total == 0) throw new InvalidOperationException("No hay abonos pendientes de reembolso.");
    }
}

internal static class RegistrarAbonoApartadoValidacion
{
    internal static void Validar(int metodo, decimal monto, decimal saldo, bool efectivo, string referencia)
    {
        if (!ValidacionDatos.IdValido(metodo)) throw new ErrorCampoValidacion("Monto", "Selecciona método de pago y un monto positivo.");
        ErrorCampoValidacion.Comprobar("Monto", () => ValidacionDatos.Importe(monto));
        if (saldo > 0) ErrorCampoValidacion.Comprobar("Referencia", () => RegistrarPagoValidacion.Validar(efectivo, referencia));
    }
}

internal static class RegistrarPagoValidacion
{
    internal static void LongitudReferencia(string referencia)
    {
        ValidacionDatos.Longitud(referencia, 100, "La referencia");
    }

    internal static void ReferenciaObligatoria(bool efectivo, string referencia)
    {
        if (!efectivo) ValidacionDatos.Obligatorio(referencia, "La referencia del pago");
    }

    internal static void MetodoActivo(bool activo)
    {
        if (!activo) throw new ArgumentException("Selecciona un método de pago activo.");
    }

    internal static void ReferenciaManual(string referencia)
    {
        LongitudReferencia(referencia);
        ReferenciaObligatoria(false, referencia);
        ValidacionDatos.NoSoloCeros(referencia, "Referencia del pago");
    }

    internal static void Validar(bool efectivo, string referencia)
    {
        if (efectivo) LongitudReferencia(referencia);
        else ReferenciaManual(referencia);
    }
}
