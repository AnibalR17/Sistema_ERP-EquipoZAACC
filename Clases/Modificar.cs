using System.Data;
using Microsoft.Data.SqlClient;

namespace Sistema_ERP.Clases
{
    public static class Modificar
    {
        public static int Traspaso(int id, byte[] version, int origen, int destino, int usuario,
            string observaciones, IReadOnlyCollection<LineaTraspaso> lineas)
        {
            GuardarTraspasoValidacion.Edicion(id, version);
            return TraspasoDatos.Guardar(id, version, origen, destino, usuario, observaciones, lineas);
        }

        public static void ResolverTraspaso(int id, byte[] version, int usuario, string estado, string motivo)
        {
            ResolverTraspasoValidacion.Validar(id, version, estado, motivo);
            if (SesionActual.Exigir().Id != usuario) throw new InvalidOperationException("El operador debe ser el usuario autenticado.");
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction();
            AutorizacionDatos.Exigir(conexion, estado is "APROBADO" or "RECHAZADO" ? Modulos.validacion : Modulos.traspasos,
                gestionar: true, transaccion: transaccion);
            TraspasoDatos.PrepararOperacion(conexion, transaccion, usuario, motivo.Trim());
            using var comando = Procedimientos.Crear("dbo.usp_Modificar_ResolverTraspaso", conexion, transaccion);
            comando.Parameters.AddWithValue("@id", id);
            comando.Parameters.AddWithValue("@estado", estado);
            comando.Parameters.Add("@version", SqlDbType.Timestamp).Value = version;
            comando.ExecuteNonQuery();
            transaccion.Commit();
        }

        public static bool ReactivarProducto(int idProducto)
            => Reactivar("Producto", idProducto);

        public static bool ReactivarProveedor(int idProveedor)
            => Reactivar("Proveedor", idProveedor);

        public static bool ReactivarCategoria(int idCategoria)
            => Reactivar("Categoria", idCategoria);

        private static bool Reactivar(string tabla, int id)
        {
            ReactivarRegistroValidacion.Validar(id);

            string procedimiento = tabla switch { "Producto" => "dbo.usp_Producto_Reactivar", "Proveedor" => "dbo.usp_Proveedor_Reactivar", "Categoria" => "dbo.usp_Categoria_Reactivar", _ => throw new ArgumentOutOfRangeException(nameof(tabla)) };

            using SqlConnection conexion = Conexion.AbrirConexion();
            if (tabla == "Proveedor") AutorizacionDatos.ExigirAlguno(conexion, true, Modulos.proveedores, Modulos.directorio);
            else AutorizacionDatos.Exigir(conexion, Modulos.productos, gestionar: true);
            using var comando = Procedimientos.Crear(procedimiento, conexion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
            return (int)comando.ExecuteScalar() > 0;
        }

        public static bool Proveedor(Proveedor proveedor)
        {
            proveedor.Validar();
            GuardarProveedorValidacion.Edicion(proveedor.IdProveedor);
            const string procedimiento = "dbo.usp_Proveedor_Actualizar";
            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.ExigirAlguno(conexion, true, Modulos.proveedores, Modulos.directorio);
            using var comando = Procedimientos.Crear(procedimiento, conexion);
            ProveedorDatos.AgregarParametros(comando, proveedor);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = proveedor.IdProveedor;
            return (int)comando.ExecuteScalar() > 0;
        }

        public static bool Categoria(int idCategoria, string nombre, string? descripcion)
        {
            GuardarCategoriaValidacion.Validar(nombre, descripcion, idCategoria);

            const string procedimiento = "dbo.usp_Categoria_Actualizar";
            using SqlConnection conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.productos, gestionar: true);
            using var comando = Procedimientos.Crear(procedimiento, conexion);
            comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 100).Value = nombre.Trim();
            comando.Parameters.Add("@id", SqlDbType.Int).Value = idCategoria;
            comando.Parameters.Add("@descripcion", SqlDbType.NVarChar, 300).Value =
                string.IsNullOrWhiteSpace(descripcion) ? DBNull.Value : descripcion.Trim();
            return (int)comando.ExecuteScalar() > 0;
        }
    }
}
