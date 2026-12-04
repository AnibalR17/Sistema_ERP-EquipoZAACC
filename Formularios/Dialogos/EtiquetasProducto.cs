using System.Drawing.Drawing2D;
using System.Drawing.Printing;

namespace Sistema_ERP;

internal sealed class EtiquetasProducto : FormularioTematico
{
    private readonly string nombre, codigo;
    private readonly decimal precio;
    private readonly bool[] modulos;
    private readonly NumericUpDown cantidad = new() { Name = "cantidadEtiquetas", Minimum = 1, Maximum = 1000, Value = 1, Width = 90 };
    private readonly Bitmap imagen;
    private int paginas = 1;

    internal EtiquetasProducto(Producto producto)
    {
        nombre = producto.Nombre; codigo = producto.CodigoBarras; precio = producto.PrecioUnitario;
        modulos = CodigoBarras.Modulos(codigo);
        imagen = CodigoBarras.CrearImagen(codigo);
        Text = "Etiquetas de producto"; Size = new Size(760, 470); MinimumSize = new Size(600, 400);
        StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; Font = new Font("Segoe UI", 11);
        var layout = PantallaMaqueta.Filas(50, 36, -100, 48, 54); layout.Padding = new Padding(18);
        layout.Controls.Add(PantallaMaqueta.Etiqueta(nombre, 15, true), 0, 0);
        layout.Controls.Add(PantallaMaqueta.Etiqueta($"{codigo}    ·    L {precio:N2}"), 0, 1);
        var vista = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        var dibujo = new PictureBox { Image = imagen, SizeMode = PictureBoxSizeMode.AutoSize, Location = new Point(12, 12) };
        vista.Controls.Add(dibujo); layout.Controls.Add(vista, 0, 2);
        var opciones = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false };
        opciones.Controls.Add(new Label { Text = "Cantidad de etiquetas:", AutoSize = true, Margin = new Padding(0, 6, 12, 0) }); opciones.Controls.Add(cantidad);
        layout.Controls.Add(opciones, 0, 3);
        var acciones = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false };
        var previa = PantallaMaqueta.Boton("Vista de impresión"); var imprimir = PantallaMaqueta.Boton("Imprimir", true);
        var cerrar = PantallaMaqueta.Boton("Cerrar"); cerrar.DialogResult = DialogResult.Cancel;
        previa.Click += (_, _) => MostrarPrevia(); imprimir.Click += (_, _) => Imprimir(this);
        acciones.Controls.AddRange([previa, imprimir, cerrar]); layout.Controls.Add(acciones, 0, 4);
        CancelButton = cerrar; Controls.Add(layout);
    }

    private PrintDocument CrearDocumento()
    {
        int total = (int)cantidad.Value, posicion = 0;
        ImprimirCodigoBarrasValidacion.Cantidad(total);
        var documento = new PrintDocument { DocumentName = "Etiquetas - " + nombre };
        documento.DefaultPageSettings.Margins = new Margins(20, 20, 20, 20);
        bool avisoPapel = false;
        documento.BeginPrint += (_, _) => { posicion = 0; avisoPapel = false; paginas = 1; };
        documento.PrintPage += (_, e) =>
        {
            if (e.Graphics is null) throw new InvalidOperationException("La impresora no pudo preparar la página.");
            var grafico = e.Graphics;
            // Al menos 0,25 mm por módulo, alineado a puntos completos (2 a 203 DPI, 3 a 300 DPI).
            float modulo = (float)Math.Ceiling(grafico.DpiX * .25f / 25.4f) * 100f / grafico.DpiX;
            float anchoBarras = (modulos.Length + CodigoBarras.margenModulos * 2) * modulo;
            float anchoEtiqueta = Math.Max(180, anchoBarras + 20), altoEtiqueta = 140;
            RectangleF limites = e.MarginBounds;
            float margenFisicoX = 0, margenFisicoY = 0;
            if (e.PageSettings.PrinterSettings.IsValid)
            {
                limites = RectangleF.Intersect(limites, e.PageSettings.PrintableArea);
                margenFisicoX = e.PageSettings.HardMarginX; margenFisicoY = e.PageSettings.HardMarginY;
            }
            int columnas = Math.Min(2, (int)(limites.Width / anchoEtiqueta));
            int filas = (int)(limites.Height / altoEtiqueta);
            if (columnas < 1 || filas < 1)
            {
                // La vista previa calcula sus páginas desde OnPaint: cancelar evita propagar
                // una excepción de tamaño a la cola de mensajes de Windows Forms.
                e.Cancel = true; e.HasMorePages = false;
                if (!avisoPapel && IsHandleCreated && !IsDisposed)
                {
                    avisoPapel = true;
                    BeginInvoke(() => MensajesInterfaz.Mostrar(this, "El código no cabe en el papel seleccionado a un tamaño legible. Seleccione un papel más ancho o márgenes menores.",
                        "Tamaño de las etiquetas", MessageBoxButtons.OK, MessageBoxIcon.Warning));
                }
                return;
            }
            paginas = (int)Math.Ceiling((double)total / (columnas * filas));
            using var fuenteNombre = new Font("Segoe UI", 9, FontStyle.Bold);
            using var fuenteCodigo = new Font("Consolas", 8);
            using var fuentePrecio = new Font("Segoe UI", 9);
            using var formato = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            var anterior = grafico.Save();
            try
            {
                // MarginBounds se expresa desde el borde físico; Graphics empieza en el área imprimible.
                grafico.SmoothingMode = SmoothingMode.None; grafico.PixelOffsetMode = PixelOffsetMode.None;
                grafico.TranslateTransform(-margenFisicoX, -margenFisicoY);
                for (int fila = 0; fila < filas && posicion < total; fila++)
                for (int columna = 0; columna < columnas && posicion < total; columna++)
                {
                    float x = limites.Left + columna * anchoEtiqueta, y = limites.Top + fila * altoEtiqueta;
                    grafico.FillRectangle(Brushes.White, x, y, anchoEtiqueta, altoEtiqueta);
                    grafico.DrawString(nombre, fuenteNombre, Brushes.Black, new RectangleF(x + 8, y + 2, anchoEtiqueta - 16, 24), formato);
                    float inicio = x + (anchoEtiqueta - anchoBarras) / 2 + CodigoBarras.margenModulos * modulo;
                    inicio = (float)Math.Round(inicio * grafico.DpiX / 100f) * 100f / grafico.DpiX;
                    for (int i = 0; i < modulos.Length; i++)
                        if (modulos[i]) grafico.FillRectangle(Brushes.Black, inicio + i * modulo, y + 30, modulo, 60);
                    // El código completo puede ocupar dos líneas; las barras mantienen su escala física.
                    using var textoCodigo = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    grafico.DrawString(codigo, fuenteCodigo, Brushes.Black, new RectangleF(x + 6, y + 92, anchoEtiqueta - 12, 28), textoCodigo);
                    grafico.DrawString($"L {precio:N2}", fuentePrecio, Brushes.Black, new RectangleF(x + 8, y + 120, anchoEtiqueta - 16, 18), formato);
                    posicion++;
                }
            }
            finally { grafico.Restore(anterior); }
            e.HasMorePages = posicion < total;
        };
        return documento;
    }

    private void Imprimir(IWin32Window propietario)
    {
        try
        {
            using var documento = CrearDocumento();
            ImprimirDocumento(propietario, documento);
        }
        catch (Exception ex) { MensajesInterfaz.Mostrar(propietario, "No se pudieron imprimir las etiquetas. " + ex.Message, "Etiquetas", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private static void ImprimirDocumento(IWin32Window propietario, PrintDocument documento)
    {
        using var dialogo = new PrintDialog { Document = documento, UseEXDialog = true, AllowSomePages = false };
        if (dialogo.ShowDialog(propietario) == DialogResult.OK) documento.Print();
    }

    private void MostrarPrevia()
    {
        try
        {
            using var documento = CrearDocumento();
            if (!documento.PrinterSettings.IsValid) throw new InvalidOperationException("Configure una impresora en Windows para ver la impresión.");
            using var ventana = new FormularioTematico { Text = "Vista de impresión de etiquetas", Size = new Size(1000, 750), StartPosition = FormStartPosition.CenterParent };
            using var vista = new PrintPreviewControl { Dock = DockStyle.Fill, Document = documento, AutoZoom = true, UseAntiAlias = false };
            var acciones = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 110, AutoScroll = true };
            var imprimir = PantallaMaqueta.Boton("Imprimir…", true);
            imprimir.Click += (_, _) =>
            {
                try { ImprimirDocumento(ventana, documento); vista.InvalidatePreview(); }
                catch (Exception ex) { MensajesInterfaz.Mostrar(ventana, "No se pudieron imprimir las etiquetas. " + ex.Message, "Etiquetas"); }
            };
            var papel = PantallaMaqueta.Boton("Configurar papel…");
            papel.Click += (_, _) =>
            {
                try
                {
                    using var configuracion = new PageSetupDialog { Document = documento, EnableMetric = true };
                    if (configuracion.ShowDialog(ventana) == DialogResult.OK) { vista.StartPage = 0; vista.InvalidatePreview(); }
                }
                catch (Exception ex) { MensajesInterfaz.Mostrar(ventana, ex.Message, "Configurar papel"); }
            };
            // La vista no incluye una barra que imprima directamente sin seleccionar impresora.
            var anterior = PantallaMaqueta.Boton("Anterior"); var siguiente = PantallaMaqueta.Boton("Siguiente");
            var numeroPagina = new Label { Text = "Página 1", AutoSize = true, Margin = new Padding(12, 10, 12, 0) };
            anterior.Click += (_, _) => { vista.StartPage = Math.Max(0, vista.StartPage - 1); numeroPagina.Text = $"Página {vista.StartPage + 1} de {paginas}"; };
            siguiente.Click += (_, _) => { vista.StartPage = Math.Min(paginas - 1, vista.StartPage + 1); numeroPagina.Text = $"Página {vista.StartPage + 1} de {paginas}"; };
            acciones.Controls.AddRange([imprimir, papel, anterior, siguiente, numeroPagina]); ventana.Controls.Add(vista); ventana.Controls.Add(acciones); ventana.ShowDialog(this);
        }
        catch (Exception ex) { MensajesInterfaz.Mostrar(this, "No se pudo mostrar la impresión. " + ex.Message, "Etiquetas", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) imagen.Dispose();
        base.Dispose(disposing);
    }
}
