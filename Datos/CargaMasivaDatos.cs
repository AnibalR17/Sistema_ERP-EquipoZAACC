using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;
using System.Data;

namespace Sistema_ERP;

public record ProductoImportado(
    string CodigoBarras, string Nombre, decimal Precio, int StockInicial, int IdCategoria, int IdProveedor, int FilaExcel = 0);

public static class CargaMasivaDatos
{
    private const int uniqueIndex = 2601;
    private const int uniqueConstraint = 2627;

    public static string NormalizarRtn(string? rtn) =>
        (rtn ?? "").Replace("-", "").Replace(" ", "").Trim();

    public static HashSet<string> CodigosExistentes()
    {
        var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using SqlConnection conexion = Conexion.AbrirConexion();
        AutorizacionDatos.Exigir(conexion, Modulos.cargaMasiva);
        using var comando = Procedimientos.Crear("dbo.usp_CargaMasiva_CodigosExistentes", conexion);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read()) codigos.Add(lector.GetString(0).Trim());
        return codigos;
    }

    public static Dictionary<string, int> MapaCategorias()
    {
        var mapa = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        using SqlConnection conexion = Conexion.AbrirConexion();
        AutorizacionDatos.Exigir(conexion, Modulos.cargaMasiva);
        using var comando = Procedimientos.Crear("dbo.usp_CargaMasiva_MapaCategorias", conexion);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read()) mapa[lector.GetString(1).Trim()] = lector.GetInt32(0);
        return mapa;
    }

    public static Dictionary<string, int> MapaProveedoresPorRtn()
    {
        var mapa = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        using SqlConnection conexion = Conexion.AbrirConexion();
        AutorizacionDatos.Exigir(conexion, Modulos.cargaMasiva);
        using var comando = Procedimientos.Crear("dbo.usp_CargaMasiva_MapaProveedoresPorRtn", conexion);
        using SqlDataReader lector = comando.ExecuteReader();
        while (lector.Read())
        {
            string rtn = NormalizarRtn(lector.GetString(1));
            if (rtn.Length == 0) continue;
            ImportarProductosValidacion.ProveedorUnico(mapa.TryAdd(rtn, lector.GetInt32(0)));
        }
        return mapa;
    }

    public static int ImportarProductos(IReadOnlyList<ProductoImportado> productos, int? tienda = null, string? archivo = null, byte[]? hash = null)
    {
        if (productos.Count == 0) return 0;
        ImportarProductosValidacion.Validar(productos, tienda);

        using SqlConnection conexion = Conexion.AbrirConexion();
        using SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            int usuario = AutorizacionDatos.Exigir(conexion, Modulos.cargaMasiva, gestionar: true, transaccion: transaccion);
            FlujoVentaDatos.Ejecutar(conexion, transaccion, "dbo.usp_CargaMasiva_ImportarProductos", ("@usuario", usuario), ("@tienda", tienda ?? 0), ("@conStock", productos.Any(p => p.StockInicial > 0)));
            int? importacion = archivo != null && hash is { Length: 32 } ? FlujoVentaDatos.Id(conexion, transaccion, "dbo.usp_CargaMasiva_ImportarProductos_2", ("@archivo", Path.GetFileName(archivo)), ("@hash", hash), ("@usuario", usuario)) : null;
            using var comando = Procedimientos.Crear("dbo.usp_CargaMasiva_ImportarProductos_3", conexion, transaccion);
            comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
            var codigo = comando.Parameters.Add("@codigo", SqlDbType.NVarChar, 50);
            var nombre = comando.Parameters.Add("@nombre", SqlDbType.NVarChar, 150);
            var precio = comando.Parameters.Add("@precio", SqlDbType.Decimal);
            precio.Precision = 10;
            precio.Scale = 2;
            var cat = comando.Parameters.Add("@idCategoria", SqlDbType.Int);
            var prov = comando.Parameters.Add("@idProveedor", SqlDbType.Int);

            int fila = 1;
            foreach (ProductoImportado p in productos)
            {
                codigo.Value = p.CodigoBarras;
                nombre.Value = p.Nombre;
                precio.Value = p.Precio;
                cat.Value = p.IdCategoria;
                prov.Value = p.IdProveedor;
                int producto = Convert.ToInt32(comando.ExecuteScalar());
                if (p.StockInicial > 0) FlujoVentaDatos.Ejecutar(conexion, transaccion, "dbo.usp_CargaMasiva_ImportarProductos_4", ("@tienda", tienda!.Value), ("@producto", producto), ("@cantidad", p.StockInicial), ("@usuario", usuario));
                if (importacion.HasValue) FlujoVentaDatos.Ejecutar(conexion, transaccion, "dbo.usp_CargaMasiva_ImportarProductos_5", ("@id", importacion.Value), ("@fila", p.FilaExcel > 1 ? p.FilaExcel : ++fila), ("@json", System.Text.Json.JsonSerializer.Serialize(p)), ("@producto", producto));
            }
            if (importacion.HasValue) FlujoVentaDatos.Ejecutar(conexion, transaccion, "dbo.usp_CargaMasiva_ImportarProductos_6", ("@id", importacion.Value));
            transaccion.Commit();
            return productos.Count;
        }
        catch (SqlException ex) when (ex.Number is uniqueIndex or uniqueConstraint)
        {
            throw new InvalidOperationException(
                "Se encontró un código de barras duplicado durante la importación. No se guardó ningún producto.", ex);
        }
    }
}
