using System.Data;
using System.Reflection;
using Sistema_ERP;

internal static partial class Program
{
    private static void ProbarEscaneoCatalogo()
    {
        const BindingFlags instancia = BindingFlags.Instance | BindingFlags.NonPublic;
        int comprobaciones = 0;
        void Comprobar(bool condicion, string contexto) { Igual(true, condicion, contexto); comprobaciones++; }
        T Campo<T>(object objeto, string nombre) => (T)objeto.GetType().GetField(nombre, instancia)!.GetValue(objeto)!;
        void EjecutarMetodo(object objeto, string nombre) => objeto.GetType().GetMethod(nombre, instancia)!.Invoke(objeto, null);
        void PulsarEnter(Control control, KeyEventArgs tecla) => typeof(Control).GetMethod("OnKeyDown", instancia)!.Invoke(control, [tecla]);

        using var datos = new DataTable();
        datos.Columns.Add("id_producto", typeof(int));
        datos.Columns.Add("codigo_barras"); datos.Columns.Add("nombre"); datos.Columns.Add("categoria");
        datos.Columns.Add("stock_actual", typeof(int)); datos.Columns.Add("precio_unitario", typeof(decimal));
        datos.Columns.Add("id_categoria", typeof(int)); datos.Columns.Add("id_proveedor", typeof(int));
        datos.Columns.Add("activo", typeof(bool)); datos.Columns.Add("motivo_desactivacion");
        datos.Rows.Add(1, "00123456", "Producto escaneado", "Categoría", 5, 10m, 1, 1, true, DBNull.Value);
        datos.Rows.Add(2, "123456", "Nombre contiene 00123456", "Categoría", 8, 20m, 1, 1, true, DBNull.Value);
        datos.Rows.Add(3, "INACTIVO-3", "Producto inactivo", "Categoría", 0, 30m, 1, 1, false, "Suspendido");
        datos.Rows.Add(4, "A'[%]*", "Código con signos", "Categoría", 3, 12m, 1, 1, true, DBNull.Value);

        using var catalogo = new Catalogo_Productos();
        // No se muestra el control: Load consulta SQL y autoriza una sesión real.
        catalogo.BindingContext = new BindingContext();
        EjecutarMetodo(catalogo, "ConfigurarGrid");
        var tabla = Campo<DataGridView>(catalogo, "dgvProductos");
        var buscar = Campo<TextBox>(catalogo, "txtBuscar");
        var lectura = Campo<TextBox>(catalogo, "txtEscanearCodigo");
        var etiquetas = Campo<Button>(catalogo, "btnEtiquetas");
        var estado = Campo<Label>(catalogo, "estadoEscaner");
        var vista = datos.DefaultView;
        typeof(Catalogo_Productos).GetField("vistaProductos", instancia)!.SetValue(catalogo, vista);
        tabla.BindingContext = catalogo.BindingContext;
        tabla.DataSource = vista;
        Comprobar(tabla.Rows.Count == 4, "El catálogo de prueba se enlaza sin abrir una conexión SQL");

        void Escanear(string codigo)
        {
            lectura.Text = codigo;
            var tecla = new KeyEventArgs(Keys.Enter);
            PulsarEnter(lectura, tecla);
            Comprobar(tecla.Handled && tecla.SuppressKeyPress, "Enter del lector queda consumido en el catálogo");
        }
        int? Seleccionado() => tabla.SelectedRows.Count == 1
            ? ((DataRowView)tabla.SelectedRows[0].DataBoundItem!).Row.Field<int>("id_producto") : null;

        buscar.Text = "inexistente";
        Comprobar(tabla.Rows.Count == 0, "Se reproduce una búsqueda previa que oculta el código leído");
        Escanear("00123456");
        Comprobar(Seleccionado() == 1 && tabla.Rows.Count == 1,
            "El código completo conserva ceros iniciales y excluye coincidencias en nombres");
        Comprobar(etiquetas.Enabled && lectura.Text.Length == 0 && estado.Text.Contains("Producto escaneado"),
            "Una lectura válida habilita etiquetas, informa el producto y prepara la siguiente lectura");

        Escanear("");
        Comprobar(Seleccionado() is null && !etiquetas.Enabled,
            "Una lectura vacía elimina la selección anterior y no deja imprimir otro producto");

        Escanear("00123456" + new string('X', 100));
        Comprobar(Seleccionado() is null && lectura.TextLength == 108 && !etiquetas.Enabled,
            "Los códigos largos se rechazan sin truncarlos ni seleccionar otro producto");

        Escanear("123456");
        Comprobar(Seleccionado() == 2, "El código sin ceros identifica un producto diferente");
        Escanear("A'[%]*");
        Comprobar(Seleccionado() == 4 && tabla.Rows.Count == 1,
            "Comillas y caracteres de filtro se buscan literalmente por código");

        Escanear("NO-REGISTRADO");
        Comprobar(Seleccionado() is null && !etiquetas.Enabled,
            "Un código inexistente elimina la selección anterior y deshabilita la impresión");
        Comprobar(lectura.Text == "NO-REGISTRADO" && lectura.SelectionLength == lectura.TextLength
            && estado.Text.Contains("no encontrado", StringComparison.OrdinalIgnoreCase),
            "El código desconocido permanece seleccionado para corregirlo y presenta un estado claro");

        Escanear("INACTIVO-3");
        Comprobar(Seleccionado() == 3 && !etiquetas.Enabled,
            "Un producto inactivo cargado puede localizarse sin habilitar etiquetas");
        Comprobar(datos.Rows.Count == 4 && datos.Rows[0].Field<int>("stock_actual") == 5,
            "Las búsquedas con lector no alteran el catálogo ni sus existencias");

        using var nuevo = new Nuevo_Producto();
        var codigoNuevo = Campo<TextBox>(nuevo, "txtCodigo");
        var generar = Campo<Button>(nuevo, "btnGenerarCodigo");
        Comprobar(codigoNuevo.MaxLength == 0 && generar.Name == "btnGenerarCodigo",
            "El alta expone generación y recibe el código completo para validarlo sin truncarlo");
        EjecutarMetodo(nuevo, "GenerarCodigo");
        string primerCodigo = codigoNuevo.Text;
        EjecutarMetodo(nuevo, "GenerarCodigo");
        Comprobar(primerCodigo.Length > 0 && codigoNuevo.Text.Length > 0 && codigoNuevo.Text != primerCodigo,
            "Generar crea códigos distintos para productos sin código de fabricante");
        Comprobar(codigoNuevo.SelectionLength == codigoNuevo.TextLength,
            "El código generado queda seleccionado para reemplazarlo con el lector");
        codigoNuevo.Text = "000987654321";
        var vistaPreviaEnter = new PreviewKeyDownEventArgs(Keys.Enter);
        typeof(Control).GetMethod("OnPreviewKeyDown", instancia)!.Invoke(codigoNuevo, [vistaPreviaEnter]);
        Comprobar(vistaPreviaEnter.IsInputKey, "Enter en el código se procesa como entrada antes del botón predeterminado Guardar");
        var enterProducto = new KeyEventArgs(Keys.Enter);
        PulsarEnter(codigoNuevo, enterProducto);
        Comprobar(enterProducto.Handled && enterProducto.SuppressKeyPress && nuevo.DialogResult == DialogResult.None
            && codigoNuevo.Text == "000987654321",
            "Enter del lector en el alta conserva el código y no ejecuta Guardar");
        Console.WriteLine($"OK: {comprobaciones} comprobaciones de lectura exacta en catálogo, etiquetas por selección y generación de códigos, sin SQL.");
    }
}
