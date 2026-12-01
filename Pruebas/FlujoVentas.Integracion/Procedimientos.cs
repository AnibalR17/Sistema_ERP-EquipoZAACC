using System.Data;
using System.Diagnostics;
using System.Reflection;
using Microsoft.Data.SqlClient;
using Sistema_ERP;
using Sistema_ERP.Clases;
using Sistema_ERP.Datos;

internal static partial class Program
{
    private sealed class ObservadorProcedimientos : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly IDisposable suscripcion;
        private readonly List<IDisposable> escuchas = [];
        private readonly HashSet<string> ejecutados = [];
        private readonly List<string> directos = [];
        internal ObservadorProcedimientos() => suscripcion = DiagnosticListener.AllListeners.Subscribe(this);
        public void OnNext(DiagnosticListener listener)
        {
            if (listener.Name == "SqlClientDiagnosticListener") escuchas.Add(listener.Subscribe(this, nombre => nombre.EndsWith("WriteCommandBefore", StringComparison.Ordinal)));
        }
        public void OnNext(KeyValuePair<string, object?> evento)
        {
            if (evento.Value?.GetType().GetProperty("Command")?.GetValue(evento.Value) is not SqlCommand comando) return;
            if (!new StackTrace().GetFrames().Any(f => f.GetMethod()?.DeclaringType?.Assembly == app)) return;
            lock (ejecutados)
            {
                ejecutados.Add(comando.CommandText);
                if (comando.CommandType != CommandType.StoredProcedure) directos.Add(comando.CommandText);
            }
        }
        internal void Verificar()
        {
            Igual(0, directos.Count, "Todo comando del programa usa CommandType.StoredProcedure");
            Igual(true, ejecutados.Count >= 100, "Se observaron al menos cien procedimientos diferentes en los flujos reales");
            Console.WriteLine($"OK: {ejecutados.Count} procedimientos distintos observados; cero comandos SQL directos del programa.");
        }
        public void OnCompleted() { }
        public void OnError(Exception error) => throw error;
        public void Dispose() { foreach (var escucha in escuchas) escucha.Dispose(); suscripcion.Dispose(); }
    }

    private static void ProbarCatalogosProcedimientos()
    {
        int c = CategoriaDatos.Agregar("Categoría procedimientos", "Prueba de CRUD");
        Igual(true, CategoriaDatos.ExisteNombre("Categoría procedimientos"), "Existe categoría devuelve bit");
        Igual(false, CategoriaDatos.ExisteNombre("Categoría procedimientos", c), "Excluir categoría existente");
        Igual(true, CategoriaDatos.Editar(c, "Categoría editada", "Actualizada"), "Actualizar categoría");
        Igual(true, CategoriaDatos.Desactivar(c, "Prueba de desactivación"), "Desactivar categoría");
        Igual(true, CategoriaDatos.Reactivar(c), "Reactivar categoría");
        var p = new Proveedor { NombreEmpresa = "Proveedor procedimientos", Rtn = "08011999123456", Contacto = "Contacto prueba", Telefono = "99991234", Correo = "procedimientos@example.com", Direccion = "Dirección prueba" };
        p.IdProveedor = ProveedorDatos.Agregar(p);
        Igual(true, ProveedorDatos.ExisteRtn(p.Rtn), "Existe RTN devuelve bit");
        Igual(false, ProveedorDatos.ExisteRtn(p.Rtn, p.IdProveedor), "Excluir proveedor existente");
        p.NombreEmpresa = "Proveedor procedimientos editado";
        Igual(true, ProveedorDatos.Editar(p), "Actualizar proveedor");
        Igual(true, ProveedorDatos.Desactivar(p.IdProveedor, "Prueba de desactivación"), "Desactivar proveedor");
        Igual(true, ProveedorDatos.Reactivar(p.IdProveedor), "Reactivar proveedor");
        var productoNuevo = new Producto { CodigoBarras = "SP-CRUD-001", Nombre = "Producto procedimientos", PrecioUnitario = 15m, IdCategoria = c, IdProveedor = p.IdProveedor };
        productoNuevo.IdProducto = ProductoDatos.Agregar(productoNuevo);
        Igual(true, ProductoDatos.ExisteCodigo(productoNuevo.CodigoBarras), "Existe código devuelve bit");
        Igual(false, ProductoDatos.ExisteCodigo(productoNuevo.CodigoBarras, productoNuevo.IdProducto), "Excluir producto existente");
        productoNuevo.PrecioUnitario = 16m;
        Igual(true, ProductoDatos.Editar(productoNuevo), "Actualizar producto");
        Igual(true, ProductoDatos.Desactivar(productoNuevo.IdProducto, "Prueba de desactivación"), "Desactivar producto");
        Igual(true, ProductoDatos.Reactivar(productoNuevo.IdProducto), "Reactivar producto");
        var clienteNuevo = new Cliente { Nombre = "Cliente procedimientos", Telefono = "99991235", Correo = "cliente.procedimientos@example.com" };
        clienteNuevo.IdCliente = ClienteDatos.Agregar(clienteNuevo);
        clienteNuevo.Nombre = "Cliente procedimientos editado";
        Igual(true, ClienteDatos.Editar(clienteNuevo), "Actualizar cliente con NOCOUNT ON");
        Igual(true, ClienteDatos.Desactivar(clienteNuevo.IdCliente, "Prueba de desactivación", usuario), "Desactivar cliente con NOCOUNT ON");
        Igual(false, ClienteDatos.Desactivar(clienteNuevo.IdCliente, "Prueba repetida", usuario), "Desactivación repetida no afecta filas");
        Igual(true, ClienteDatos.Reactivar(clienteNuevo.IdCliente), "Reactivar cliente con NOCOUNT ON");
        Igual(true, ClienteDatos.Listar(false).Rows.Count > 0, "Listar clientes activos");
        TiendaDatos.Agregar("SP-CRUD", "Tienda procedimientos", "Dirección prueba", "99991236");
        int t = TiendaDatos.Listar().AsEnumerable().Single(f => (string)f["Codigo"] == "SP-CRUD").Field<int>("id_tienda");
        Igual(true, TiendaDatos.Editar(t, "SP-CRUD", "Tienda editada", "Dirección prueba", "99991236"), "Actualizar tienda");
        Igual(true, TiendaDatos.Desactivar(t, "Prueba de desactivación"), "Desactivar tienda");
        Igual(true, TiendaDatos.Reactivar(t), "Reactivar tienda");
        Console.WriteLine("OK: CRUD de los cinco catálogos mediante los procedimientos de consultas2.sql, bits, exclusiones y filas afectadas.");
    }

    private static void ProbarPreparacionProcedimientos()
    {
        string temporal = "CodexERP_Preparacion_" + Guid.NewGuid().ToString("N");
        string? anterior = Environment.GetEnvironmentVariable("SISTEMA_ERP_CONNECTION_STRING");
        var destino = new SqlConnectionStringBuilder(cadena) { InitialCatalog = temporal };
        try
        {
            Environment.SetEnvironmentVariable("SISTEMA_ERP_CONNECTION_STRING", destino.ConnectionString);
            var preparar = app.GetType("Sistema_ERP.Datos.PreparacionBaseDatos")!.GetMethod("Asegurar", estaticos)!;
            bool Asegurar() => (bool)preparar.Invoke(null, new object[] { (Action<string>)(_ => { }) })!;
            Igual(true, Asegurar(), "Crear una base nueva instala los procedimientos");
            Igual(false, Asegurar(), "La preparación repetida es idempotente");
            using var cn = new SqlConnection(destino.ConnectionString); cn.Open();
            using var verificar = new SqlCommand("dbo.usp_Sistema_VerificarProcedimientos", cn) { CommandType = CommandType.StoredProcedure };
            verificar.ExecuteNonQuery();
            using (var quitar = new SqlCommand("DROP PROCEDURE dbo.usp_Producto_Listar", cn)) quitar.ExecuteNonQuery();
            Igual(true, Asegurar(), "La preparación repara un procedimiento ausente");
            verificar.ExecuteNonQuery();
            Console.WriteLine("OK: preparación de una base nueva, instalación automática, idempotencia y reparación de procedimientos faltantes.");
        }
        finally
        {
            Environment.SetEnvironmentVariable("SISTEMA_ERP_CONNECTION_STRING", anterior);
            SqlConnection.ClearAllPools();
            destino.InitialCatalog = "master";
            using var cn = new SqlConnection(destino.ConnectionString); cn.Open();
            using var borrar = new SqlCommand("IF DB_ID(@nombre) IS NOT NULL EXEC(N'ALTER DATABASE [" + temporal + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + temporal + "]');", cn);
            borrar.Parameters.AddWithValue("@nombre", temporal); borrar.ExecuteNonQuery();
        }
    }

    private static void ProbarOperacionesProcedimientos()
    {
        int p = ProductoDatos.Listar().AsEnumerable().Single(f => (string)f["codigo_barras"] == "SP-CRUD-001").Field<int>("id_producto");
        int destino = TiendaDatos.Listar().AsEnumerable().Single(f => (string)f["Codigo"] == "SP-CRUD").Field<int>("id_tienda");
        byte[] VersionCompra(int id) { using var datos = CompraDatos.Obtener(id); return (byte[])datos.Tables[0].Rows[0]["version_fila"]; }
        int compra = CompraDatos.Guardar(null, null, proveedor, tienda, "SP-COMPRA", DateTime.Today, "Prueba procedimientos", [new(p, 2, 5m)]);
        byte[] anterior = VersionCompra(compra);
        CompraDatos.Guardar(compra, anterior, proveedor, tienda, "SP-COMPRA", DateTime.Today, "Compra editada", [new(p, 3, 5m)]);
        Fallar(() => CompraDatos.Confirmar(compra, anterior));
        CompraDatos.Confirmar(compra, VersionCompra(compra));
        Igual(3, InventarioDatos.Existencias(tienda, "SP-CRUD-001").Rows[0].Field<int>("Existencia"), "Compra confirmada ingresa stock");
        CompraDatos.Anular(compra, VersionCompra(compra), "Reverso de prueba");
        Igual(0, InventarioDatos.Existencias(tienda, "SP-CRUD-001").Rows[0].Field<int>("Existencia"), "Anulación revierte stock");
        int stock = CompraDatos.Guardar(null, null, proveedor, tienda, "SP-STOCK", DateTime.Today, "Existencia para traspaso", [new(p, 5, 5m)]);
        CompraDatos.Confirmar(stock, VersionCompra(stock));
        var fila = InventarioDatos.Existencias(tienda, "SP-CRUD-001").Rows[0];
        InventarioDatos.GuardarMinimo(tienda, p, 2, (byte[])fila["version_fila"]);
        Fallar(() => InventarioDatos.GuardarMinimo(tienda, p, 3, (byte[])fila["version_fila"]));
        int traspaso = Ingresar.Traspaso(tienda, destino, usuario, "Prueba de traspaso", [new(p, 1, 16m)]);
        byte[] VersionTraspaso() => (byte[])TraspasoDatos.Listar().AsEnumerable().Single(f => f.Field<int>("id_traspaso") == traspaso)["version_fila"];
        Modificar.Traspaso(traspaso, VersionTraspaso(), tienda, destino, usuario, "Solicitud editada", [new(p, 1, 16m)]);
        foreach (string estado in new[] { "APROBADO", "EN_TRANSITO", "RECIBIDO" })
            Modificar.ResolverTraspaso(traspaso, VersionTraspaso(), usuario, estado, "Prueba " + estado);
        Igual(4, InventarioDatos.Existencias(tienda, "SP-CRUD-001").Rows[0].Field<int>("Existencia"), "Traspaso descuenta origen");
        Igual(1, InventarioDatos.Existencias(destino, "SP-CRUD-001").Rows[0].Field<int>("Existencia"), "Traspaso ingresa destino");
        Igual(true, TraspasoDatos.Detalle(traspaso).Rows.Count == 1 && TraspasoDatos.Historial(traspaso).Rows.Count >= 3, "Detalle e historial del traspaso");
        foreach (var tipo in new[] { TipoDirectorio.Clientes, TipoDirectorio.Empleados, TipoDirectorio.Proveedores })
        {
            string nombre = "Directorio procedimientos " + tipo;
            DirectorioDatos.Agregar(tipo, nombre, "99991237", "", "SP-DIR", "Dirección prueba", "Contacto prueba", tienda);
            int id = DirectorioDatos.Listar(tipo).AsEnumerable().Single(f => (string)f["Nombre"] == nombre).Field<int>("Id");
            Igual(true, DirectorioDatos.Editar(tipo, id, nombre + " editado", "99991237", "", "SP-DIR", "Dirección editada", "Contacto editado", tienda), "Editar directorio " + tipo);
            Igual(true, DirectorioDatos.Desactivar(tipo, id, "Prueba de desactivación"), "Desactivar directorio " + tipo);
            Igual(true, DirectorioDatos.Reactivar(tipo, id), "Reactivar directorio " + tipo);
        }
        Console.WriteLine("OK: compras editadas, confirmadas y anuladas, concurrencia, mínimos, traspasos completos y CRUD del directorio mediante procedimientos.");
    }

    private static void ProbarAccesoProcedimientos()
    {
        var sesion = app.GetType("Sistema_ERP.SesionActual")!.GetProperty("Usuario", estaticos)!;
        object original = sesion.GetValue(null)!;
        try
        {
            DirectorioDatos.Agregar(TipoDirectorio.Empleados, "Operador procedimientos", "99991238", "", "SP-ACCESO", "", "", tienda);
            int empleado = DirectorioDatos.Listar(TipoDirectorio.Empleados).AsEnumerable().Single(f => (string)f["Identificador"] == "SP-ACCESO").Field<int>("Id");
            int administrador = SeguridadDatos.Listar(TipoSeguridad.Roles, false).AsEnumerable().Single(f => (string)f["Primero"] == "ADMINISTRADOR").Field<int>("Id");
            int id = SeguridadDatos.Guardar(TipoSeguridad.Usuarios, null, null, "operador.sp", "", "", empleado, "Temporal-SP-123!", [administrador]);
            object primerResultado = Invocar("AccesoDatos", "Ingresar", "operador.sp", "Temporal-SP-123!")!;
            object primerAcceso = Prop(primerResultado, "Usuario");
            Igual(true, (bool)Prop(primerAcceso, "CambiarClave"), "El acceso inicial exige cambio de clave");
            Invocar("AccesoDatos", "CambiarClave", primerAcceso, "Temporal-SP-123!", "Segura-SP-456!");
            object resultado = Invocar("AccesoDatos", "Ingresar", "operador.sp", "Segura-SP-456!")!;
            object acceso = Prop(resultado, "Usuario");
            Igual(true, (bool)Invocar("AccesoDatos", "Vigente", acceso)!, "La sesión de contraseña está vigente");
            sesion.SetValue(null, acceso);
            Igual(false, (bool)Invocar("PasskeyDatos", "ValidarClaveActual", acceso, "Incorrecta-SP-789!")!, "Rechazar clave incorrecta");
            Igual(true, (bool)Invocar("PasskeyDatos", "ValidarClaveActual", acceso, "Segura-SP-456!")!, "Confirmar clave antes de guardar credencial");
            Invocar("PasskeyDatos", "IdentidadActual", acceso);
            byte[] credencial = [1, 2, 3, 4, 5], publica = [6, 7, 8], handle = [9, 10, 11];
            object registro = Activator.CreateInstance(app.GetType("Sistema_ERP.RegistroPasskey")!, BindingFlags.Instance | BindingFlags.NonPublic, null, [credencial, publica, handle, 0u], null)!;
            Igual(true, (bool)Invocar("PasskeyDatos", "CredencialDisponible", credencial)!, "Credencial nueva disponible");
            Invocar("PasskeyDatos", "Guardar", acceso, registro, "Credencial de prueba de datos");
            Igual(true, (bool)Invocar("PasskeyDatos", "UserHandlePertenece", credencial, handle)!, "Handle almacenado pertenece a la credencial");
            Invocar("PasskeyDatos", "Listar", acceso);
            object cuenta = Invocar("PasskeyDatos", "CargarParaLogin", "operador.sp")!;
            object clave = ((System.Collections.IEnumerable)cuenta.GetType().GetProperty("Credenciales", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(cuenta)!).Cast<object>().Single();
            object final = Invocar("PasskeyDatos", "FinalizarLogin", cuenta, clave, 1u)!;
            object accesoPasskey = Prop(final, "Usuario");
            Igual(true, (bool)Invocar("AccesoDatos", "Vigente", accesoPasskey)!, "La persistencia del acceso por passkey genera sesión con GUID de seguridad");
            Invocar("PasskeyDatos", "Revocar", acceso, credencial);
            Invocar("PasskeyDatos", "RegistrarFalloLogin", id, "operador.sp");
            Invocar("AccesoDatos", "Cerrar", accesoPasskey);
            Igual(false, (bool)Invocar("AccesoDatos", "Vigente", accesoPasskey)!, "El cierre revoca la sesión");
            Console.WriteLine("OK: acceso, cambio de contraseña, bloqueo, sesiones y persistencia de passkeys mediante procedimientos, sin requerir un autenticador físico.");
        }
        finally { sesion.SetValue(null, original); }
    }
}
