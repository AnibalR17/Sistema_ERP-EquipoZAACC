using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;
using static Sistema_ERP.FlujoVentaDatos;

namespace Sistema_ERP;

internal static class ApartadoDatos
{
    internal static DataTable ClientesActivos()
    {
        using var cn = Conexion.AbrirConexion(); AutorizacionDatos.Exigir(cn, Modulos.apartados);
        return Tabla(cn, null, "dbo.usp_Apartado_ClientesActivos");
    }

    internal static DataTable Listar(string buscar = "", string estado = "")
    {
        using var cn = Conexion.AbrirConexion(); AutorizacionDatos.Exigir(cn, Modulos.apartados);
        return Tabla(cn, null, "dbo.usp_Apartado_Listar", ("@estado", estado), ("@buscar", buscar.Trim()));
    }

    internal static DataSet Obtener(int id)
    {
        using var cn = Conexion.AbrirConexion(); AutorizacionDatos.Exigir(cn, Modulos.apartados);
        var ds = new DataSet();
        ds.Tables.Add(Tabla(cn, null, "dbo.usp_Apartado_Obtener", ("@id", id)));
        ds.Tables.Add(Tabla(cn, null, "dbo.usp_Apartado_Obtener_2", ("@id", id)));
        ds.Tables.Add(Tabla(cn, null, "dbo.usp_Apartado_Obtener_3", ("@id", id)));
        ds.Tables.Add(Tabla(cn, null, "dbo.usp_Apartado_Obtener_4", ("@id", id)));
        ConsultarApartadoValidacion.Existe(ds.Tables[0].Rows.Count);
        return ds;
    }

    internal static int Crear(int tienda, int cliente, DateTime venceUtc, IReadOnlyCollection<LineaVenta> lineas)
    {
        CrearApartadoValidacion.Validar(cliente, lineas);
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = Preparar(cn, tx, "Crear apartado");
        Ejecutar(cn, tx, "dbo.usp_Apartado_Crear", ("@vence", venceUtc), ("@tienda", tienda), ("@cliente", cliente));
        int id = Id(cn, tx, "dbo.usp_Apartado_Crear_2", ("@tienda", tienda), ("@cliente", cliente), ("@usuario", usuario), ("@vence", venceUtc));
        decimal total = 0;
        foreach (var l in lineas.OrderBy(l => l.Producto))
        {
            Importe(l.Precio); total += l.Cantidad * l.Precio + ImpuestosVenta.Isv(l.Cantidad*l.Precio,l.TasaIsv); Importe(total);
            Ejecutar(cn, tx, "dbo.usp_Apartado_Crear_3", ("@id", id), ("@tienda", tienda), ("@producto", l.Producto), ("@cantidad", l.Cantidad), ("@precio", l.Precio), ("@tasa", l.TasaIsv));
        }
        tx.Commit(); return id;
    }

    private static DataRow Bloquear(SqlConnection cn, SqlTransaction tx, int id, byte[] version, bool activo)
    {
        var datos = Tabla(cn, tx, "dbo.usp_Apartado_Bloquear", ("@id", id));
        return ConsultarApartadoValidacion.VersionActual(datos, version, activo);
    }

    private static void Vigente(SqlConnection cn, SqlTransaction tx, int id) => Ejecutar(cn, tx,
        "dbo.usp_Apartado_Vigente", ("@id", id));

    internal static void Abonar(int id, byte[] version, int metodo, decimal monto, string referencia)
    {
        Importe(monto);
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = Preparar(cn, tx, "Abono a apartado"); Bloquear(cn, tx, id, version, true); Vigente(cn, tx, id);
        referencia = ReferenciaPago(ValidarPago(cn, tx, metodo, referencia), referencia);
        Ejecutar(cn, tx, "dbo.usp_Apartado_Abonar", ("@id", id), ("@metodo", metodo), ("@monto", monto), ("@usuario", usuario), ("@referencia", referencia.Trim()));
        tx.Commit();
    }

    internal static void Cerrar(int id, byte[] version, bool vencido, string motivo)
    {
        motivo = Motivo(motivo);
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = Preparar(cn, tx, motivo); Bloquear(cn, tx, id, version, true);
        Ejecutar(cn, tx, "dbo.usp_Apartado_Cerrar", ("@id", id), ("@estado", vencido ? "VENCIDO" : "CANCELADO"));
        Evento(cn, tx, usuario, "APARTADOS", vencido ? "VENCER" : "CANCELAR", id, motivo); tx.Commit();
    }

    internal static FacturaEmitida Entregar(int id, byte[] version, int metodo, decimal recibido, string referencia)
    {
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = Preparar(cn, tx, "Entregar y facturar apartado"); var a = Bloquear(cn, tx, id, version, true); Vigente(cn, tx, id);
        Ejecutar(cn, tx, "dbo.usp_Apartado_Entregar", ("@id", id));
        var totales = Tabla(cn, tx, "dbo.usp_Apartado_Entregar_2", ("@id", id)).Rows[0];
        decimal total = (decimal)totales["total"], saldo = (decimal)totales["saldo"]; Importe(total);
        bool efectivo = saldo > 0 && ValidarPago(cn, tx, metodo, referencia);
        EntregarApartadoValidacion.Importe(efectivo, recibido, saldo);
        if (saldo > 0) referencia = ReferenciaPago(efectivo, referencia);
        string numero = "V-" + Guid.NewGuid().ToString("N");
        int venta = Id(cn, tx, "dbo.usp_Apartado_Entregar_3", ("@numero", numero), ("@tienda", a["id_tienda"]), ("@cliente", a["id_cliente"]), ("@usuario", usuario), ("@texto", "Entrega del apartado " + id));
        Ejecutar(cn, tx, "dbo.usp_Apartado_Entregar_4", ("@id", id), ("@venta", venta));
        var abonos = Tabla(cn, tx, "dbo.usp_Apartado_Entregar_5", ("@id", id));
        foreach (DataRow b in abonos.Rows)
        {
            int pago = Id(cn, tx, "dbo.usp_Apartado_Entregar_6", ("@venta", venta), ("@metodo", b["id_metodo_pago"]), ("@monto", b["monto"]), ("@referencia", b["referencia"]));
            Ejecutar(cn, tx, "dbo.usp_Apartado_Entregar_7", ("@pago", pago), ("@abono", b["id_abono"]));
        }
        if (saldo > 0) Ejecutar(cn, tx, "dbo.usp_Apartado_Entregar_8",
            ("@venta", venta), ("@metodo", metodo), ("@monto", saldo), ("@recibido", efectivo ? recibido : saldo), ("@referencia", referencia.Trim()));
        Ejecutar(cn, tx, "dbo.usp_Apartado_Entregar_9", ("@venta", venta));
        tx.Commit(); return new(venta, numero, total, efectivo ? recibido - saldo : 0);
    }

    internal static decimal Reembolsar(int id, byte[] version, string motivo)
    {
        motivo = Motivo(motivo);
        using var cn = Conexion.AbrirConexion(); using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
        int usuario = Preparar(cn, tx, motivo); var a = Bloquear(cn, tx, id, version, false);
        ReembolsarApartadoValidacion.Estado(Convert.ToString(a["estado"]));
        var abonos = Tabla(cn, tx, "dbo.usp_Apartado_Reembolsar", ("@id", id));
        decimal total = 0;
        foreach (DataRow b in abonos.Rows)
        {
            decimal monto = (decimal)b["pendiente"]; if (monto <= 0) continue;
            Ejecutar(cn, tx, "dbo.usp_Apartado_Reembolsar_2",
                ("@abono", b["id_abono"]), ("@monto", monto), ("@metodo", b["id_metodo_pago"]), ("@usuario", usuario), ("@motivo", motivo)); total += monto;
        }
        ReembolsarApartadoValidacion.Total(total);
        tx.Commit(); return total;
    }
}
