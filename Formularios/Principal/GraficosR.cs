using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal sealed class GraficosR : FormularioTematico
{
    private readonly Func<CancellationToken, Task<string[]>> generarGraficos;
    private CancellationTokenSource? cancelacion;
    private readonly TabControl pestanas = new() { Dock = DockStyle.Fill };
    private readonly Label estado = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly ProgressBar progreso = new() { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30 };
    private readonly Button generar = new() { Text = "Generar de nuevo", AutoSize = true, Enabled = false };
    private readonly List<Image> imagenes = new();

    internal GraficosR() : this(ProyectoR.GenerarAsync) { }

    internal GraficosR(Func<CancellationToken, Task<string[]>> generarGraficos)
    {
        this.generarGraficos = generarGraficos ?? throw new ArgumentNullException(nameof(generarGraficos));
        Text = "Gráficos de ventas y compras en R";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1080, 760);
        MinimumSize = new Size(680, 480);
        ShowInTaskbar = false;

        var contenido = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(16) };
        contenido.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        contenido.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        contenido.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        contenido.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        contenido.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        contenido.Controls.Add(estado, 0, 0);
        contenido.Controls.Add(progreso, 0, 1);
        contenido.Controls.Add(pestanas, 0, 2);
        var acciones = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var cerrar = new Button { Text = "Cerrar", AutoSize = true, DialogResult = DialogResult.Cancel };
        var abrirProyecto = new Button { Text = "Abrir en RStudio", AutoSize = true };
        var abrirCarpeta = new Button { Text = "Abrir carpeta de gráficos", AutoSize = true };
        acciones.Controls.AddRange([cerrar, abrirProyecto, abrirCarpeta, generar]);
        contenido.Controls.Add(acciones, 0, 3);
        Controls.Add(contenido);
        CancelButton = cerrar;
        abrirProyecto.Click += (_, _) =>
        {
            try { ProyectoR.Abrir(); }
            catch (Exception ex) { MensajesInterfaz.Mostrar(this, ex.Message, "RStudio", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        abrirCarpeta.Click += (_, _) =>
        {
            try { ProyectoR.AbrirCarpetaGraficos(); }
            catch (Exception ex) { MensajesInterfaz.Mostrar(this, ex.Message, "Carpeta de gráficos", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        generar.Click += async (_, _) => await GenerarAsync();
        Shown += async (_, _) => await GenerarAsync();
        FormClosing += (_, _) => cancelacion?.Cancel();
    }

    private async Task GenerarAsync()
    {
        if (cancelacion is not null || IsDisposed || Disposing) return;
        using var ejecucion = new CancellationTokenSource();
        cancelacion = ejecucion;
        generar.Enabled = false;
        progreso.Visible = true;
        MensajesInterfaz.Actualizar(estado, "Generando gráficos con R…");
        LimpiarGraficos();
        try
        {
            string[] rutas = await generarGraficos(ejecucion.Token);
            if (IsDisposed || Disposing) return;
            string[] titulos = ["Comparación de exactitud", "Comité frente al modelo individual"];
            for (int i = 0; i < rutas.Length; i++)
            {
                // La copia en memoria permite regenerar los PNG sin bloquear los archivos.
                using var original = Image.FromFile(rutas[i]);
                var imagen = new Bitmap(original);
                imagenes.Add(imagen);
                var pagina = new TabPage(titulos[i]);
                pagina.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = imagen, SizeMode = PictureBoxSizeMode.Zoom });
                pestanas.TabPages.Add(pagina);
            }
            MensajesInterfaz.Actualizar(estado, "Gráficos guardados en " + ProyectoR.CarpetaGraficos);
        }
        catch (OperationCanceledException) when (ejecucion.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            LimpiarGraficos();
            MensajesInterfaz.Actualizar(estado, "No se pudieron generar los gráficos. Puedes volver a intentarlo.", error: true, notificar: false);
            MensajesInterfaz.Mostrar(this, ex.Message, "Gráficos en R", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            cancelacion = null;
            if (!IsDisposed && !Disposing)
            {
                progreso.Visible = false;
                generar.Enabled = true;
            }
        }
    }

    private void LimpiarGraficos()
    {
        foreach (TabPage pagina in pestanas.TabPages.Cast<TabPage>().ToArray()) pagina.Dispose();
        foreach (Image imagen in imagenes) imagen.Dispose();
        imagenes.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            cancelacion?.Cancel();
            LimpiarGraficos();
        }
        base.Dispose(disposing);
    }
}
