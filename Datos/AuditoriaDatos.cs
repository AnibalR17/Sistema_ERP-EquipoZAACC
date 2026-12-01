using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal static class AuditoriaDatos
{
    internal static void RegistrarExportacion(string modulo, string entidad, string id, string descripcion)
    {
        using var conexion = Conexion.AbrirConexion(); int usuario = SesionActual.Validar(conexion);
        using var comando = Procedimientos.Crear("dbo.usp_Auditoria_RegistrarExportacion", conexion);
        comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
        comando.Parameters.Add("@modulo", SqlDbType.VarChar, 50).Value = modulo;
        comando.Parameters.Add("@entidad", SqlDbType.VarChar, 80).Value = entidad;
        comando.Parameters.Add("@id", SqlDbType.NVarChar, 100).Value = id;
        comando.Parameters.Add("@descripcion", SqlDbType.NVarChar, 1000).Value = descripcion.Length > 1000 ? descripcion[..1000] : descripcion;
        comando.Parameters.Add("@equipo", SqlDbType.NVarChar, 150).Value = Environment.MachineName;
        comando.ExecuteNonQuery();
    }

    internal static void RegistrarNavegacion(string pantalla)
    {
        AutorizacionDatos.ExigirPantalla(pantalla);
        using var conexion = Conexion.AbrirConexion();
        int usuario = SesionActual.Validar(conexion);
        using var comando = Procedimientos.Crear("dbo.usp_Auditoria_RegistrarNavegacion", conexion);
        comando.Parameters.AddWithValue("@usuario", usuario);
        comando.Parameters.Add("@pantalla", SqlDbType.NVarChar, 100).Value = pantalla;
        comando.Parameters.Add("@descripcion", SqlDbType.NVarChar, 1000).Value = "Acceso a " + pantalla;
        comando.Parameters.Add("@equipo", SqlDbType.NVarChar, 150).Value = Environment.MachineName;
        comando.ExecuteNonQuery();
    }

    internal static DataTable Listar(string filtro, long antes = long.MaxValue, DateTime? desde = null, DateTime? hasta = null)
    {
        var rango = new RangoFechas(desde, hasta);
        using var conexion = Conexion.AbrirConexion();
        AutorizacionDatos.Exigir(conexion, Modulos.configuracion);
        using var comando = Procedimientos.Crear("dbo.usp_Auditoria_Listar", conexion);
        comando.Parameters.Add("@antes", SqlDbType.BigInt).Value = antes;
        comando.Parameters.Add("@buscar", SqlDbType.NVarChar, 150).Value = filtro.Trim();
        comando.Parameters.Add("@desde", SqlDbType.DateTime2).Value = (object?)rango.Desde ?? DBNull.Value;
        comando.Parameters.Add("@hasta", SqlDbType.DateTime2).Value = (object?)rango.HastaExclusivo ?? DBNull.Value;
        using var adaptador = new SqlDataAdapter(comando);
        var tabla = new DataTable(); adaptador.Fill(tabla); return tabla;
    }
}
