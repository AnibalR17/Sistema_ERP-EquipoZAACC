using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP
{
    public static class InventarioDatos
    {
        public const string descripcionAlerta = "Stock disponible igual o inferior al mínimo (existencia menos reservas).";

        public static DataTable AlertasStock()
        {
            SesionActual.Exigir();
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction();
            AutorizacionDatos.Exigir(conexion, Modulos.inventario, transaccion: transaccion);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Inventario_AlertasStock", conexion);
            adaptador.SelectCommand.Transaction = transaccion;
            var alertas = new DataTable();
            adaptador.Fill(alertas);
            transaccion.Commit();
            return alertas;
        }

        public static DataTable Existencias(int tienda, string buscar)
        {
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.inventario);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Inventario_Existencias", conexion);
            adaptador.SelectCommand.Parameters.Add("@tienda", SqlDbType.Int).Value = tienda;
            adaptador.SelectCommand.Parameters.Add("@buscar", SqlDbType.NVarChar, 150).Value = buscar.Trim();
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static DataTable Movimientos(int tienda, string buscar, DateTime desde, DateTime hasta)
        {
            ConsultarInventarioValidacion.Fechas(desde, hasta);
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.inventario);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Inventario_Movimientos", conexion);
            adaptador.SelectCommand.Parameters.Add("@tienda", SqlDbType.Int).Value = tienda;
            adaptador.SelectCommand.Parameters.Add("@buscar", SqlDbType.NVarChar, 150).Value = buscar.Trim();
            adaptador.SelectCommand.Parameters.Add("@desde", SqlDbType.DateTime2).Value = desde.Date;
            adaptador.SelectCommand.Parameters.Add("@hasta", SqlDbType.DateTime2).Value = hasta.Date.AddDays(1);
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static void GuardarMinimo(int tienda, int producto, int minimo, byte[]? version)
        {
            GuardarMinimoInventarioValidacion.Validar(tienda, producto, minimo);
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
            Preparar(conexion, transaccion, "Cambio de stock mínimo");
            ComprobarVersion(conexion, transaccion, tienda, producto, version);
            using var comando = Procedimientos.Crear("dbo.usp_Inventario_GuardarMinimo", conexion, transaccion);
            comando.Parameters.Add("@tienda", SqlDbType.Int).Value = tienda;
            comando.Parameters.Add("@producto", SqlDbType.Int).Value = producto;
            comando.Parameters.Add("@minimo", SqlDbType.Int).Value = minimo;
            comando.ExecuteNonQuery();
            transaccion.Commit();
        }

        private static void ComprobarVersion(SqlConnection conexion, SqlTransaction transaccion, int tienda, int producto, byte[]? version)
        {
            using var comando = Procedimientos.Crear("dbo.usp_Inventario_ComprobarVersion", conexion, transaccion);
            comando.Parameters.Add("@tienda", SqlDbType.Int).Value = tienda;
            comando.Parameters.Add("@producto", SqlDbType.Int).Value = producto;
            byte[]? actual = comando.ExecuteScalar() as byte[];
            GuardarMinimoInventarioValidacion.VersionActual(actual, version);
        }

        private static int Preparar(SqlConnection conexion, SqlTransaction transaccion, string motivo)
        {
            int usuario = AutorizacionDatos.Exigir(conexion, Modulos.inventario, gestionar: true, transaccion: transaccion);
            using var comando = Procedimientos.Crear("dbo.usp_Inventario_Preparar", conexion, transaccion);
            comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
            comando.Parameters.Add("@motivo", SqlDbType.NVarChar, 500).Value = motivo;
            comando.ExecuteNonQuery();
            return usuario;
        }
    }
}
