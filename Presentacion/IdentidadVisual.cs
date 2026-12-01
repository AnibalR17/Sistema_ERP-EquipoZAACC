namespace Sistema_ERP;

internal static class IdentidadVisual
{
    internal const string Nombre = "Albor";
    internal const string Lema = "Un nuevo día para tu negocio.";

    private static readonly Lazy<Bitmap?> simbolo = new(() =>
    {
        using var archivo = typeof(IdentidadVisual).Assembly.GetManifestResourceStream("Sistema_ERP.Marca.Simbolo.png");
        if (archivo is null) return null;
        using var imagen = Image.FromStream(archivo);
        return new Bitmap(imagen);
    });

    private static readonly Lazy<Icon> icono = new(() =>
    {
        using var archivo = typeof(IdentidadVisual).Assembly.GetManifestResourceStream("Sistema_ERP.Marca.Icono.ico");
        if (archivo is null) return (Icon)SystemIcons.Application.Clone();
        using var original = new Icon(archivo);
        return (Icon)original.Clone();
    });

    internal static Icon Icono => icono.Value;

    internal static void PrepararMarca(Label etiqueta)
    {
        etiqueta.AutoSize = false;
        etiqueta.Text = Nombre;
        etiqueta.AccessibleName = Nombre;
        etiqueta.ForeColor = ProductoEstilo.TextoAcento;
        // Se dibuja al tamaño del control para conservar nitidez al cambiar de DPI.
        etiqueta.Paint += (_, e) =>
        {
            Color fondo = etiqueta.BackColor.A == 0
                ? etiqueta.Parent?.BackColor ?? ProductoEstilo.Lateral : etiqueta.BackColor;
            using var pincel = new SolidBrush(fondo);
            e.Graphics.FillRectangle(pincel, etiqueta.ClientRectangle);
            int inicioTexto = 0;
            if (simbolo.Value is Bitmap imagen)
            {
                int lado = Math.Min(etiqueta.Height, (int)(40 * etiqueta.DeviceDpi / 96f));
                int espacio = (int)(8 * etiqueta.DeviceDpi / 96f);
                var destino = new Rectangle(0, (etiqueta.Height - lado) / 2, lado, lado);
                e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(imagen, destino);
                inicioTexto = lado + espacio;
            }
            var texto = new Rectangle(inicioTexto, 0,
                Math.Max(0, etiqueta.Width - inicioTexto), etiqueta.Height);
            TextRenderer.DrawText(e.Graphics, Nombre, etiqueta.Font, texto, ProductoEstilo.TextoAcento,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        };
    }
}
