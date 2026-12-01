using System.Data;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP.Clases
{
    public static class Borrar
    {
        public static bool Producto(int idProducto, string motivo)
            => Desactivar("Producto", idProducto, motivo);

        public static bool Proveedor(int idProveedor, string motivo)
            => Desactivar("Proveedor", idProveedor, motivo);

        public static bool Categoria(int idCategoria, string motivo)
            => Desactivar("Categoria", idCategoria, motivo);

        public static bool Tienda(int idTienda, string motivo)
            => Desactivar("Tienda", idTienda, motivo);

        private static bool Desactivar(string tabla, int id, string motivo)
        {
            DesactivarRegistroValidacion.Validar(id, motivo);

            string procedimiento = tabla switch { "Producto" => "dbo.usp_Producto_Desactivar", "Proveedor" => "dbo.usp_Proveedor_Desactivar", "Categoria" => "dbo.usp_Categoria_Desactivar", "Tienda" => "dbo.usp_Tienda_Desactivar", _ => throw new ArgumentOutOfRangeException(nameof(tabla)) };

            using SqlConnection conexion = Conexion.AbrirConexion();
            if (tabla == "Proveedor") AutorizacionDatos.ExigirAlguno(conexion, true, Modulos.proveedores, Modulos.directorio);
            else AutorizacionDatos.Exigir(conexion, tabla == "Tienda" ? Modulos.configuracion : Modulos.productos, gestionar: true);
            using var comando = Procedimientos.Crear(procedimiento, conexion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
            comando.Parameters.Add("@motivo", SqlDbType.NVarChar, 300).Value = motivo.Trim();
            return (int)comando.ExecuteScalar() > 0;
        }
    }
}
