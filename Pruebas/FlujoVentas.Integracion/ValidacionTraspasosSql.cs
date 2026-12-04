using System.Data;
using Microsoft.Data.SqlClient;
using Sistema_ERP;
using Sistema_ERP.Clases;

internal static partial class Program
{
    private static void ProbarValidacionTraspasosSql()
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(new SqlConnectionStringBuilder(cadena).InitialCatalog, "^CodexERP_Prueba_[a-f0-9]{32}$"))
            throw new InvalidOperationException("Estas pruebas solo pueden ejecutarse en la base temporal.");
        int comprobaciones = 0;
        void Comprobar(bool condicion, string caso) { Igual(true, condicion, caso); comprobaciones++; }
        void Rechazar(Action accion, string mensaje, string caso)
        {
            try { accion(); }
            catch (Exception ex) when (ex is SqlException or ArgumentException or InvalidOperationException)
            { Comprobar(ex.Message.Contains(mensaje, StringComparison.OrdinalIgnoreCase), caso + ": " + ex.Message); return; }
            throw new Exception("Se aceptó una operación inválida: " + caso);
        }
        TiendaDatos.Agregar("VAL-ORIGEN", "Origen de validación", "", "");
        TiendaDatos.Agregar("VAL-DESTINO", "Destino de validación", "", "");
        var tiendas = TiendaDatos.Listar();
        int origen = tiendas.AsEnumerable().Single(r => (string)r["Codigo"] == "VAL-ORIGEN").Field<int>("id_tienda");
        int destino = tiendas.AsEnumerable().Single(r => (string)r["Codigo"] == "VAL-DESTINO").Field<int>("id_tienda");
        CargaMasivaDatos.ImportarProductos([
            new("VAL-SALDO", "Producto con saldo de validación", 10m, 5, categoria, proveedor),
            new("VAL-CERO", "Producto sin saldo de validación", 10m, 0, categoria, proveedor)
        ], origen);
        var productos = ProductoDatos.Listar();
        int saldo = productos.AsEnumerable().Single(r => (string)r["codigo_barras"] == "VAL-SALDO").Field<int>("id_producto");
        int cero = productos.AsEnumerable().Single(r => (string)r["codigo_barras"] == "VAL-CERO").Field<int>("id_producto");
        int Crear(params LineaTraspaso[] lineas) => Ingresar.Traspaso(origen, destino, usuario, "Prueba de disponibilidad", lineas);
        int Conteo() => Convert.ToInt32(Tabla("SELECT COUNT(*) FROM dbo.Traspaso").Rows[0][0]);
        byte[] Version(int id) => (byte[])TraspasoDatos.Listar().AsEnumerable().Single(r => r.Field<int>("id_traspaso") == id)["version_fila"];
        DataRow Inventario(int t) => InventarioDatos.Existencias(t, "VAL-SALDO").Rows[0];
        int inicial = Conteo();
        Rechazar(() => Crear(new LineaTraspaso(saldo, 0, 1m)), "positivas", "Cantidad cero");
        Rechazar(() => Crear(new LineaTraspaso(saldo, -1, 1m)), "positivas", "Cantidad negativa");
        Rechazar(() => Crear(new LineaTraspaso(cero, 1, 1m)), "existencias", "Producto sin existencias");
        Rechazar(() => Ingresar.Traspaso(destino, origen, usuario, "Sin fila de inventario", [new(saldo, 1, 1m)]), "existencias", "La existencia en otra tienda no cuenta como saldo de origen");
        Rechazar(() => Crear(new LineaTraspaso(saldo, 6, 1m)), "existencias", "Cantidad superior al saldo físico");
        Rechazar(() => Crear(new LineaTraspaso(saldo, 1, 1m), new LineaTraspaso(cero, 1, 1m)), "existencias", "Fallo en la segunda línea revierte todo el documento");
        Comprobar(Conteo() == inicial, "Las solicitudes rechazadas no dejan cabeceras");
        Comprobar(Inventario(origen).Field<int>("Existencia") == 5 && Inventario(origen).Field<int>("Reservado") == 0,
            "Los rechazos no modifican el inventario");
        int solicitud = Crear(new LineaTraspaso(saldo, 5, 0m));
        Comprobar(Inventario(origen).Field<int>("Disponible") == 5, "Guardar una pendiente valida el saldo sin reservarlo");
        byte[] version = Version(solicitud);
        Rechazar(() => Modificar.Traspaso(solicitud, version, origen, destino, usuario, "Cambio inválido", [new(saldo, 6, 1m)]), "existencias", "Editar también verifica el disponible actual");
        Comprobar(TraspasoDatos.Detalle(solicitud).Rows[0].Field<int>("cantidad") == 5 && Version(solicitud).SequenceEqual(version),
            "Editar sin saldo conserva los detalles y la versión anteriores");
        foreach (int cantidad in new[] { 0, 6 })
        {
            Rechazar(() =>
            {
                using var cn = new SqlConnection(cadena); cn.Open();
                using var tx = cn.BeginTransaction(IsolationLevel.Serializable);
                using var cmd = new SqlCommand("dbo.usp_Traspaso_Guardar_5", cn, tx) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("@id", solicitud); cmd.Parameters.AddWithValue("@producto", saldo);
                cmd.Parameters.AddWithValue("@cantidad", cantidad); cmd.Parameters.AddWithValue("@precio", 1m);
                cmd.ExecuteNonQuery();
            }, cantidad == 0 ? "mayor que cero" : "existencias", "SQL rechaza el bypass de la validación de C#");
        }
        var tipoLinea = app.GetType("Sistema_ERP.LineaVenta")!;
        var lineasApartado = Array.CreateInstance(tipoLinea, 1);
        lineasApartado.SetValue(Activator.CreateInstance(tipoLinea, [saldo, 3, 10m]), 0);
        int apartado = (int)Invocar("ApartadoDatos", "Crear", origen, cliente, DateTime.UtcNow.AddDays(1), lineasApartado)!;
        Comprobar(Inventario(origen).Field<int>("Disponible") == 2, "Las reservas se descuentan del saldo disponible");
        Rechazar(() => Crear(new LineaTraspaso(saldo, 3, 1m)), "existencias", "No se traspasan unidades reservadas");
        Rechazar(() => Modificar.Traspaso(solicitud, Version(solicitud), origen, destino, usuario, "Pantalla desactualizada", [new(saldo, 5, 1m)]),
            "existencias", "Una pantalla con saldo anterior no elude la comprobación transaccional");
        Rechazar(() => Modificar.ResolverTraspaso(solicitud, Version(solicitud), usuario, "APROBADO", "Sin saldo libre"),
            "insuficiente", "La aprobación vuelve a validar el saldo");
        Invocar("ApartadoDatos", "Cerrar", apartado, (byte[])((DataSet)Invocar("ApartadoDatos", "Obtener", apartado)!).Tables[0].Rows[0]["version_fila"], false, "Liberar reserva de prueba");
        foreach (string estado in new[] { "APROBADO", "EN_TRANSITO", "RECIBIDO" })
            Modificar.ResolverTraspaso(solicitud, Version(solicitud), usuario, estado, "Prueba " + estado);
        Comprobar(Inventario(origen).Field<int>("Existencia") == 0 && Inventario(origen).Field<int>("Reservado") == 0,
            "Transferir exactamente el saldo deja origen en cero, sin reservas negativas");
        Comprobar(Inventario(destino).Field<int>("Existencia") == 5, "El destino recibe la cantidad exacta");
        Rechazar(() => Crear(new LineaTraspaso(saldo, 1, 1m)), "existencias", "No se crea otro traspaso tras agotar el origen");
        Console.WriteLine($"OK: {comprobaciones} comprobaciones SQL de traspasos sin saldo, cero, reservas, edición, rollback, bypass y flujo completo en una base temporal.");
    }
}
