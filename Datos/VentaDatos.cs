using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal sealed record LineaVenta(int Producto, int Cantidad, decimal Precio)
{
    public decimal TasaIsv { get; init; } = 15m;
}
internal sealed record FacturaEmitida(int Id, string Numero, decimal Total, decimal Cambio);

internal static class VentaDatos
{
    internal static DataTable Historial(DateTime? desde = null, DateTime? hasta = null)
    {
        var rango = new RangoFechas(desde, hasta);
        using var cn = Conexion.AbrirConexion(); AutorizacionDatos.Exigir(cn, Modulos.ventas);
        using var cmd = Procedimientos.Crear("dbo.usp_Venta_Historial", cn);
        cmd.Parameters.Add("@desde", SqlDbType.DateTime2).Value = (object?)rango.Desde ?? DBNull.Value;
        cmd.Parameters.Add("@hasta", SqlDbType.DateTime2).Value = (object?)rango.HastaExclusivo ?? DBNull.Value;
        using var adaptador = new SqlDataAdapter(cmd);
        var datos = new DataTable(); adaptador.Fill(datos); return datos;
    }

    internal static string? NormalizarRtn(string? rtn)
    { return AsignarRtnVentaValidacion.Normalizar(rtn); }

    internal static string RtnSugerido(object? documento)
    {
        try { return NormalizarRtn(Convert.ToString(documento)) ?? ""; }
        catch (ArgumentException) { return ""; }
    }

    internal static string Comprobante(int id)
    {
        using var cn = Conexion.AbrirConexion();
        AutorizacionDatos.ExigirAlguno(cn, Modulos.ventas, Modulos.apartados);
        using var cmd = Procedimientos.Crear("dbo.usp_Venta_Comprobante", cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
        using var adapter = new SqlDataAdapter(cmd);
        var datos = new DataSet(); adapter.Fill(datos);
        if (datos.Tables[0].Rows.Count == 0) throw new InvalidOperationException("No se encontró la factura y su pago.");
        var h = datos.Tables[0].Rows[0];
        var texto = new System.Text.StringBuilder($"FACTURA {h["numero"]}\nFecha UTC: {h["fecha"]:dd/MM/yyyy HH:mm}\nEstado: {h["estado"]}\nTienda: {h["tienda"]}\nCliente: {h["cliente"]}\n");
        if (h["rtn_cliente"] != DBNull.Value) texto.AppendLine("RTN: " + h["rtn_cliente"]);
        texto.AppendLine("CAI: " + (h["cai"] == DBNull.Value ? "Sin configurar" : h["cai"]));
        texto.AppendLine($"Usuario: {h["nombre_usuario"]}\n");
        decimal subtotal = 0, isv15 = 0, isv18 = 0, exento = 0, cambio = 0;
        foreach (DataRow d in datos.Tables[1].Rows)
        {
            texto.AppendLine($"{d["cantidad"]} x {d["nombre_producto"]}  L {d["precio_unitario"]:N2} · ISV {d["tasa_isv"]:0.##}% = L {d["total_linea"]:N2}");
            subtotal += (decimal)d["subtotal"];
            if ((decimal)d["tasa_isv"] == 15) isv15 += (decimal)d["isv"];
            else if ((decimal)d["tasa_isv"] == 18) isv18 += (decimal)d["isv"];
            else exento += (decimal)d["subtotal"];
        }
        texto.AppendLine($"\nSubtotal: L {subtotal:N2}\nExento: L {exento:N2}\nISV 15%: L {isv15:N2}\nISV 18%: L {isv18:N2}\nTotal: L {subtotal+isv15+isv18:N2}");
        foreach (DataRow p in datos.Tables[0].Rows)
        {
            texto.AppendLine($"Pago: {p["metodo"]} L {p["monto"]:N2} / Referencia: {p["referencia"]}");
            if (p["monto_recibido"] != DBNull.Value) cambio += (decimal)p["monto_recibido"] - (decimal)p["monto"];
        }
        texto.AppendLine($"Cambio: L {cambio:N2}\n{h["observaciones"]}");
        return texto.ToString().Replace("\r\n", "\n");
    }

    internal static DataTable Consultar(string procedimiento, int? tienda = null, string modulo = Modulos.ventas)
    {
        using var cn = Conexion.AbrirConexion();
        AutorizacionDatos.Exigir(cn, modulo);
        using var cmd = Procedimientos.Crear(procedimiento, cn);
        if (tienda.HasValue) cmd.Parameters.Add("@tienda", SqlDbType.Int).Value = tienda.Value;
        using var adapter = new SqlDataAdapter(cmd);
        var tabla = new DataTable(); adapter.Fill(tabla); return tabla;
    }

    internal static DataTable Productos(int tienda, string modulo = Modulos.ventas) => Consultar("dbo.usp_Venta_Productos", tienda, modulo);

    internal static FacturaEmitida Emitir(int tienda, int cliente, int metodo, decimal recibido,
        string referencia, string observaciones, IReadOnlyCollection<LineaVenta> lineas, string? rtn = null)
    {
        rtn = NormalizarRtn(rtn);
        EmitirVentaValidacion.Validar(tienda, cliente, metodo, recibido, referencia, observaciones, lineas);
        using var cn = Conexion.AbrirConexion();
        using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = AutorizacionDatos.Exigir(cn, Modulos.ventas, gestionar: true, transaccion: tx);
        using var preparar = Procedimientos.Crear("dbo.usp_Venta_Emitir", cn, tx);
        preparar.Parameters.AddWithValue("@usuario", usuario);
        preparar.Parameters.AddWithValue("@tienda", tienda);
        preparar.Parameters.AddWithValue("@cliente", cliente);
        preparar.Parameters.AddWithValue("@metodo", metodo);
        bool efectivo = string.Equals(Convert.ToString(preparar.ExecuteScalar()), "EFECTIVO", StringComparison.OrdinalIgnoreCase);
        RegistrarPagoValidacion.Validar(efectivo, referencia);
        referencia = FlujoVentaDatos.ReferenciaPago(efectivo, referencia);
        string numero = "V-" + Guid.NewGuid().ToString("N");
        using var cabecera = Procedimientos.Crear("dbo.usp_Venta_Emitir_2", cn, tx);
        cabecera.Parameters.AddWithValue("@numero", numero);
        cabecera.Parameters.AddWithValue("@tienda", tienda);
        cabecera.Parameters.AddWithValue("@cliente", cliente);
        cabecera.Parameters.Add("@rtn", SqlDbType.VarChar, 30).Value = (object?)rtn ?? DBNull.Value;
        cabecera.Parameters.AddWithValue("@usuario", usuario);
        cabecera.Parameters.AddWithValue("@texto", observaciones.Trim());
        int id = Convert.ToInt32(cabecera.ExecuteScalar());
        decimal total = 0;
        foreach (var linea in lineas.OrderBy(l => l.Producto))
        {
            using var producto = Procedimientos.Crear("dbo.usp_Venta_Emitir_3", cn, tx);
            producto.Parameters.AddWithValue("@producto", linea.Producto);
            producto.Parameters.AddWithValue("@tienda", tienda);
            producto.Parameters.AddWithValue("@cantidad", linea.Cantidad);
            object? precio = producto.ExecuteScalar();
            EmitirVentaValidacion.PrecioActual(precio, linea.Precio);
            decimal subtotalLinea = Convert.ToDecimal(precio) * linea.Cantidad;
            total = checked(total + subtotalLinea + ImpuestosVenta.Isv(subtotalLinea, linea.TasaIsv));
            using var detalle = Procedimientos.Crear("dbo.usp_Venta_Emitir_4", cn, tx);
            detalle.Parameters.AddWithValue("@venta", id);
            detalle.Parameters.AddWithValue("@producto", linea.Producto);
            detalle.Parameters.AddWithValue("@cantidad", linea.Cantidad);
            detalle.Parameters.AddWithValue("@tasa", linea.TasaIsv);
            detalle.ExecuteNonQuery();
        }
        EmitirVentaValidacion.Total(total, efectivo, recibido);
        using var pago = Procedimientos.Crear("dbo.usp_Venta_Emitir_5", cn, tx);
        pago.Parameters.AddWithValue("@venta", id);
        pago.Parameters.AddWithValue("@metodo", metodo);
        foreach (var par in new[] { ("@total", total), ("@recibido", efectivo ? recibido : total) })
        { var p = pago.Parameters.Add(par.Item1, SqlDbType.Decimal); p.Precision = 18; p.Scale = 2; p.Value = par.Item2; }
        pago.Parameters.Add("@referencia", SqlDbType.NVarChar, 100).Value = referencia.Trim();
        pago.ExecuteNonQuery();
        tx.Commit();
        return new(id, numero, total, efectivo ? recibido-total : 0);
    }
}
