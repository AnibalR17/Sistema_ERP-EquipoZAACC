using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal sealed record DiaInicio(DateTime Fecha, decimal Ventas, long FacturasVenta, decimal Compras, long FacturasCompra);
internal sealed record ResumenInicio(DiaInicio[] Dias, long TraspasosPendientes, long AlertasStock, PermisosUsuario Permisos);

internal static class InicioDatos
{
    internal static DateTime AhoraHonduras => DateTime.UtcNow.AddHours(-6);

    internal static ResumenInicio Obtener(int? tienda, DateTime hoy)
    {
        using var conexion = Conexion.AbrirConexion();
        var permisos = AutorizacionDatos.Obtener(conexion);
        using var comando = Procedimientos.Crear("dbo.usp_Inicio_Obtener", conexion);
        DateTime desde = hoy.Date.AddDays(-6), hasta = hoy.Date.AddDays(1);
        comando.Parameters.Add("@ventas", SqlDbType.Bit).Value = permisos.Puede(Modulos.ventas);
        comando.Parameters.Add("@compras", SqlDbType.Bit).Value = permisos.Puede(Modulos.compras);
        comando.Parameters.Add("@traspasos", SqlDbType.Bit).Value = permisos.PuedeAlguno(Modulos.traspasos, Modulos.validacion);
        comando.Parameters.Add("@inventario", SqlDbType.Bit).Value = permisos.Puede(Modulos.inventario);
        comando.Parameters.Add("@tienda", SqlDbType.Int).Value = (object?)tienda ?? DBNull.Value;
        comando.Parameters.Add("@desde", SqlDbType.Date).Value = desde;
        comando.Parameters.Add("@hasta", SqlDbType.Date).Value = hasta;
        comando.Parameters.Add("@inicioUtc", SqlDbType.DateTime2).Value = desde.AddHours(6);
        comando.Parameters.Add("@finUtc", SqlDbType.DateTime2).Value = hasta.AddHours(6);
        using var lector = comando.ExecuteReader();
        var dias = new List<DiaInicio>();
        while (lector.Read()) dias.Add(new(lector.GetDateTime(0), lector.GetDecimal(1), lector.GetInt64(2), lector.GetDecimal(3), lector.GetInt64(4)));
        if (!lector.NextResult() || !lector.Read()) throw new InvalidOperationException("No se pudo obtener el resumen de Inicio.");
        return new(dias.ToArray(), lector.GetInt64(0), lector.GetInt64(1), permisos);
    }
}
