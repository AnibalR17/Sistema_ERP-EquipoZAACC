using System.Data;
using System.Reflection;
using Sistema_ERP;
using Sistema_ERP.Vistas;

internal static partial class Program
{
    private static void ProbarTablasTematicas(bool capturar = false)
    {
        var tema = app.GetType("Sistema_ERP.TemaAplicacion")!;
        var estilo = app.GetType("Sistema_ERP.ProductoEstilo")!;
        var tipoTema = app.GetType("Sistema_ERP.TemaVisual")!;
        object anterior = tema.GetProperty("Actual", estaticos)!.GetValue(null)!;
        int comprobaciones = 0, tablas = 0;
        void Cambiar(string modo) => tema.GetMethod("Cambiar", estaticos)!.Invoke(null, [Enum.Parse(tipoTema, modo), false]);
        void Aplicar(Control control) => tema.GetMethod("Aplicar", estaticos)!.Invoke(null, [control]);
        Color ColorTema(string nombre) => (Color)estilo.GetProperty(nombre, estaticos)!.GetValue(null)!;
        void Comprobar(bool valor, string detalle) { Igual(true, valor, detalle); comprobaciones++; }
        void ColorIgual(Color real, string nombre, string detalle) =>
            Comprobar(real.ToArgb() == ColorTema(nombre).ToArgb(), $"{detalle} ({nombre}: #{real.ToArgb() & 0xFFFFFF:X6} / #{ColorTema(nombre).ToArgb() & 0xFFFFFF:X6})");
        IEnumerable<Control> Descendientes(Control control) => control.Controls.Cast<Control>()
            .SelectMany(hijo => new[] { hijo }.Concat(Descendientes(hijo)));
        void Verificar(DataGridView tabla, string contexto)
        {
            ColorIgual(tabla.BackgroundColor, "Superficie", contexto + ": fondo vacío");
            ColorIgual(tabla.GridColor, "Borde", contexto + ": separadores");
            Comprobar(!tabla.EnableHeadersVisualStyles, contexto + ": cabeceras usan la paleta");
            foreach (var (celda, fondo, texto) in new[]
            {
                (tabla.DefaultCellStyle, "Superficie", "Texto"),
                (tabla.RowsDefaultCellStyle, "Superficie", "Texto"),
                (tabla.AlternatingRowsDefaultCellStyle, "Fondo", "Texto"),
                (tabla.ColumnHeadersDefaultCellStyle, "Suave", "Texto"),
                (tabla.RowHeadersDefaultCellStyle, "Suave", "Texto")
            })
            {
                ColorIgual(celda.BackColor, fondo, contexto + ": fondo de filas y cabeceras");
                ColorIgual(celda.ForeColor, texto, contexto + ": texto de filas y cabeceras");
                bool cabecera = fondo == "Suave";
                ColorIgual(celda.SelectionBackColor, cabecera ? "Suave" : "Seleccion", contexto + ": selección");
                ColorIgual(celda.SelectionForeColor, cabecera ? "Texto" : "TextoSeleccion", contexto + ": texto seleccionado");
                Comprobar(ContrasteTema(celda.ForeColor, celda.BackColor) >= 4.5, contexto + ": contraste de texto");
                Comprobar(ContrasteTema(celda.SelectionForeColor, celda.SelectionBackColor) >= 4.5, contexto + ": contraste seleccionado");
            }
        }

        try
        {
            // Reproduce las pantallas que reasignaban colores claros desde sus eventos Load.
            foreach (Func<Control> crear in new Func<Control>[]
            {
                () => new PantallaProductos(), () => new PantallaProveedores(), () => new PantallaCompras(),
                () => new PuntoVenta(), () => new ApartadosDevoluciones(), () => new UsuariosRolesPermisos(),
                () => new DirectorioRoles(), () => new ConfiguracionAuditoria(), () => new CargaMasiva(),
                () => new Catalogo_Productos(), () => new Inventario(), () => new Traspaso_Tiendas(),
                () => new Validacion_Traspasos(), () => new Notificaciones(), () => new EditorPermisosRol(),
                () => new GenerarPermisosUsuario()
            })
            {
                using var raiz = crear();
                raiz.Site = new SitioDiseno(raiz);
                Aplicar(raiz);
                var grillas = Descendientes(raiz).OfType<DataGridView>().ToArray();
                tablas += grillas.Length;
                foreach (string modo in new[] { "Oscuro", "Claro", "Oscuro" })
                {
                    Cambiar(modo);
                    raiz.GetType().GetMethod("ConfigurarEstiloGrid", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.Invoke(raiz, null);
                    foreach (var tabla in grillas) Verificar(tabla, raiz.GetType().Name + "/" + tabla.Name + "/" + modo);
                }
            }

            using var ventana = new FormularioTematico { ClientSize = new Size(720, 300) };
            ventana.Site = new SitioDiseno(ventana);
            var pestanas = new TabControl { Dock = DockStyle.Fill };
            var oculta = new TabPage("Tabla");
            pestanas.TabPages.AddRange([new TabPage("Inicio"), oculta]);
            var dinamica = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, RowHeadersVisible = true };
            oculta.Controls.Add(dinamica); ventana.Controls.Add(pestanas);
            Aplicar(ventana);
            var importe = new DataGridViewTextBoxColumn { Name = "Importe", HeaderText = "Importe", Width = 200 };
            importe.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White, ForeColor = Color.Black, SelectionBackColor = Color.LightGray,
                SelectionForeColor = Color.Black, Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight
            };
            dinamica.Columns.Add(importe);
            dinamica.Rows.Add(123.45m); dinamica.Rows.Add(678.90m);
            dinamica.CurrentCell = dinamica[0, 1];
            void MostrarVentana()
            {
                if (ventana.Visible) return;
                ventana.Site = null;
                ventana.StartPosition = FormStartPosition.Manual;
                ventana.Location = new Point(-20000, -20000);
                ventana.ShowInTaskbar = false;
                pestanas.SelectedTab = oculta;
                ventana.Show();
                Application.DoEvents();
            }
            foreach (string modo in new[] { "Claro", "Oscuro", "Claro" })
            {
                Cambiar(modo);
                Verificar(dinamica, "Tabla dinámica en pestaña oculta/" + modo);
                for (int i = 0; i < 2; i++)
                {
                    var celda = dinamica[0, i].InheritedStyle;
                    ColorIgual(celda.BackColor, i % 2 == 0 ? "Superficie" : "Fondo", "La columna hereda el color de su fila");
                    ColorIgual(celda.ForeColor, "Texto", "La columna no conserva texto negro en modo oscuro");
                    ColorIgual(celda.SelectionForeColor, "TextoSeleccion", "La columna hereda la selección");
                    Comprobar(celda.Format == "N2" && celda.Alignment == DataGridViewContentAlignment.MiddleRight,
                        "El tema conserva formato numérico y alineación");
                }
                Comprobar(dinamica.CurrentCell == dinamica[0, 1] && dinamica[0, 0].Value is decimal valor && valor == 123.45m,
                    "Cambiar tema conserva celda actual y datos");
                if (capturar)
                {
                    MostrarVentana();
                    string directorio = Path.Combine(AppContext.BaseDirectory, "capturas-temas");
                    Directory.CreateDirectory(directorio);
                    using var captura = new Bitmap(dinamica.Width, dinamica.Height);
                    dinamica.DrawToBitmap(captura, new Rectangle(Point.Empty, captura.Size));
                    captura.Save(Path.Combine(directorio, "Tabla-" + modo + ".png"));
                }
            }

            MostrarVentana();
            dinamica.CurrentCell = dinamica[0, 1];
            Comprobar(dinamica.BeginEdit(false), "Se puede editar una celda con tema aplicado");
            var editor = (TextBox)dinamica.EditingControl!;
            editor.Text = "456.78";
            foreach (string modo in new[] { "Oscuro", "Claro" })
            {
                Cambiar(modo);
                Comprobar(dinamica.IsCurrentCellInEditMode && editor.Text == "456.78", "El tema conserva la edición pendiente/" + modo);
                ColorIgual(editor.BackColor, "Campo", "El editor usa el fondo del tema/" + modo);
                ColorIgual(editor.ForeColor, "Texto", "El editor usa el texto del tema/" + modo);
            }
            dinamica.CancelEdit();
            using var recarga = new DataTable();
            recarga.Columns.Add("Producto"); recarga.Rows.Add("Producto recargado"); recarga.Rows.Add("Otro producto");
            dinamica.Columns.Clear();
            dinamica.BindingContext = new BindingContext();
            foreach (string modo in new[] { "Oscuro", "Claro" })
            {
                Cambiar(modo);
                dinamica.DataSource = null;
                dinamica.DataSource = recarga;
                Verificar(dinamica, "Datos recargados y columnas autogeneradas/" + modo);
                ColorIgual(dinamica[0, 1].InheritedStyle.BackColor, "Fondo", "Las filas nuevas heredan el tema/" + modo);
            }

            using var carga = new CargaMasiva();
            carga.Site = new SitioDiseno(carga);
            var previa = (DataGridView)typeof(CargaMasiva).GetField("dgvPrevia", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(carga)!;
            using var datos = new DataTable();
            datos.Columns.Add("Nombre"); datos.Columns.Add("Observacion"); datos.Rows.Add("Producto inválido", "Precio no válido");
            previa.BindingContext = new BindingContext(); previa.DataSource = datos;
            Aplicar(carga);
            foreach (string modo in new[] { "Claro", "Oscuro" })
            {
                Cambiar(modo);
                var formato = new DataGridViewCellFormattingEventArgs(0, 0, "Producto inválido", typeof(string), previa.DefaultCellStyle.Clone());
                typeof(DataGridView).GetMethod("OnCellFormatting", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, [typeof(DataGridViewCellFormattingEventArgs)], null)!.Invoke(previa, [formato]);
                ColorIgual(formato.CellStyle.BackColor, "FondoError", "La fila inválida adapta su fondo/" + modo);
                Comprobar(ContrasteTema(formato.CellStyle.ForeColor, formato.CellStyle.BackColor) >= 4.5,
                    "La fila inválida tiene contraste/" + modo);
                Comprobar(ContrasteTema(formato.CellStyle.SelectionForeColor, formato.CellStyle.SelectionBackColor) >= 4.5,
                    "La fila inválida seleccionada tiene contraste/" + modo);
            }
        }
        finally { tema.GetMethod("Cambiar", estaticos)!.Invoke(null, [anterior, false]); }
        Console.WriteLine($"OK: {comprobaciones} comprobaciones de {tablas} tablas en 16 pantallas, carga tardía, recarga, edición, columnas dinámicas y filas de error, sin SQL.");
    }
}
