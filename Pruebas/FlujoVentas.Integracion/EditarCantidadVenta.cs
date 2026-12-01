using System.Data;
using System.Reflection;
using Sistema_ERP;

internal static partial class Program
{
    private static void ProbarEdicionCantidadVenta()
    {
        const BindingFlags instancia = BindingFlags.Instance | BindingFlags.NonPublic;
        int comprobaciones = 0;
        void Comprobar(bool condicion, string contexto) { Igual(true, condicion, contexto); comprobaciones++; }
        T Campo<T>(PuntoVenta pantalla, string nombre) => (T)typeof(PuntoVenta).GetField(nombre, instancia)!.GetValue(pantalla)!;
        void Asignar(PuntoVenta pantalla, string nombre, object? valor) => typeof(PuntoVenta).GetField(nombre, instancia)!.SetValue(pantalla, valor);
        object? Ejecutar(PuntoVenta pantalla, string nombre, params object?[] argumentos)
            => typeof(PuntoVenta).GetMethod(nombre, instancia)!.Invoke(pantalla, argumentos);

        using var pantalla = new PuntoVenta();
        using var catalogo = new DataTable();
        catalogo.Columns.Add("id_producto", typeof(int)); catalogo.Columns.Add("Codigo");
        catalogo.Columns.Add("Producto"); catalogo.Columns.Add("Precio", typeof(decimal)); catalogo.Columns.Add("Disponible", typeof(int));
        catalogo.Rows.Add(1, "00123", "Producto principal", 10m, 8);
        catalogo.Rows.Add(2, "OTRO", "Producto secundario", 5m, 5);
        using var tiendas = new DataTable(); tiendas.Columns.Add("Id", typeof(int)); tiendas.Columns.Add("Nombre");
        tiendas.Rows.Add(1, "Tienda de prueba");
        using var metodos = new DataTable(); metodos.Columns.Add("Id", typeof(int)); metodos.Columns.Add("codigo");
        metodos.Rows.Add(1, "EFECTIVO");
        Asignar(pantalla, "cargandoCatalogos", true);
        var tienda = Campo<ComboBox>(pantalla, "tienda");
        tienda.DisplayMember = "Nombre"; tienda.ValueMember = "Id"; tienda.BindingContext = new BindingContext(); tienda.DataSource = tiendas;
        var metodo = Campo<ComboBox>(pantalla, "metodo");
        metodo.DisplayMember = "codigo"; metodo.ValueMember = "Id"; metodo.BindingContext = new BindingContext(); metodo.DataSource = metodos;
        Asignar(pantalla, "cargandoCatalogos", false);
        Asignar(pantalla, "catalogo", catalogo); Asignar(pantalla, "gestionarVenta", true);
        var tabla = Campo<DataGridView>(pantalla, "carrito");
        var detalle = Campo<DataTable>(pantalla, "detalle");
        Comprobar(!tabla.ReadOnly && tabla.Columns.Cast<DataGridViewColumn>().Where(c => c.Name != "Cantidad").All(c => c.ReadOnly),
            "Solo la columna Cantidad del carrito permite edición; precios e importes permanecen protegidos");
        // Simula el permiso aplicado al mostrar PuntoVenta sin ejecutar su Load, que consulta SQL.
        tabla.Columns["Cantidad"]!.ReadOnly = false;
        Comprobar((bool)Ejecutar(pantalla, "AgregarProducto", catalogo.Rows[0], 1)!, "Se agrega el producto que se editará");
        Campo<ComboBox>(pantalla, "tasaIsv").SelectedIndex = 2;
        Comprobar((bool)Ejecutar(pantalla, "AgregarProducto", catalogo.Rows[1], 1)!, "Se prepara otra línea con una tasa de impuesto diferente");
        Campo<NumericUpDown>(pantalla, "recibido").Value = 100m;

        // El carrito usa un editor real dentro de un contenedor visible sin mostrar PuntoVenta ni autorizar una sesión SQL.
        using var contenedor = new Form { ShowInTaskbar = false, Opacity = 0, StartPosition = FormStartPosition.Manual,
            Location = new Point(-10000, -10000), ClientSize = new Size(900, 400) };
        tabla.Dock = DockStyle.Fill; contenedor.Controls.Add(tabla); contenedor.Show();
        tabla.BindingContext = contenedor.BindingContext;
        Application.DoEvents();
        DataRow Linea(int id) => detalle.AsEnumerable().Single(f => f.Field<int>("Id") == id);
        DataGridViewRow Fila(int id) => tabla.Rows.Cast<DataGridViewRow>().Single(f =>
            f.DataBoundItem is DataRowView v && v.Row.Field<int>("Id") == id);
        TextBox Editar(int id, string texto)
        {
            tabla.CurrentCell = Fila(id).Cells["Cantidad"];
            Comprobar(tabla.BeginEdit(true) && tabla.EditingControl is TextBox,
                "La cantidad se edita con el editor nativo de la tabla");
            var editor = (TextBox)tabla.EditingControl!; editor.Text = texto; return editor;
        }
        bool Confirmar()
        {
            // Reproduce Enter del usuario para incluir CellValidating y el cierre de la edición.
            typeof(DataGridView).GetMethod("ProcessDialogKey", instancia)!.Invoke(tabla, [Keys.Enter]);
            Application.DoEvents();
            return !tabla.IsCurrentCellInEditMode;
        }
        void Cancelar()
        {
            typeof(DataGridView).GetMethod("ProcessEscapeKey", instancia)!.Invoke(tabla, [Keys.Escape]);
            Application.DoEvents();
        }
        void Leer(string codigo)
        {
            Campo<TextBox>(pantalla, "codigoEscaneado").Text = codigo;
            Ejecutar(pantalla, "EscanearProducto");
        }

        Editar(1, "3");
        Comprobar(Confirmar() && Linea(1).Field<int>("Cantidad") == 3, "La nueva cantidad reemplaza la anterior y se confirma al terminar la edición");
        Comprobar(Linea(1).Field<decimal>("Importe") == 30m && Linea(1).Field<decimal>("ISV") == 4.50m
            && Linea(1).Field<decimal>("Total") == 34.50m && Linea(1).Field<decimal>("TasaISV") == 15m,
            "Editar cantidad recalcula subtotal, ISV y total sin cambiar el precio ni la tasa original");
        Comprobar(Campo<Label>(pantalla, "resumen").Text.Contains($"Total: L {40.40m:N2}")
            && Campo<Label>(pantalla, "resumen").Text.Contains($"Cambio: L {59.60m:N2}"),
            "El resumen y el cambio en efectivo se actualizan al confirmar la celda");
        Editar(1, "1");
        Comprobar(Confirmar() && Linea(1).Field<int>("Cantidad") == 1 && Linea(1).Field<decimal>("Total") == 11.50m,
            "La cantidad también puede disminuir y reduce los importes");

        foreach (string invalida in new[] { "0", "-1", "1.5", "1,5", "", "texto", "2147483648", "9" })
        {
            Editar(1, invalida);
            Comprobar(!Confirmar() && Linea(1).Field<int>("Cantidad") == 1 && Linea(1).Field<decimal>("Total") == 11.50m,
                $"La tabla rechaza la cantidad «{invalida}» sin alterar la venta");
            Cancelar();
        }
        var correccion = Editar(1, "0"); Comprobar(!Confirmar(), "Una cantidad inválida queda disponible para corregirla");
        correccion.Text = "2";
        bool corregida = Confirmar();
        Comprobar(corregida && Linea(1).Field<int>("Cantidad") == 2 && Linea(1).Field<decimal>("Total") == 23m,
            $"Corregir el valor permite continuar la misma venta con importes actualizados ({string.Join(";", Linea(1).ItemArray)})");
        Editar(1, "4"); Cancelar();
        Comprobar(Linea(1).Field<int>("Cantidad") == 2 && Linea(1).Field<decimal>("Total") == 23m,
            $"Cancelar la edición conserva la cantidad y los importes anteriores ({string.Join(";", Linea(1).ItemArray)})");

        detalle.DefaultView.RowFilter = "Id = 2";
        Editar(2, "3");
        Comprobar(Confirmar() && Linea(2).Field<int>("Cantidad") == 3 && Linea(1).Field<int>("Cantidad") == 2
            && Linea(2).Field<decimal>("Total") == 17.70m,
            "Con el carrito filtrado se actualiza la línea enlazada en lugar del índice de la tabla original");
        Comprobar(Campo<Label>(pantalla, "resumen").Text.Contains($"Total: L {40.70m:N2}"),
            "El total sigue incluyendo las líneas ocultas por el filtro del carrito");
        detalle.DefaultView.RowFilter = ""; detalle.DefaultView.Sort = "Id DESC";
        Editar(2, "2");
        Comprobar(Confirmar() && Linea(2).Field<int>("Cantidad") == 2 && Linea(1).Field<int>("Cantidad") == 2,
            "Ordenar el carrito conserva la asociación entre cada producto y su cantidad");
        catalogo.DefaultView.RowFilter = "id_producto = 2";
        catalogo.Rows[0]["Disponible"] = 1;
        Editar(1, "1");
        Comprobar(Confirmar() && Linea(1).Field<int>("Cantidad") == 1,
            "La edición usa todo el catálogo y permite reducir una línea al stock actualizado");
        Editar(1, "2");
        Comprobar(!Confirmar() && Linea(1).Field<int>("Cantidad") == 1,
            "La nueva cantidad se valida contra la disponibilidad actual de la tienda");
        Cancelar();
        catalogo.Rows[0]["Disponible"] = 8;

        tabla.CurrentCell = Fila(1).Cells["Producto"];
        Asignar(pantalla, "gestionarVenta", false);
        tabla.CurrentCell = Fila(1).Cells["Cantidad"];
        bool inicioSinPermiso = tabla.BeginEdit(true);
        Comprobar(!inicioSinPermiso && Linea(1).Field<int>("Cantidad") == 1,
            $"Un usuario sin gestión de ventas no puede iniciar una edición (inició={inicioSinPermiso}, cantidad={Linea(1)["Cantidad"]}, editando={tabla.IsCurrentCellInEditMode})");
        Asignar(pantalla, "gestionarVenta", true); Campo<Button>(pantalla, "procesar").Enabled = false;
        Comprobar(!tabla.BeginEdit(true), "La cantidad queda protegida durante la emisión de una factura");
        Campo<Button>(pantalla, "procesar").Enabled = true;

        Editar(1, "2"); Leer("00123");
        Comprobar(Linea(1).Field<int>("Cantidad") == 3 && Linea(1).Field<decimal>("Total") == 34.50m,
            "El lector confirma la cantidad pendiente antes de sumar otra unidad del mismo producto");
        Editar(1, "9"); Leer("OTRO");
        Comprobar(Linea(1).Field<int>("Cantidad") == 3 && Linea(2).Field<int>("Cantidad") == 2,
            "Una cantidad pendiente inválida impide que el escaneo modifique otra línea de la venta");
        Cancelar();
        Asignar(pantalla, "catalogo", null);
        Editar(1, "4");
        Comprobar(!Confirmar() && Linea(1).Field<int>("Cantidad") == 3,
            "Una carga fallida de existencias impide confirmar una cantidad sin validar su stock");
        Cancelar();
        Console.WriteLine($"OK: {comprobaciones} comprobaciones de cantidad editable en carrito, importes, existencias, filtros, permisos y lectura combinada, sin SQL.");
    }
}
