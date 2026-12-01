using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP
{
    public record LineaTraspaso(int Producto, int Cantidad, decimal Precio);

    public static class TraspasoDatos
    {
        private static DataTable Consultar(string procedimiento, int? id = null)
        {
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.ExigirAlguno(conexion, Modulos.traspasos, Modulos.validacion);
            using var adaptador = Procedimientos.Adaptador(procedimiento, conexion);
            if (id.HasValue)
                adaptador.SelectCommand.Parameters.Add("@id", SqlDbType.Int).Value = id.Value;
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static DataTable Usuarios()
        {

            return Consultar("dbo.usp_Traspaso_Usuarios");
        }

        public static DataTable Listar()
        {

            return Consultar("dbo.usp_Traspaso_Listar");
        }

        public static DataTable Detalle(int id)
        {

            return Consultar("dbo.usp_Traspaso_Detalle", id);
        }

        public static DataTable Productos(int idTienda, bool incluirInactivos = false)
        {

            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.ExigirAlguno(conexion, Modulos.traspasos, Modulos.validacion);
            using var adaptador = Procedimientos.Adaptador("dbo.usp_Traspaso_Productos", conexion);
            adaptador.SelectCommand.Parameters.Add("@id", SqlDbType.Int).Value = idTienda;
            adaptador.SelectCommand.Parameters.Add("@incluirInactivos", SqlDbType.Bit).Value = incluirInactivos;
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        public static DataTable Historial(int id)
        {

            return Consultar("dbo.usp_Traspaso_Historial", id);
        }

        internal static int Guardar(int? id, byte[]? version, int origen, int destino, int usuario,
            string observaciones, IReadOnlyCollection<LineaTraspaso> lineas)
        {
            GuardarTraspasoValidacion.Validar(origen, destino, observaciones, lineas);
        if (SesionActual.Exigir().Id != usuario) throw new InvalidOperationException("El operador debe ser el usuario autenticado.");
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
            AutorizacionDatos.Exigir(conexion, Modulos.traspasos, gestionar: true, transaccion: transaccion);
            SqlCommand Comando(string procedimiento) => Procedimientos.Crear(procedimiento, conexion, transaccion);
            using (var validar = Comando("dbo.usp_Traspaso_Guardar"))
            {
                validar.Parameters.AddWithValue("@origen", origen);
                validar.Parameters.AddWithValue("@destino", destino);
                if ((int)validar.ExecuteScalar()! != 2)
                    throw new InvalidOperationException("Las tiendas deben estar activas.");
            }
            PrepararOperacion(conexion, transaccion, usuario, "Solicitud creada");
            int numero;
            using (var guardar = Comando(id.HasValue ? "dbo.usp_Traspaso_Guardar_2" : "dbo.usp_Traspaso_Guardar_3"))
            {
                guardar.Parameters.AddWithValue("@origen", origen);
                guardar.Parameters.AddWithValue("@destino", destino);
                guardar.Parameters.AddWithValue("@usuario", usuario);
                guardar.Parameters.Add("@texto", SqlDbType.NVarChar, 500).Value = observaciones;
                guardar.Parameters.AddWithValue("@id", (object?)id ?? DBNull.Value);
                guardar.Parameters.Add("@version", SqlDbType.Timestamp).Value = (object?)version ?? DBNull.Value;
                numero = (int)guardar.ExecuteScalar()!;
            }
            using (var borrar = Comando("dbo.usp_Traspaso_Guardar_4"))
            {
                borrar.Parameters.AddWithValue("@id", numero);
                borrar.ExecuteNonQuery();
            }
            foreach (var linea in lineas)
            {
                using var detalle = Comando("dbo.usp_Traspaso_Guardar_5");
                detalle.Parameters.AddWithValue("@id", numero);
                detalle.Parameters.AddWithValue("@producto", linea.Producto);
                detalle.Parameters.AddWithValue("@cantidad", linea.Cantidad);
                var precio = detalle.Parameters.Add("@precio", SqlDbType.Decimal);
                precio.Precision = 18;
                precio.Scale = 2;
                precio.Value = linea.Precio;
                detalle.ExecuteNonQuery();
            }
            transaccion.Commit();
            return numero;
        }

        internal static void ValidarUsuario(SqlConnection conexion, SqlTransaction transaccion, int usuario)
        {
            using var comando = Procedimientos.Crear("dbo.usp_Traspaso_ValidarUsuario", conexion, transaccion);
            comando.Parameters.AddWithValue("@usuario", usuario);
            GuardarTraspasoValidacion.UsuarioActivo((int)comando.ExecuteScalar()! == 1);
        }

        internal static void PrepararOperacion(SqlConnection conexion, SqlTransaction transaccion, int usuario, string motivo)
        {
            if (SesionActual.Validar(conexion, transaccion) != usuario)
                throw new InvalidOperationException("El operador debe ser el usuario autenticado.");
            ValidarUsuario(conexion, transaccion, usuario);

            using var comando = Procedimientos.Crear("dbo.usp_Traspaso_PrepararOperacion", conexion, transaccion);
            comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
            comando.Parameters.Add("@motivo", SqlDbType.NVarChar, 500).Value = motivo;
            comando.ExecuteNonQuery();
        }
    }

}
