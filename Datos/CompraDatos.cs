using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP
{
    public record LineaCompra(int Producto, int Cantidad, decimal Costo);

    public static class CompraDatos
    {
        private const decimal maximoImporte = 9999999999999999.99m;

        public static DataTable Proveedores() => Consultar("dbo.usp_Compra_Proveedores");

        public static DataTable Tiendas() => Consultar("dbo.usp_Compra_Tiendas");

        public static DataTable Productos() => Consultar("dbo.usp_Compra_Productos");

        public static DataTable Listar(string buscar = "", string estado = "", DateTime? desde = null, DateTime? hasta = null)
        {
            estado = estado.Trim().ToUpperInvariant();
            ConsultarHistorialValidacion.Compras(estado, desde, hasta);
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.compras);
            using var comando = Procedimientos.Crear("dbo.usp_Compra_Listar", conexion);
            comando.Parameters.Add("@estado", SqlDbType.VarChar, 20).Value = estado;
            comando.Parameters.Add("@buscar", SqlDbType.NVarChar, 150).Value = buscar.Trim();
            comando.Parameters.Add("@desde", SqlDbType.Date).Value = (object?)desde?.Date ?? DBNull.Value;
            comando.Parameters.Add("@hasta", SqlDbType.Date).Value = (object?)hasta?.Date ?? DBNull.Value;
            return Llenar(comando);
        }

        public static DataSet Obtener(int id)
        {
            ConsultarCompraValidacion.Seleccion(id);
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
            AutorizacionDatos.Exigir(conexion, Modulos.compras, transaccion: transaccion);
            using var cabecera = Procedimientos.Crear("dbo.usp_Compra_Obtener", conexion, transaccion);
            cabecera.Parameters.Add("@id", SqlDbType.Int).Value = id;
            var datos = new DataSet();
            DataTable tabla = Llenar(cabecera);
            tabla.TableName = "Compra";
            ConsultarCompraValidacion.Existe(tabla.Rows.Count);
            datos.Tables.Add(tabla);
            using var detalle = Procedimientos.Crear("dbo.usp_Compra_Obtener_2", conexion, transaccion);
            detalle.Parameters.Add("@id", SqlDbType.Int).Value = id;
            tabla = Llenar(detalle);
            tabla.TableName = "Detalle";
            datos.Tables.Add(tabla);
            transaccion.Commit();
            return datos;
        }

        public static DataTable Detalle(int id)
        {
            using var datos = Obtener(id);
            return datos.Tables[1].Copy();
        }

        public static int Guardar(int? id, byte[]? version, int proveedor, int tienda, string factura,
            DateTime fecha, string observaciones, IReadOnlyCollection<LineaCompra> lineas)
        {
            ValidarCompra(proveedor, tienda, factura, observaciones, lineas);
            GuardarCompraValidacion.Version(id, version);
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
            int usuario = Preparar(conexion, transaccion, "Guardar borrador de compra");
            if (id.HasValue)
            {
                GuardarCompraValidacion.Estado(ComprobarVersion(conexion, transaccion, id.Value, version!));
            }
            ValidarEntidades(conexion, transaccion, proveedor, tienda, lineas.Select(l => l.Producto));
            int numero;
            try
            {
                using var guardar = Procedimientos.Crear(id.HasValue ? "dbo.usp_Compra_Guardar" : "dbo.usp_Compra_Guardar_2", conexion, transaccion);
                guardar.Parameters.Add("@id", SqlDbType.Int).Value = (object?)id ?? DBNull.Value;
                guardar.Parameters.Add("@proveedor", SqlDbType.Int).Value = proveedor;
                guardar.Parameters.Add("@tienda", SqlDbType.Int).Value = tienda;
                guardar.Parameters.Add("@factura", SqlDbType.NVarChar, 50).Value = factura.Trim();
                guardar.Parameters.Add("@fecha", SqlDbType.Date).Value = fecha.Date;
                guardar.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                guardar.Parameters.Add("@texto", SqlDbType.NVarChar, 500).Value = TextoOpcional(observaciones);
                numero = Convert.ToInt32(guardar.ExecuteScalar());
                using (var borrar = Procedimientos.Crear("dbo.usp_Compra_Guardar_3", conexion, transaccion))
                {
                    borrar.Parameters.Add("@id", SqlDbType.Int).Value = numero;
                    borrar.ExecuteNonQuery();
                }
                foreach (var linea in lineas)
                {
                    using var detalle = Procedimientos.Crear("dbo.usp_Compra_Guardar_4", conexion, transaccion);
                    detalle.Parameters.Add("@id", SqlDbType.Int).Value = numero;
                    detalle.Parameters.Add("@producto", SqlDbType.Int).Value = linea.Producto;
                    detalle.Parameters.Add("@cantidad", SqlDbType.Int).Value = linea.Cantidad;
                    var costo = detalle.Parameters.Add("@costo", SqlDbType.Decimal);
                    costo.Precision = 18;
                    costo.Scale = 2;
                    costo.Value = linea.Costo;
                    detalle.ExecuteNonQuery();
                }
                transaccion.Commit();
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                throw new InvalidOperationException("Ya existe una compra con ese proveedor y número de factura, incluso si está anulada.", ex);
            }
            return numero;
        }

        public static void Confirmar(int id, byte[] version)
        {
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
            Preparar(conexion, transaccion, "Confirmar compra");
            GuardarCompraValidacion.Confirmar(ComprobarVersion(conexion, transaccion, id, version));
            using (var validar = Procedimientos.Crear("dbo.usp_Compra_Confirmar", conexion, transaccion))
            {
                validar.Parameters.Add("@id", SqlDbType.Int).Value = id;
                validar.ExecuteNonQuery();
            }
            using var confirmar = Procedimientos.Crear("dbo.usp_Compra_Confirmar_2", conexion, transaccion);
            confirmar.Parameters.Add("@id", SqlDbType.Int).Value = id;
            confirmar.ExecuteNonQuery();
            transaccion.Commit();
        }

        public static void Anular(int id, byte[] version, string motivo)
        {
            AnularCompraValidacion.Motivo(motivo);
            using var conexion = Conexion.AbrirConexion();
            using var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
            int usuario = Preparar(conexion, transaccion, motivo.Trim());
            string estado = ComprobarVersion(conexion, transaccion, id, version);
            AnularCompraValidacion.Estado(estado);
            using var anular = Procedimientos.Crear("dbo.usp_Compra_Anular", conexion, transaccion);
            anular.Parameters.Add("@id", SqlDbType.Int).Value = id;
            anular.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
            anular.Parameters.Add("@motivo", SqlDbType.NVarChar, 500).Value = motivo.Trim();
            anular.ExecuteNonQuery();
            transaccion.Commit();
        }

        private static void ValidarCompra(int proveedor, int tienda, string factura, string observaciones,
            IReadOnlyCollection<LineaCompra> lineas)
        { GuardarCompraValidacion.Validar(proveedor, tienda, factura, observaciones, lineas); }

        private static void ValidarEntidades(SqlConnection conexion, SqlTransaction transaccion,
            int proveedor, int tienda, IEnumerable<int> productos)
        {
            using (var validar = Procedimientos.Crear("dbo.usp_Compra_ValidarEntidades", conexion, transaccion))
            {
                validar.Parameters.Add("@proveedor", SqlDbType.Int).Value = proveedor;
                validar.Parameters.Add("@tienda", SqlDbType.Int).Value = tienda;
                validar.ExecuteNonQuery();
            }
            foreach (int producto in productos)
            {
                using var validar = Procedimientos.Crear("dbo.usp_Compra_ValidarEntidades_2", conexion, transaccion);
                validar.Parameters.Add("@producto", SqlDbType.Int).Value = producto;
                validar.ExecuteNonQuery();
            }
        }

        private static string ComprobarVersion(SqlConnection conexion, SqlTransaction transaccion, int id, byte[] version)
        {
            ConsultarCompraValidacion.Version(id, version);
            using (var bloquear = Procedimientos.Crear("dbo.usp_Compra_ComprobarVersion", conexion, transaccion))
            {
                bloquear.Parameters.Add("@id", SqlDbType.Int).Value = id;
                bloquear.ExecuteNonQuery();
            }
            using var comando = Procedimientos.Crear("dbo.usp_Compra_ComprobarVersion_2", conexion, transaccion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
            using var lector = comando.ExecuteReader();
            bool existe = lector.Read();
            ConsultarCompraValidacion.VersionActual(existe, existe ? (byte[])lector["version_fila"] : null, version);
            return lector.GetString(0);
        }

        private static int Preparar(SqlConnection conexion, SqlTransaction transaccion, string motivo)
        {
            int usuario = AutorizacionDatos.Exigir(conexion, Modulos.compras, gestionar: true, transaccion: transaccion);
            using var comando = Procedimientos.Crear("dbo.usp_Compra_Preparar", conexion, transaccion);
            comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
            comando.Parameters.Add("@motivo", SqlDbType.NVarChar, 500).Value = motivo;
            comando.ExecuteNonQuery();
            return usuario;
        }

        private static object TextoOpcional(string texto) => string.IsNullOrWhiteSpace(texto) ? DBNull.Value : texto.Trim();

        private static DataTable Consultar(string procedimiento)
        {
            using var conexion = Conexion.AbrirConexion();
            AutorizacionDatos.Exigir(conexion, Modulos.compras);
            using var comando = Procedimientos.Crear(procedimiento, conexion);
            return Llenar(comando);
        }

        private static DataTable Llenar(SqlCommand comando)
        {
            using var adaptador = new SqlDataAdapter(comando);
            var tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }
    }
}
