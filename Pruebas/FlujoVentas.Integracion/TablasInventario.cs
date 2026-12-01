using System.Data;
using System.Reflection;
using Sistema_ERP;

internal static partial class Program
{
    private static void ProbarTablasInventario()
    {
        const BindingFlags instancia = BindingFlags.Instance | BindingFlags.NonPublic;
        var tema = app.GetType("Sistema_ERP.TemaAplicacion")!;
        var tipoTema = app.GetType("Sistema_ERP.TemaVisual")!;
        object anterior = tema.GetProperty("Actual", estaticos)!.GetValue(null)!;
        int comprobaciones = 0;
        void Comprobar(bool valor, string mensaje) { Igual(true, valor, mensaje); comprobaciones++; }
        IEnumerable<Control> Descendientes(Control control) => control.Controls.Cast<Control>()
            .SelectMany(hijo => new[] { hijo }.Concat(Descendientes(hijo)));

        using var existencias = new DataTable();
        foreach (string campo in new[] { "id_producto", "Existencia", "Reservado", "Disponible", "Minimo" })
            existencias.Columns.Add(campo, typeof(int));
        existencias.Columns.Add("Codigo"); existencias.Columns.Add("Producto");
        existencias.Columns.Add("Activo", typeof(bool)); existencias.Columns.Add("version_fila", typeof(byte[]));
        byte[] version = [0, 0, 0, 0, 0, 0, 0, 17];
        existencias.Rows.Add(1, 121, 0, 121, 8, "0001", "Arroz blanco", true, version);
        existencias.Rows.Add(2, 0, 0, 0, 0, "0002", "Producto sin inventario", true, DBNull.Value);
        existencias.Rows.Add(3, 4, 1, 3, 1, "0003", "Producto inactivo", false, version);

        using var traspasos = new DataTable();
        traspasos.Columns.Add("id_traspaso", typeof(int)); traspasos.Columns.Add("Origen"); traspasos.Columns.Add("Destino");
        traspasos.Columns.Add("estado"); traspasos.Columns.Add("Solicitante"); traspasos.Columns.Add("solicitado_en", typeof(DateTime));
        traspasos.Columns.Add("observaciones"); traspasos.Columns.Add("id_tienda_origen", typeof(int));
        traspasos.Columns.Add("id_tienda_destino", typeof(int)); traspasos.Columns.Add("version_fila", typeof(byte[]));
        traspasos.Rows.Add(7, "Central", "Sucursal", "PENDIENTE", "Usuario", new DateTime(2026, 11, 30), DBNull.Value, 1, 2, version);

        try
        {
            foreach (bool validarTraspasos in new[] { false, true })
            {
                using Control contenido = validarTraspasos ? new Validacion_Traspasos() : new Inventario();
                using var ventana = new FormularioTematico
                {
                    ClientSize = new Size(1100, 700), ShowInTaskbar = false, Opacity = 0,
                    StartPosition = FormStartPosition.Manual, Location = new Point(-10000, -10000)
                };
                ventana.Site = new SitioDiseno(ventana);
                contenido.Dock = DockStyle.Fill; ventana.Controls.Add(contenido);
                DataGridView tabla;
                if (validarTraspasos)
                {
                    var flujo = Descendientes(contenido).Single(c => c.GetType().Name == "FlujoTraspasos");
                    // Usa datos ya cargados en la prueba para no iniciar una sesión ni consultar SQL.
                    flujo.GetType().GetField("cargado", instancia)!.SetValue(flujo, true);
                    tabla = (DataGridView)flujo.GetType().GetField("lista", instancia)!.GetValue(flujo)!;
                }
                else tabla = (DataGridView)typeof(Inventario).GetField("existenciasInventario", instancia)!.GetValue(contenido)!;
                var errores = new List<Exception>();
                // Captura el fallo durante la prueba sin abrir el diálogo modal predeterminado.
                tabla.DataError += (_, e) =>
                {
                    errores.Add(e.Exception ?? new InvalidOperationException("DataError sin excepción."));
                    e.ThrowException = false;
                };
                tema.GetMethod("Aplicar", estaticos)!.Invoke(null, [ventana]);
                ventana.Show(); Application.DoEvents();
                string contexto = validarTraspasos ? "Validación de traspasos" : "Inventario";
                foreach (string modo in new[] { "Claro", "Oscuro" })
                {
                    tema.GetMethod("Cambiar", estaticos)!.Invoke(null, [Enum.Parse(tipoTema, modo), false]);
                    tabla.DataSource = null;
                    tabla.DataSource = validarTraspasos ? traspasos : existencias;
                    Application.DoEvents();
                    foreach (DataGridViewRow fila in tabla.Rows)
                        foreach (DataGridViewCell celda in fila.Cells)
                            if (celda.Visible) _ = celda.FormattedValue;
                    using var captura = new Bitmap(tabla.Width, tabla.Height);
                    tabla.DrawToBitmap(captura, new Rectangle(Point.Empty, captura.Size));
                    string detalleErrores = string.Join("; ", errores.Select(e => e.GetType().Name + ": " + e.Message));
                    Comprobar(errores.Count == 0, contexto + "/" + modo + " no intenta convertir rowversion a imagen: " + detalleErrores);
                    Comprobar(!tabla.AutoGenerateColumns && tabla.Columns.Cast<DataGridViewColumn>()
                        .All(c => c is not DataGridViewImageColumn && c.DataPropertyName != "version_fila"),
                        contexto + ": las columnas internas no generan celdas de imagen");
                    Comprobar(tabla.Columns.Count == 7, contexto + ": conserva sus siete columnas de consulta");
                    var filaSeleccionada = (DataRowView)tabla.Rows[0].DataBoundItem!;
                    Comprobar(((byte[])filaSeleccionada["version_fila"]).SequenceEqual(version), contexto + ": conserva la versión para concurrencia");
                    if (!validarTraspasos)
                    {
                        Comprobar((string)tabla.Rows[0].Cells["Producto"].Value! == "Arroz blanco"
                            && (int)tabla.Rows[0].Cells["Disponible"].Value! == 121, "Inventario conserva producto y disponible");
                        Comprobar(((DataRowView)tabla.Rows[1].DataBoundItem!)["version_fila"] is DBNull,
                            "Un producto sin inventario conserva su versión nula");
                    }
                }
            }
        }
        finally { tema.GetMethod("Cambiar", estaticos)!.Invoke(null, [anterior, false]); }
        Console.WriteLine($"OK: {comprobaciones} comprobaciones de inventario y traspasos con rowversion, valores nulos, recarga y ambos temas, sin SQL.");
    }
}
