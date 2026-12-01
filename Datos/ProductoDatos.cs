using Sistema_ERP.Clases;
using System.Data;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP
{
    public class Producto
    {
        public int IdProducto { get; set; }
        public string CodigoBarras { get; set; } = "";
        public string Nombre { get; set; } = "";
        public decimal PrecioUnitario { get; set; }
        public int StockActual { get; set; }
        public int IdCategoria { get; set; }
        public int IdProveedor { get; set; }
        public bool Activo { get; set; } = true;

        public void Validar()
        { GuardarProductoValidacion.Validar(this); }
    }

    public static class ProductoDatos
    {

        public static DataTable Listar(bool incluirInactivos = false, int? idTienda = null)
        {

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.productos);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Producto_Listar", conexion);
            adaptador.SelectCommand.Parameters.Add("@incluirInactivos", SqlDbType.Bit).Value = incluirInactivos;
            adaptador.SelectCommand.Parameters.Add("@idTienda", SqlDbType.Int).Value = (object?)idTienda ?? DBNull.Value;
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static bool ExisteCodigo(string codigoBarras, int? excluirId = null)
        {
            GuardarProductoValidacion.CodigoConsultable(codigoBarras);

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.productos);
            using var comando = Procedimientos.Crear("dbo.usp_Producto_ExisteCodigo", conexion);
            comando.Parameters.Add("@codigo", SqlDbType.NVarChar, 50).Value = codigoBarras.Trim();
            comando.Parameters.Add("@excluirId", SqlDbType.Int).Value = (object?)excluirId ?? DBNull.Value;
            return Convert.ToInt32(comando.ExecuteScalar()) > 0;
        }

        public static int Agregar(Producto producto)
        {
            producto.Validar();

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.productos, gestionar: true);
            using var comando = Procedimientos.Crear("dbo.usp_Producto_Insertar", conexion);
            AgregarParametros(comando, producto);
            return (int)comando.ExecuteScalar();
        }

        public static bool Editar(Producto producto)
        {
            producto.Validar();

            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.productos, gestionar: true);
            using var comando = Procedimientos.Crear("dbo.usp_Producto_Actualizar", conexion);
            AgregarParametros(comando, producto);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = producto.IdProducto;
            return Convert.ToInt32(comando.ExecuteScalar()) > 0;
        }

        public static bool Desactivar(int idProducto, string motivo) => Borrar.Producto(idProducto, motivo);
        public static bool Reactivar(int idProducto) => Modificar.ReactivarProducto(idProducto);

        private static void AgregarParametros(SqlCommand comando, Producto producto)
        {
            comando.Parameters.Add("@codigo", SqlDbType.NVarChar, 50).Value = producto.CodigoBarras.Trim();
            comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 150).Value = producto.Nombre.Trim();
            var precio = comando.Parameters.Add("@precio", SqlDbType.Decimal);
            precio.Precision = 10;
            precio.Scale = 2;
            precio.Value = producto.PrecioUnitario;
            comando.Parameters.Add("@idCategoria", SqlDbType.Int).Value = producto.IdCategoria;
            comando.Parameters.Add("@idProveedor", SqlDbType.Int).Value = producto.IdProveedor;
        }
    }
}
