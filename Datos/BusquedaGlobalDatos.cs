using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;
using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal sealed record ResultadoBusqueda(string Tipo, int Id, string Nombre, string Detalle, string Pantalla, int? Tienda);
internal sealed record DestinoBusqueda(string Nombre, string Pantalla, string Palabras);

internal static class BusquedaGlobalDatos
{
    internal const int limitePorTipo = 10;
    internal static readonly DestinoBusqueda[] destinos = [
        new("Inicio", "Inicio", "resumen dashboard"),
        new("Punto de venta", "Punto de Venta", "ventas facturas facturación pagos recibos"),
        new("Inventario y movimientos", "Inventario y movimientos", "stock existencias mínimos notificaciones alertas"),
        new("Compras", "Compras", "facturas proveedores pedidos"),
        new("Proveedores", "Proveedores", "empresas RTN contactos"),
        new("Traspasos", "Traspasos", "solicitudes envíos recepciones transferencias tiendas"),
        new("Validación de traspasos", "Validacion", "aprobar rechazar solicitudes"),
        new("Carga masiva", "Carga masiva", "importar Excel plantilla productos"),
        new("Catálogo de productos", "Catalogo", "categorías precios códigos barras"),
        new("Apartados y devoluciones", "Apartados y devoluciones", "reservas abonos entregas reembolsos"),
        new("Directorio", "Directorio y roles", "clientes proveedores empleados contactos"),
        new("Usuarios, roles y permisos", "Usuarios, roles y permisos", "seguridad acceso cuentas"),
        new("Configuración y auditoría", "Configuración y auditoría", "tiendas sucursales facturación CAI bitácora configuración")
    ];

    private sealed record Fuente(string Tipo, string Pantalla, string ProcedimientoBusqueda, string ProcedimientoDetalle);

    internal static bool PuedeVer(PermisosUsuario permisos, string pantalla) =>
        AutorizacionDatos.ModuloPantalla(pantalla) is not string modulo || permisos.Puede(modulo);

    internal static IReadOnlyList<ResultadoBusqueda> Buscar(string texto, int? tienda = null, CancellationToken cancelacion = default)
    {
        texto = texto.Trim();
        BuscarContenidoValidacion.Validar(texto, tienda);
        cancelacion.ThrowIfCancellationRequested();
        using var conexion = Conexion.AbrirConexion();
        var permisos = AutorizacionDatos.Obtener(conexion);
        if (texto.Length < 2) return [];
        var resultados = destinos.Where(d => PuedeVer(permisos, d.Pantalla) &&
            CultureInfo.InvariantCulture.CompareInfo.IndexOf(d.Nombre + " " + d.Palabras, texto,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
            .Select(d => new ResultadoBusqueda("Módulo", 0, d.Nombre, "Abrir módulo", d.Pantalla, tienda)).ToList();
        var fuentes = Fuentes(permisos);
        foreach (var fuente in fuentes)
        {
            cancelacion.ThrowIfCancellationRequested();
            using var comando = Procedimientos.Crear(fuente.ProcedimientoBusqueda, conexion);
            comando.Parameters.Add("@buscar", SqlDbType.NVarChar, 150).Value = texto;
            comando.Parameters.Add("@limite", SqlDbType.Int).Value = limitePorTipo;
            comando.Parameters.Add("@tienda", SqlDbType.Int).Value = (object?)tienda ?? DBNull.Value;
            using var registro = cancelacion.Register(comando.Cancel);
            try
            {
                using var lector = comando.ExecuteReader();
                while (lector.Read())
                {
                    cancelacion.ThrowIfCancellationRequested();
                    resultados.Add(new(fuente.Tipo, lector.GetInt32(0), lector.GetString(1), lector.GetString(2),
                        fuente.Pantalla, lector.IsDBNull(3) ? null : lector.GetInt32(3)));
                }
            }
            catch (SqlException) when (cancelacion.IsCancellationRequested) { throw new OperationCanceledException(cancelacion); }
        }
        cancelacion.ThrowIfCancellationRequested();
        var actuales = AutorizacionDatos.Obtener(conexion);
        return resultados.Where(r => PuedeVer(actuales, r.Pantalla)).ToArray();
    }

    internal static DataSet ObtenerDetalle(ResultadoBusqueda resultado)
    {
        BuscarContenidoValidacion.Detalle(resultado.Id);
        using var conexion = Conexion.AbrirConexion();
        var fuente = Fuentes(AutorizacionDatos.Obtener(conexion)).SingleOrDefault(f => f.Tipo == resultado.Tipo)
            ?? throw new UnauthorizedAccessException("No tienes permiso para consultar este resultado.");
        DataSet datos;
        if (fuente.Tipo == "Compra") datos = CompraDatos.Obtener(resultado.Id);
        else if (fuente.Tipo == "Apartado") datos = ApartadoDatos.Obtener(resultado.Id);
        else if (fuente.Tipo == "Devolución") datos = DevolucionDatos.Obtener(resultado.Id);
        else
        {
            using var comando = Procedimientos.Crear(fuente.ProcedimientoDetalle, conexion);
            comando.Parameters.Add("@id", SqlDbType.Int).Value = resultado.Id;
            comando.Parameters.Add("@tienda", SqlDbType.Int).Value = (object?)resultado.Tienda ?? DBNull.Value;
            using var adaptador = new SqlDataAdapter(comando);
            datos = new DataSet(); adaptador.Fill(datos);
        }
        if (fuente.Tipo == "Traspaso")
        {
            datos.Tables.Add(TraspasoDatos.Detalle(resultado.Id));
            datos.Tables.Add(TraspasoDatos.Historial(resultado.Id));
        }
        if (datos.Tables.Count == 0 || datos.Tables[0].Rows.Count == 0)
        { datos.Dispose(); throw new InvalidOperationException("El registro ya no está disponible. Vuelve a buscar."); }
        if (!PuedeVer(AutorizacionDatos.Obtener(conexion), fuente.Pantalla))
        { datos.Dispose(); throw new UnauthorizedAccessException("El permiso para consultar este contenido fue retirado."); }
        return datos;
    }

    private static List<Fuente> Fuentes(PermisosUsuario permisos)
    {
        var fuentes = new List<Fuente>();
        void Agregar(Fuente fuente) { if (PuedeVer(permisos, fuente.Pantalla)) fuentes.Add(fuente); }
        string proveedores = permisos.Puede(Modulos.proveedores) ? "Proveedores" : "Directorio y roles";
        string traspasos = permisos.Puede(Modulos.validacion) ? "Validacion" : "Traspasos";
        Agregar(new("Producto", "Catalogo", "dbo.usp_Busqueda_Fuente1", "dbo.usp_Busqueda_Detalle1"));
        Agregar(new("Categoría", "Catalogo", "dbo.usp_Busqueda_Fuente2", "dbo.usp_Busqueda_Detalle2"));
        Agregar(new("Proveedor", proveedores, "dbo.usp_Busqueda_Fuente3", "dbo.usp_Busqueda_Detalle3"));
        Agregar(new("Cliente", "Directorio y roles", "dbo.usp_Busqueda_Fuente4", "dbo.usp_Busqueda_Detalle4"));
        Agregar(new("Empleado", "Directorio y roles", "dbo.usp_Busqueda_Fuente5", "dbo.usp_Busqueda_Detalle5"));
        Agregar(new("Tienda", "Configuración y auditoría", "dbo.usp_Busqueda_Fuente6", "dbo.usp_Busqueda_Detalle6"));
        Agregar(new("Compra", "Compras", "dbo.usp_Busqueda_Fuente7", "dbo.usp_Compra_Obtener"));
        Agregar(new("Venta", "Punto de Venta", "dbo.usp_Busqueda_Fuente8", "dbo.usp_Busqueda_Detalle8"));
        Agregar(new("Apartado", "Apartados y devoluciones", "dbo.usp_Busqueda_Fuente9", "dbo.usp_Apartado_Obtener"));
        Agregar(new("Devolución", "Apartados y devoluciones", "dbo.usp_Busqueda_Fuente10", "dbo.usp_Devolucion_Obtener"));
        Agregar(new("Traspaso", traspasos, "dbo.usp_Busqueda_Fuente11", "dbo.usp_Busqueda_Detalle11"));
        Agregar(new("Existencia", "Inventario y movimientos", "dbo.usp_Busqueda_Fuente12", "dbo.usp_Busqueda_Detalle12"));
        Agregar(new("Usuario", "Usuarios, roles y permisos", "dbo.usp_Busqueda_Fuente13", "dbo.usp_Busqueda_Detalle13"));
        Agregar(new("Rol", "Usuarios, roles y permisos", "dbo.usp_Busqueda_Fuente14", "dbo.usp_Busqueda_Detalle14"));
        Agregar(new("Permiso", "Usuarios, roles y permisos", "dbo.usp_Busqueda_Fuente15", "dbo.usp_Busqueda_Detalle15"));
        return fuentes;
    }
}
