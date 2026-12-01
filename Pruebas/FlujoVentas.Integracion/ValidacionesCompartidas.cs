using System.Data;
using System.Reflection;
using Microsoft.Data.SqlClient;
using Sistema_ERP;

internal static partial class Program
{
    private static void ProbarValidacionesCompartidas()
    {
        int comprobaciones = 0;
        void Comprobar(bool condicion, string contexto) { Igual(true, condicion, contexto); comprobaciones++; }
        void Rechazar(Action accion, string contexto, string? campo = null, Type? error = null)
        {
            try { accion(); }
            catch (Exception ex)
            {
                Comprobar((error ?? typeof(ArgumentException)).IsInstanceOfType(ex), contexto + ": tipo de error");
                if (campo is not null)
                    Comprobar((string?)ex.GetType().GetProperty("Campo", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(ex) == campo,
                        contexto + ": campo para corregir");
                return;
            }
            throw new Exception("Se omitió una validación compartida: " + contexto);
        }

        foreach (var (codigo, nombre, precio, categoria, proveedor, campo) in new (string, string, decimal, int, int, string)[]
        {
            ("", "Producto", 1m, 1, 1, "CodigoBarras"),
            (new string('A', 51), "Producto", 1m, 1, 1, "CodigoBarras"),
            ("000123", "AB", 1m, 1, 1, "Nombre"),
            ("000123", new string('A', 151), 1m, 1, 1, "Nombre"),
            ("000123", "Producto", 0m, 1, 1, "PrecioUnitario"),
            ("000123", "Producto", 1.001m, 1, 1, "PrecioUnitario"),
            ("000123", "Producto", 100000000m, 1, 1, "PrecioUnitario"),
            ("000123", "Producto", 1m, 0, 1, "IdCategoria"),
            ("000123", "Producto", 1m, 1, -1, "IdProveedor")
        })
        {
            Rechazar(() => Invocar("GuardarProductoValidacion", "Captura", codigo, nombre, precio, categoria, proveedor), "captura de producto", campo);
            var producto = new Producto { CodigoBarras = codigo, Nombre = nombre, PrecioUnitario = precio, IdCategoria = categoria, IdProveedor = proveedor };
            Rechazar(producto.Validar, "modelo de producto", campo);
            Rechazar(() => CargaMasivaDatos.ImportarProductos([new(codigo, nombre, precio, 0, categoria, proveedor)]), "importación antes de SQL", campo);
        }
        new Producto { CodigoBarras = "000123", Nombre = "Producto", PrecioUnitario = 99999999.99m, IdCategoria = 1, IdProveedor = 1 }.Validar();
        Comprobar(true, "Se conserva el precio máximo decimal 10,2 del producto");

        const decimal maximo = 9999999999999999.99m;
        foreach (decimal costo in new[] { -1m, 0m, 1.001m, maximo + .01m })
        {
            Rechazar(() => Invocar("RegistrarImporteValidacion", "Validar", costo), "importe fuera de rango");
            Rechazar(() => Invocar("AgregarLineaCompraValidacion", "Subtotal", 1, costo), "importe en edición de compra");
            Rechazar(() => Invocar("GuardarCompraValidacion", "Validar", 1, 1, "FAC-1", "", new LineaCompra[] { new(1, 1, costo) }), "importe al guardar compra");
            Rechazar(() => Invocar("RegistrarAbonoApartadoValidacion", "Validar", 1, costo, 10m, true, ""), "importe en abono", "Monto");
        }
        Invocar("GuardarCompraValidacion", "Validar", 1, 1, "FAC-1", "", new LineaCompra[] { new(1, 1, maximo) });
        Comprobar(true, "La compra admite exactamente el límite decimal 18,2");
        Rechazar(() => Invocar("GuardarCompraValidacion", "Validar", 1, 1, "FAC-1", "", new LineaCompra[] { new(1, 1, maximo), new(2, 1, .01m) }), "acumulación del total de compra");
        Rechazar(() => Invocar("GuardarCompraValidacion", "Captura", false, 0, 1), "selección de compra con identificador cero");
        Rechazar(() => Invocar("GuardarTraspasoValidacion", "Validar", 1, 2, "", new LineaTraspaso[] { new(1, 1, .001m) }), "precisión del precio de traspaso");
        Invocar("GuardarTraspasoValidacion", "Validar", 1, 2, "", new LineaTraspaso[] { new(1, 1, 0m) });
        Comprobar(true, "Un traspaso conserva su precio de referencia opcional en cero");

        using var productos = new DataTable();
        productos.Columns.Add("id_producto", typeof(int)); productos.Columns.Add("Disponible", typeof(int));
        productos.Rows.Add(1, 5);
        foreach (int unidades in new[] { -1, 0, 6 })
        {
            Rechazar(() => Invocar("AgregarProductoVentaValidacion", "Cantidad", unidades, 0, 5), "cantidad de venta");
            Rechazar(() => Invocar("AgregarProductoApartadoValidacion", "Validar", productos.DefaultView[0], unidades, 0), "cantidad de apartado");
        }
        Comprobar((int)Invocar("AgregarProductoVentaValidacion", "Cantidad", 3, 2, 5)! == 5, "La cantidad puede alcanzar la existencia exacta");

        Array DetalleVenta(params (int Producto, int Cantidad, decimal Precio, decimal Isv)[] valores)
        {
            Type tipo = app.GetType("Sistema_ERP.LineaVenta")!;
            var resultado = Array.CreateInstance(tipo, valores.Length);
            for (int i = 0; i < valores.Length; i++)
            {
                var valor = valores[i];
                object linea = Activator.CreateInstance(tipo, [valor.Producto, valor.Cantidad, valor.Precio])!;
                tipo.GetProperty("TasaIsv")!.SetValue(linea, valor.Isv);
                resultado.SetValue(linea, i);
            }
            return resultado;
        }
        foreach (Array detalle in new[]
        {
            DetalleVenta(), DetalleVenta((1, 0, 1m, 15m)), DetalleVenta((1, 1, .001m, 15m)),
            DetalleVenta((1, 1, 1m, 10m)), DetalleVenta((1, 1, 1m, 15m), (1, 2, 1m, 15m))
        })
        {
            Rechazar(() => Invocar("CrearApartadoValidacion", "Validar", 1, detalle), "detalle común de apartado");
            Rechazar(() => Invocar("EmitirVentaValidacion", "Validar", 1, 1, 1, 10m, "", "", detalle), "detalle común de venta");
        }

        foreach (string referencia in new[] { "", "0000", new string('A', 101) })
        {
            Rechazar(() => Invocar("RegistrarPagoValidacion", "Validar", false, referencia), "referencia de pago manual");
            Rechazar(() => Invocar("RegistrarAbonoApartadoValidacion", "Validar", 1, 1m, 5m, false, referencia), "referencia de abono", "Referencia");
        }
        Invocar("RegistrarAbonoApartadoValidacion", "Validar", 1, 1m, 5m, true, "0000");
        Comprobar(true, "El efectivo conserva la generación automática de referencias");
        Rechazar(() => Invocar("EntregarApartadoValidacion", "Captura", 1, 5m, 5m, true, "", 5.001m), "precisión del efectivo en entrega");

        foreach (string motivo in new[] { "", "0000", new string('A', 501) })
        {
            Rechazar(() => Invocar("RegistrarMotivoValidacion", "Validar", motivo), "motivo común");
            Rechazar(() => Invocar("AnularCompraValidacion", "Motivo", motivo), "motivo para anular compra");
        }
        Invocar("AnularCompraValidacion", "Motivo", new string('A', 301));
        Rechazar(() => Invocar("DesactivarRegistroValidacion", "Validar", 1, new string('A', 301)), "límite particular de desactivación");
        Invocar("ResolverTraspasoValidacion", "Validar", 1, new byte[8], "APROBADO", "");
        Rechazar(() => Invocar("ResolverTraspasoValidacion", "Validar", 1, new byte[8], "RECHAZADO", ""), "motivo obligatorio al rechazar traspaso");
        Rechazar(() => Invocar("GuardarPermisoValidacion", "Captura", new string('A', 51), "CONSULTAR", "Descripción"), "captura completa de permisos");
        Rechazar(() => Invocar("CambiarClaveValidacion", "Confirmacion", "corta", "corta"), "confirmación con política de nueva contraseña");

        foreach (var (desde, hasta) in new[] { (new DateTime(2026, 2, 2), new DateTime(2026, 2, 1)), (DateTime.Today, DateTime.MaxValue) })
        {
            Rechazar(() => Invocar("ConsultarHistorialValidacion", "Fechas", desde, hasta), "fechas comunes");
            Rechazar(() => Invocar("ConsultarHistorialValidacion", "Compras", "", desde, hasta), "fechas en compras");
            Rechazar(() => Invocar("ConsultarInventarioValidacion", "Fechas", desde, hasta), "fechas en inventario");
        }
        Invocar("ConsultarHistorialValidacion", "Compras", "", null, null);
        Comprobar(true, "Las fechas de historial siguen siendo opcionales");
        Invocar("GuardarMinimoInventarioValidacion", "VersionActual", new byte[] { 1, 2 }, new byte[] { 1, 2 });
        Rechazar(() => Invocar("GuardarMinimoInventarioValidacion", "VersionActual", null, new byte[] { 1 }), "versión de un inventario eliminado", error: typeof(InvalidOperationException));

        Comprobar((bool)Invocar("IniciarSesionValidacion", "Credenciales", "admin", "admin")!, "La clave temporal sigue permitida al autenticar");
        Rechazar(() => Invocar("IniciarSesionValidacion", "Usuario", "ab"), "usuario corto en la captura");
        Comprobar(!(bool)Invocar("IniciarSesionValidacion", "Credenciales", "ab", "admin")!, "Acceso a datos aplica la misma longitud de usuario");
        foreach (var conexion in new[]
        {
            new SqlConnectionStringBuilder { InitialCatalog = "ERP", IntegratedSecurity = true },
            new SqlConnectionStringBuilder { DataSource = "servidor", InitialCatalog = "master", IntegratedSecurity = true },
            new SqlConnectionStringBuilder { DataSource = "servidor", InitialCatalog = "ERP", UserID = "usuario" }
        }) Rechazar(() => Invocar("ConfigurarConexionValidacion", "Validar", conexion), "configuración de conexión sin abrir SQL", error: typeof(InvalidOperationException));
        Invocar("ConfigurarConexionValidacion", "Validar", new SqlConnectionStringBuilder { DataSource = "servidor", InitialCatalog = "ERP", IntegratedSecurity = true });
        Comprobar(true, "Una conexión de Windows no exige credenciales SQL");

        using var permisos = new DataTable();
        permisos.Columns.Add("Id", typeof(int)); permisos.Columns.Add("Modulo"); permisos.Columns.Add("Accion"); permisos.Columns.Add("activo", typeof(bool));
        permisos.Rows.Add(1, "VENTAS", "CONSULTAR", true); permisos.Rows.Add(2, "VENTAS", "GESTIONAR", true);
        permisos.Rows.Add(3, "COMPRAS", "GESTIONAR", true); permisos.Rows.Add(4, "COMPRAS", "CONSULTAR", false);
        var incluidos = (HashSet<int>)Invocar("AsignarPermisoRolValidacion", "IncluirCreados", permisos, Array.Empty<int>(), new[] { 2, 3 })!;
        Comprobar(incluidos.SetEquals([1, 2]), "Los permisos nuevos requieren una consulta activa del mismo módulo");
        Type tipoPermiso = app.GetType("Sistema_ERP.PermisoAsignable")!;
        var catalogo = Array.CreateInstance(tipoPermiso, permisos.Rows.Count);
        for (int i = 0; i < permisos.Rows.Count; i++)
        {
            DataRow fila = permisos.Rows[i];
            catalogo.SetValue(Activator.CreateInstance(tipoPermiso, [fila["Id"], fila["Modulo"], fila["Accion"], "", fila["activo"]]), i);
        }
        var seleccionados = new HashSet<int>();
        Comprobar(Invocar("AsignarPermisoRolValidacion", "SeleccionarModulo", catalogo, seleccionados) is string
            && seleccionados.SetEquals([1, 2]), "Una consulta de otro módulo no habilita gestionar compras");
        object plantilla = Activator.CreateInstance(app.GetType("Sistema_ERP.PlantillaPermisos")!,
            ["PRUEBA", "Prueba", "Descripción", new[] { "VENTAS", "COMPRAS" }, new[] { "VENTAS", "COMPRAS" }])!;
        object preset = Invocar("AplicarPresetPermisosValidacion", "Seleccionar", plantilla, catalogo)!;
        var elegidos = (Array)preset.GetType().GetField("Item1")!.GetValue(preset)!;
        Comprobar(elegidos.Cast<object>().Select(p => (int)tipoPermiso.GetProperty("Id")!.GetValue(p)!).ToHashSet().SetEquals([1, 2]),
            "El preset aplica el mismo requisito de consulta activa");
        Console.WriteLine($"OK: {comprobaciones} comprobaciones de reglas compartidas entre captura, modelos, compras, pagos, importación y consultas, sin SQL.");
    }
}
