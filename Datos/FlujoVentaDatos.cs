using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal static class FlujoVentaDatos
{
    internal static DataTable Tabla(SqlConnection cn, SqlTransaction? tx, string procedimiento, params (string Nombre, object? Valor)[] parametros)
    {
        using var cmd = Comando(cn, tx, procedimiento, parametros);
        using var ad = new SqlDataAdapter(cmd);
        var tabla = new DataTable(); ad.Fill(tabla); return tabla;
    }

    internal static SqlCommand Comando(SqlConnection cn, SqlTransaction? tx, string procedimiento, params (string Nombre, object? Valor)[] parametros)
    {
        var cmd = Procedimientos.Crear(procedimiento, cn, tx);
        foreach (var (nombre, valor) in parametros)
        {
            if (valor is decimal importe)
            { var p = cmd.Parameters.Add(nombre, SqlDbType.Decimal); p.Precision = 18; p.Scale = 2; p.Value = importe; }
            else cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        }
        return cmd;
    }

    internal static int Ejecutar(SqlConnection cn, SqlTransaction tx, string procedimiento, params (string Nombre, object? Valor)[] parametros)
    { using var cmd = Comando(cn, tx, procedimiento, parametros); return cmd.ExecuteNonQuery(); }

    internal static int Id(SqlConnection cn, SqlTransaction tx, string procedimiento, params (string Nombre, object? Valor)[] parametros)
    { using var cmd = Comando(cn, tx, procedimiento, parametros); return Convert.ToInt32(cmd.ExecuteScalar()); }

    internal static int Preparar(SqlConnection cn, SqlTransaction tx, string motivo)
    {
        int usuario = AutorizacionDatos.Exigir(cn, Modulos.apartados, gestionar: true, transaccion: tx);
        Ejecutar(cn, tx, "dbo.usp_FlujoVenta_Preparar", ("@usuario", usuario), ("@motivo", motivo));
        return usuario;
    }

    internal static void Importe(decimal importe)
    { RegistrarImporteValidacion.Validar(importe); }

    internal static string Motivo(string motivo)
    { return RegistrarMotivoValidacion.Validar(motivo); }

    internal static bool ValidarPago(SqlConnection cn, SqlTransaction tx, int metodo, string referencia)
    {
        RegistrarPagoValidacion.LongitudReferencia(referencia);
        var tabla = Tabla(cn, tx, "dbo.usp_FlujoVenta_ValidarPago", ("@id", metodo));
        RegistrarPagoValidacion.MetodoActivo(tabla.Rows.Count == 1);
        bool efectivo = string.Equals(Convert.ToString(tabla.Rows[0][0]), "EFECTIVO", StringComparison.OrdinalIgnoreCase);
        RegistrarPagoValidacion.Validar(efectivo, referencia);
        return efectivo;
    }

    internal static string ReferenciaPago(bool efectivo, string referencia)
    {
        if (efectivo) return "EFE-" + Guid.NewGuid().ToString("N");
        RegistrarPagoValidacion.ReferenciaManual(referencia);
        return referencia.Trim();
    }

    internal static void Evento(SqlConnection cn, SqlTransaction tx, int usuario, string modulo, string accion, int id, string descripcion)
        => Ejecutar(cn, tx, "dbo.usp_FlujoVenta_Evento", ("@usuario", usuario), ("@modulo", modulo), ("@accion", accion),
            ("@entidad", modulo == "APARTADOS" ? "Apartado" : "Devolucion"), ("@id", id.ToString()), ("@texto", descripcion), ("@equipo", Environment.MachineName));
}
