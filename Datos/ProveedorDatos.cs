using Sistema_ERP.Clases;
using System.Data;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP
{
    public static class ProveedorDatos
    {
        public static DataTable ListarParaCombo()
        {

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.ExigirAlguno(conexion, Modulos.proveedores, Modulos.productos);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Proveedor_ListarParaCombo", conexion);
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }
        public static DataTable Listar(bool incluirInactivos = false)
        {

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.ExigirAlguno(conexion, Modulos.proveedores, Modulos.directorio);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Proveedor_Listar", conexion);
            adaptador.SelectCommand.Parameters.Add("@incluirInactivos", SqlDbType.Bit).Value = incluirInactivos;
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static bool ExisteRtn(string rtn, int? excluirId = null)
        {
            if (string.IsNullOrWhiteSpace(rtn)) return false;

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.ExigirAlguno(conexion, Modulos.proveedores, Modulos.directorio);
            using var comando = Procedimientos.Crear("dbo.usp_Proveedor_ExisteRtn", conexion);
            comando.Parameters.Add("@rtn", SqlDbType.VarChar, 30).Value = rtn.Trim();
            comando.Parameters.Add("@excluirId", SqlDbType.Int).Value = (object?)excluirId ?? DBNull.Value;
            return Convert.ToInt32(comando.ExecuteScalar()) > 0;
        }

        public static int Agregar(Proveedor proveedor) => Ingresar.Proveedor(proveedor);
        public static bool Editar(Proveedor proveedor) => Modificar.Proveedor(proveedor);
        public static bool Desactivar(int idProveedor, string motivo) => Borrar.Proveedor(idProveedor, motivo);
        public static bool Reactivar(int idProveedor) => Modificar.ReactivarProveedor(idProveedor);

        internal static void AgregarParametros(SqlCommand comando, Proveedor proveedor)
        {
            comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 150).Value = proveedor.NombreEmpresa.Trim();
            foreach (var (parametro, tipo, limite, valor) in new[]
            {
                ("@rtn", SqlDbType.VarChar, 30, proveedor.Rtn),
                ("@contacto", SqlDbType.NVarChar, 150, proveedor.Contacto),
                ("@telefono", SqlDbType.NVarChar, 30, proveedor.Telefono),
                ("@correo", SqlDbType.NVarChar, 254, proveedor.Correo),
                ("@direccion", SqlDbType.NVarChar, 300, proveedor.Direccion)
            })
                comando.Parameters.Add(parametro, tipo, limite).Value =
                    string.IsNullOrWhiteSpace(valor) ? DBNull.Value : valor.Trim();
        }
    }
}
