using System.Data;
using System.Reflection;
using Sistema_ERP;

internal static partial class Program
{
    private static void ProbarEscaneoVenta()
    {
        const BindingFlags instancia = BindingFlags.Instance | BindingFlags.NonPublic;
        int comprobaciones = 0;
        void Comprobar(bool condicion, string contexto) { Igual(true, condicion, contexto); comprobaciones++; }
        T Campo<T>(PuntoVenta pantalla, string nombre) => (T)typeof(PuntoVenta).GetField(nombre, instancia)!.GetValue(pantalla)!;
        void Asignar(PuntoVenta pantalla, string nombre, object? valor) => typeof(PuntoVenta).GetField(nombre, instancia)!.SetValue(pantalla, valor);
        void Leer(PuntoVenta pantalla, string codigo)
        {
            Campo<TextBox>(pantalla, "codigoEscaneado").Text = codigo;
            var tecla = new KeyEventArgs(Keys.Enter);
            typeof(PuntoVenta).GetMethod("CodigoEscaneado_KeyDown", instancia)!.Invoke(pantalla, [null, tecla]);
            Comprobar(tecla.Handled && tecla.SuppressKeyPress, "Enter del lector se consume sin activar otra acción");
        }

        using var pantalla = new PuntoVenta();
        pantalla.CreateControl();
        using var catalogo = new DataTable();
        catalogo.Columns.Add("id_producto", typeof(int)); catalogo.Columns.Add("Codigo", typeof(string));
        catalogo.Columns.Add("Producto", typeof(string)); catalogo.Columns.Add("Precio", typeof(decimal));
        catalogo.Columns.Add("Disponible", typeof(int));
        catalogo.Rows.Add(1, "00123", "Producto con ceros", 10m, 2);
        catalogo.Rows.Add(2, "123", "Producto sin stock", 20m, 0);
        catalogo.Rows.Add(3, "AB'[%]-9", "Producto con símbolos", 5m, 3);
        var detalle = Campo<DataTable>(pantalla, "detalle");
        var entrada = Campo<TextBox>(pantalla, "codigoEscaneado");
        var estado = Campo<Label>(pantalla, "estado");

        // Inyecta datos de prueba sin abrir la pantalla ni consultar SQL.
        Asignar(pantalla, "cargandoCatalogos", true);
        using var tiendas = new DataTable(); tiendas.Columns.Add("Id", typeof(int)); tiendas.Columns.Add("Nombre", typeof(string));
        tiendas.Rows.Add(1, "Tienda de prueba");
        var selectorTienda = Campo<ComboBox>(pantalla, "tienda");
        selectorTienda.DisplayMember = "Nombre"; selectorTienda.ValueMember = "Id"; selectorTienda.DataSource = tiendas;
        selectorTienda.BindingContext = new BindingContext(); selectorTienda.SelectedIndex = 0;
        Asignar(pantalla, "cargandoCatalogos", false);
        Asignar(pantalla, "catalogo", catalogo);
        Asignar(pantalla, "gestionarVenta", true); entrada.ReadOnly = false;
        var tabla = Campo<DataGridView>(pantalla, "productos");
        tabla.BindingContext = new BindingContext(); tabla.DataSource = catalogo.DefaultView;
        Campo<NumericUpDown>(pantalla, "cantidad").Value = 30;

        catalogo.DefaultView.RowFilter = "id_producto = 3";
        Leer(pantalla, "00123");
        Comprobar(detalle.Rows.Count == 1 && (int)detalle.Rows[0]["Id"] == 1 && (int)detalle.Rows[0]["Cantidad"] == 1,
            "Escaneo conserva ceros, encuentra el producto oculto por el filtro y agrega una unidad independientemente de la cantidad manual");
        Comprobar(entrada.Text.Length == 0 && (decimal)detalle.Rows[0]["Total"] == 11.50m,
            "La lectura correcta limpia la entrada y calcula precio e ISV");

        Campo<ComboBox>(pantalla, "tasaIsv").SelectedIndex = 2;
        Leer(pantalla, "00123");
        Comprobar(detalle.Rows.Count == 1 && (int)detalle.Rows[0]["Cantidad"] == 2 && (decimal)detalle.Rows[0]["TasaISV"] == 15m,
            "Las lecturas repetidas acumulan la misma línea y conservan su impuesto");
        Leer(pantalla, "00123");
        Comprobar((int)detalle.Rows[0]["Cantidad"] == 2 && estado.Text.Contains("existencia") && entrada.Text == "00123",
            "El escaneo no supera el stock y conserva el código fallido para corregirlo");

        Leer(pantalla, "123");
        Comprobar(detalle.Rows.Count == 1 && estado.Text.Contains("existencia"), "El código sin ceros corresponde a otro producto y se rechaza por falta de stock");

        Leer(pantalla, "DESCONOCIDO");
        Comprobar(detalle.Rows.Count == 1 && estado.Text.Contains("no encontrado"), "Un código desconocido nunca agrega la fila seleccionada de la tabla");
        Leer(pantalla, "00123-OTRO");
        Comprobar(detalle.Rows.Count == 1, "La lectura exige el código completo y no coincide por prefijo");
        Leer(pantalla, "00123" + new string('X', 100));
        Comprobar(detalle.Rows.Count == 1 && entrada.Text.Length == 105, "Las lecturas largas no se truncan hasta coincidir con un código existente");
        Leer(pantalla, "AB'[%]-9");
        Comprobar(detalle.Rows.Count == 2 && (int)detalle.Rows[1]["Id"] == 3 && (int)detalle.Rows[1]["Cantidad"] == 1,
            "Los símbolos se buscan literalmente y no se interpretan como expresiones de filtro");
        Comprobar((decimal)detalle.Rows[1]["TasaISV"] == 18m && (decimal)detalle.Rows[1]["Total"] == 5.90m,
            "Una línea nueva toma el impuesto seleccionado y recalcula el total");

        bool agregado = (bool)typeof(PuntoVenta).GetMethod("AgregarProducto", instancia)!.Invoke(pantalla, [catalogo.Rows[2], 2])!;
        Comprobar(agregado && (int)detalle.Rows[1]["Cantidad"] == 3,
            "El agregado manual usa la cantidad indicada y la misma validación de stock que el lector");
        Leer(pantalla, "AB'[%]-9");
        Comprobar((int)detalle.Rows[1]["Cantidad"] == 3 && estado.Text.Contains("existencia"), "La validación acumula unidades manuales y escaneadas");

        Asignar(pantalla, "gestionarVenta", false);
        Leer(pantalla, "AB'[%]-9");
        Comprobar((int)detalle.Rows[1]["Cantidad"] == 3 && estado.Text.Contains("permiso"), "La lectura sin permiso de gestión no modifica el carrito");
        Asignar(pantalla, "gestionarVenta", true);
        Campo<Button>(pantalla, "procesar").Enabled = false;
        Leer(pantalla, "AB'[%]-9");
        Comprobar((int)detalle.Rows[1]["Cantidad"] == 3, "No se agregan unidades mientras se procesa una factura");
        Campo<Button>(pantalla, "procesar").Enabled = true;

        Asignar(pantalla, "cargandoCatalogos", true); selectorTienda.SelectedIndex = -1; Asignar(pantalla, "cargandoCatalogos", false);
        Leer(pantalla, "AB'[%]-9");
        Comprobar(detalle.Rows.Count == 2 && estado.Text.Contains("Selecciona una tienda"), "La lectura exige una tienda seleccionada");
        Asignar(pantalla, "cargandoCatalogos", true); selectorTienda.SelectedIndex = 0; Asignar(pantalla, "cargandoCatalogos", false);
        Asignar(pantalla, "catalogo", null);
        Leer(pantalla, "AB'[%]-9");
        Comprobar(detalle.Rows.Count == 2 && estado.Text.Contains("carga sus productos"), "Un error de carga de catálogo impide usar la selección anterior");

        Console.WriteLine($"OK: {comprobaciones} comprobaciones de escaneo de ventas, existencias, filtros, impuestos y permisos.");
    }
}
