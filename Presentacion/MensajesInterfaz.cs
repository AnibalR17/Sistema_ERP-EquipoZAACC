using System.Media;

namespace Sistema_ERP;

internal static class MensajesInterfaz
{
    internal static Action SonidoError { get; set; } = SystemSounds.Hand.Play;

    internal static void Actualizar(Control control, string texto, bool error = false, bool exito = false, bool notificar = true)
    {
        control.Text = texto;
        control.ForeColor = error ? ProductoEstilo.Error : exito ? ProductoEstilo.Exito : ProductoEstilo.TextoSecundario;
        control.AccessibleDescription = error ? "Error: " + texto : texto;
        if (error && notificar) SonidoError();
    }

    internal static void ErrorCampo(Control campo, string mensaje)
    {
        campo.ForeColor = ProductoEstilo.Error;
        campo.AccessibleDescription = "Error: " + mensaje;
        SonidoError();
    }

    internal static DialogResult Mostrar(string texto, string titulo = "Revisa los datos",
        MessageBoxButtons botones = MessageBoxButtons.OK, MessageBoxIcon icono = MessageBoxIcon.Error,
        MessageBoxDefaultButton predeterminado = MessageBoxDefaultButton.Button1)
        => Mostrar(null, texto, titulo, botones, icono, predeterminado);

    internal static DialogResult Mostrar(IWin32Window? propietario, string texto, string titulo = "Revisa los datos",
        MessageBoxButtons botones = MessageBoxButtons.OK, MessageBoxIcon icono = MessageBoxIcon.Error,
        MessageBoxDefaultButton predeterminado = MessageBoxDefaultButton.Button1)
    {
        if (botones != MessageBoxButtons.OK || icono is not (MessageBoxIcon.Error or MessageBoxIcon.Warning))
            return MessageBox.Show(propietario, texto, titulo, botones, icono, predeterminado);
        using var ventana = CrearError(texto, titulo);
        ventana.Shown += (_, _) => SonidoError();
        return ventana.ShowDialog(propietario);
    }

    internal static Form CrearError(string texto, string titulo)
    {
        var ventana = new FormularioTematico
        {
            Name = "dialogoError", Text = titulo, ClientSize = new Size(620, 310),
            MinimumSize = new Size(420, 260), StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false, MinimizeBox = false, MaximizeBox = false,
            Font = new Font("Segoe UI", 11F), Padding = new Padding(24)
        };
        var filas = PantallaMaqueta.Filas(42, -100, 52);
        var encabezado = new Label
        {
            Text = "⚠ " + titulo, Name = "tituloError", Dock = DockStyle.Fill,
            ForeColor = ProductoEstilo.Error, Font = new Font("Segoe UI", 14F, FontStyle.Bold)
        };
        var mensaje = new TextBox
        {
            Name = "mensajeError", Text = texto, Dock = DockStyle.Fill,
            Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical, ForeColor = ProductoEstilo.Error,
            AccessibleName = "Detalle del error", AccessibleDescription = texto
        };
        var aceptar = PantallaMaqueta.Boton("Aceptar", true);
        aceptar.DialogResult = DialogResult.OK;
        var acciones = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        acciones.Controls.Add(aceptar);
        filas.Controls.Add(encabezado, 0, 0); filas.Controls.Add(mensaje, 0, 1); filas.Controls.Add(acciones, 0, 2);
        ventana.Controls.Add(filas); ventana.AcceptButton = ventana.CancelButton = aceptar;
        return ventana;
    }
}
