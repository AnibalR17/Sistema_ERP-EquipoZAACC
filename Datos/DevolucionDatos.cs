using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;
using static Sistema_ERP.FlujoVentaDatos;

namespace Sistema_ERP;

internal sealed record LineaDevolucion(int DetalleVenta, int Cantidad, bool Reintegrar);

internal static class DevolucionDatos
{

    internal static DataTable Listar(string buscar = "", string estado = "")
    {
        using var cn = Conexion.AbrirConexion(); AutorizacionDatos.Exigir(cn, Modulos.apartados);
        return Tabla(cn, null, "dbo.usp_Devolucion_Listar", ("@estado", estado), ("@buscar", buscar.Trim()));
    }

    internal static DataTable Ventas() => VentaDatos.Consultar("dbo.usp_Devolucion_Ventas", modulo: Modulos.apartados);

    internal static DataTable LineasVenta(int venta, int? devolucion = null)
    {
        using var cn = Conexion.AbrirConexion(); AutorizacionDatos.Exigir(cn, Modulos.apartados);
        return Tabla(cn, null, "dbo.usp_Devolucion_LineasVenta", ("@venta", venta), ("@devolucion", devolucion ?? 0));
    }

    internal static DataSet Obtener(int id)
    {
        using var cn = Conexion.AbrirConexion(); AutorizacionDatos.Exigir(cn, Modulos.apartados);
        var ds = new DataSet();
        ds.Tables.Add(Tabla(cn, null, "dbo.usp_Devolucion_Obtener", ("@id", id)));
        ds.Tables.Add(Tabla(cn, null, "dbo.usp_Devolucion_Obtener_2", ("@id", id)));
        ds.Tables.Add(Tabla(cn, null, "dbo.usp_Devolucion_Obtener_3", ("@id", id)));
        ConsultarDevolucionValidacion.Existe(ds.Tables[0].Rows.Count);
        return ds;
    }

    private static DataRow Bloquear(SqlConnection cn, SqlTransaction tx, int id, byte[] version)
    {
        Ejecutar(cn, tx, "dbo.usp_Devolucion_Bloquear", ("@id", id));
        var tabla = Tabla(cn, tx, "dbo.usp_Devolucion_Bloquear_2", ("@id", id));
        return ConsultarDevolucionValidacion.VersionActual(tabla, version);
    }

    internal static int Guardar(int? id, byte[]? version, int venta, string motivo, IReadOnlyCollection<LineaDevolucion> lineas)
    {
        motivo = Motivo(motivo);
        GuardarDevolucionValidacion.Validar(lineas);
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = Preparar(cn, tx, motivo);
        var original = Tabla(cn, tx, "dbo.usp_Devolucion_Guardar", ("@venta", venta));
        GuardarDevolucionValidacion.VentaConfirmada(original.Rows.Count == 1);
        if (id.HasValue)
        {
            var anterior = Bloquear(cn, tx, id.Value, version ?? []);
            GuardarDevolucionValidacion.Editable(Convert.ToString(anterior["Estado"]), (int)anterior["id_venta"], venta);
            Ejecutar(cn, tx, "dbo.usp_Devolucion_Guardar_2", ("@id", id.Value), ("@motivo", motivo));
        }
        int numero = id ?? Id(cn, tx, "dbo.usp_Devolucion_Guardar_3", ("@venta", venta), ("@tienda", original.Rows[0][0]), ("@usuario", usuario), ("@motivo", motivo));
        foreach (var l in lineas.OrderBy(l => l.DetalleVenta))
            Ejecutar(cn, tx, "dbo.usp_Devolucion_Guardar_4", ("@id", numero), ("@venta", venta), ("@detalle", l.DetalleVenta), ("@cantidad", l.Cantidad), ("@stock", l.Reintegrar));
        tx.Commit(); return numero;
    }

    internal static void Confirmar(int id, byte[] version)
    {
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        Preparar(cn, tx, "Confirmar devolución"); var d = Bloquear(cn, tx, id, version);
        GuardarDevolucionValidacion.Borrador(Convert.ToString(d["Estado"]));
        Ejecutar(cn, tx, "dbo.usp_Devolucion_Confirmar", ("@id", id)); tx.Commit();
    }

    internal static void Anular(int id, byte[] version, string motivo)
    {
        motivo = Motivo(motivo);
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = Preparar(cn, tx, motivo); var d = Bloquear(cn, tx, id, version);
        AnularDevolucionValidacion.Estado(Convert.ToString(d["Estado"]));
        Ejecutar(cn, tx, "dbo.usp_Devolucion_Anular", ("@id", id), ("@usuario", usuario), ("@motivo", motivo)); tx.Commit();
    }

    internal static decimal Reembolsar(int id, byte[] version, string motivo)
    {
        motivo = Motivo(motivo);
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = Preparar(cn, tx, motivo); var d = Bloquear(cn, tx, id, version);
        ReembolsarDevolucionValidacion.Estado(Convert.ToString(d["Estado"]));
        decimal pendiente = (decimal)d["Pendiente"], total = pendiente;
        ReembolsarDevolucionValidacion.Pendiente(pendiente);
        var pagos = Tabla(cn, tx, "dbo.usp_Devolucion_Reembolsar", ("@venta", d["id_venta"]));
        foreach (DataRow p in pagos.Rows)
        {
            decimal monto = Math.Min(pendiente, (decimal)p["Disponible"]); if (monto <= 0) continue;
            Ejecutar(cn, tx, "dbo.usp_Devolucion_Reembolsar_2", ("@pago", p["id_pago_venta"]), ("@id", id), ("@monto", monto), ("@metodo", p["id_metodo_pago"]), ("@usuario", usuario), ("@motivo", motivo));
            pendiente -= monto; if (pendiente == 0) break;
        }
        ReembolsarDevolucionValidacion.Aplicado(pendiente);
        tx.Commit(); return total;
    }
}
