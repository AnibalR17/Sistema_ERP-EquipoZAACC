using Sistema_ERP.Clases;
using System.Data;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP
{

    public static class CategoriaDatos
    {
        public static DataTable Listar(bool incluirInactivas = false)
        {

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.productos);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Categoria_Listar", conexion);
            adaptador.SelectCommand.Parameters.Add("@incluirInactivas", SqlDbType.Bit).Value = incluirInactivas;
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static bool ExisteNombre(string nombre, int? excluirId = null)
        {
            GuardarCategoriaValidacion.NombreConsultable(nombre);

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.productos);
            using var comando = Procedimientos.Crear("dbo.usp_Categoria_ExisteNombre", conexion);
            comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 100).Value = nombre.Trim();
            comando.Parameters.Add("@excluirId", SqlDbType.Int).Value = (object?)excluirId ?? DBNull.Value;
            return Convert.ToInt32(comando.ExecuteScalar()) > 0;
        }

        public static int Agregar(string nombre, string? descripcion = null)
            => Ingresar.Categoria(nombre, descripcion);

        public static bool Editar(int idCategoria, string nombre, string? descripcion)
            => Modificar.Categoria(idCategoria, nombre, descripcion);

        public static bool Desactivar(int idCategoria, string motivo)
            => Borrar.Categoria(idCategoria, motivo);

        public static bool Reactivar(int idCategoria)
            => Modificar.ReactivarCategoria(idCategoria);
    }
}
