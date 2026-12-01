using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP
{
    public static class TiendaDatos
    {
        public static DataTable ListarParaSeleccion(bool incluirInactivas = false)
        {
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.ExigirAlguno(conexion, Modulos.ventas, Modulos.apartados, Modulos.compras,
                Modulos.inventario, Modulos.traspasos, Modulos.validacion, Modulos.productos,
                Modulos.cargaMasiva, Modulos.directorio, Modulos.configuracion);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Tienda_ListarParaSeleccion", conexion);
            adaptador.SelectCommand.Parameters.Add("@incluirInactivas", SqlDbType.Bit).Value = incluirInactivas;
            var tabla = new DataTable(); adaptador.Fill(tabla); return tabla;
        }

        public static DataTable Listar(bool incluirInactivas = false)
        {
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.configuracion);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Tienda_Listar", conexion);
            adaptador.SelectCommand.Parameters.Add("@incluirInactivas", SqlDbType.Bit).Value = incluirInactivas;
            var tabla = new DataTable(); adaptador.Fill(tabla); return tabla;
        }

        public static bool Desactivar(int idTienda, string motivo) => Borrar.Tienda(idTienda, motivo);

        public static bool Reactivar(int idTienda)
        {
            ReactivarRegistroValidacion.Validar(idTienda, nameof(idTienda));
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.configuracion, gestionar: true);
            using var comando = Procedimientos.Crear("dbo.usp_Tienda_Reactivar", conexion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = idTienda;
            return (int)comando.ExecuteScalar() > 0;
        }

        public static void Agregar(string codigo, string nombre, string direccion, string telefono)
        {
            Validar(codigo, nombre, direccion, telefono);
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.configuracion, gestionar: true);
            using var comando = Procedimientos.Crear("dbo.usp_Tienda_Insertar", conexion);
            Parametros(comando, codigo, nombre, direccion, telefono);
            comando.ExecuteNonQuery();
        }

        public static bool Editar(int idTienda, string codigo, string nombre, string direccion, string telefono)
        {
            GuardarTiendaValidacion.Edicion(idTienda);
            Validar(codigo, nombre, direccion, telefono);
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.configuracion, gestionar: true);
            using var comando = Procedimientos.Crear("dbo.usp_Tienda_Actualizar", conexion);
            Parametros(comando, codigo, nombre, direccion, telefono);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = idTienda;
            return (int)comando.ExecuteScalar() > 0;
        }

        private static void Validar(string codigo, string nombre, string direccion, string telefono)
        { GuardarTiendaValidacion.Validar(codigo, nombre, direccion, telefono); }

        private static void Parametros(SqlCommand comando, string codigo, string nombre, string direccion, string telefono)
        {
            comando.Parameters.Add("@codigo", SqlDbType.VarChar, 20).Value = codigo.Trim();
            comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 100).Value = nombre.Trim();
            comando.Parameters.Add("@direccion", SqlDbType.NVarChar, 300).Value = string.IsNullOrWhiteSpace(direccion) ? DBNull.Value : direccion.Trim();
            comando.Parameters.Add("@telefono", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(telefono) ? DBNull.Value : telefono.Trim();
        }
    }
}
