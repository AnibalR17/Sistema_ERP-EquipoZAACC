using System.Data;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP.Clases
{
    public static class Ingresar
    {
        public static int Traspaso(int origen, int destino, int usuario,
            string observaciones, IReadOnlyCollection<LineaTraspaso> lineas)
            => TraspasoDatos.Guardar(null, null, origen, destino, usuario, observaciones, lineas);
        public static int Proveedor(Proveedor proveedor)
        {
            proveedor.Validar();

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.ExigirAlguno(conexion, true, Modulos.proveedores, Modulos.directorio);
            using var comando = Procedimientos.Crear("dbo.usp_Proveedor_Insertar", conexion);
            ProveedorDatos.AgregarParametros(comando, proveedor);
            return (int)comando.ExecuteScalar();
        }

        public static int Categoria(string nombre, string? descripcion = null)
        {
            GuardarCategoriaValidacion.Validar(nombre, descripcion);

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.productos, gestionar: true);
            using var comando = Procedimientos.Crear("dbo.usp_Categoria_Insertar", conexion);
            comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 100).Value = nombre.Trim();
            comando.Parameters.Add("@descripcion", SqlDbType.NVarChar, 300).Value =
                string.IsNullOrWhiteSpace(descripcion) ? DBNull.Value : descripcion.Trim();
            return (int)comando.ExecuteScalar();
        }
    }
}
