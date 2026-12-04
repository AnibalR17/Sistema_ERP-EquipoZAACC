using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Sistema_ERP;

internal static partial class ExportacionArchivos
{
    internal static void ReciboPdf(string ruta, string numero, string contenido)
    {
        using var conexion = Clases.Conexion.AbrirConexion();
        AutorizacionDatos.ExigirAlguno(conexion, Modulos.ventas, Modulos.apartados);
        ExportarReciboValidacion.Validar(contenido);
        GuardarArchivo(ruta, temporal =>
        {
            using var documento = new PdfDocument();
            documento.Info.Title = "Recibo de venta " + numero; documento.Info.Author = "Sistema ERP";
            var fuente = new XFont("Segoe UI", 10, XFontStyleEx.Regular);
            var titulo = new XFont("Segoe UI", 15, XFontStyleEx.Bold);
            var pie = new XFont("Segoe UI", 9, XFontStyleEx.Regular);
            PdfPage? pagina = null; XGraphics? grafico = null;
            double y = 0; const double margen = 40, altoLinea = 16;
            void NuevaPagina()
            {
                grafico?.Dispose(); pagina = documento.AddPage(); pagina.Size = PdfSharp.PageSize.A4;
                grafico = XGraphics.FromPdfPage(pagina);
                grafico.DrawString("Sistema ERP · Recibo de venta", titulo, XBrushes.Black, new XRect(margen, 28, pagina.Width.Point - 2 * margen, 25), XStringFormats.TopLeft);
                grafico.DrawLine(XPens.LightGray, margen, 60, pagina.Width.Point - margen, 60);
                grafico.DrawString("Página " + documento.PageCount, pie, XBrushes.Gray, new XRect(margen, pagina.Height.Point - 35, pagina.Width.Point - 2 * margen, 20), XStringFormats.TopLeft);
                y = 76;
            }
            try
            {
                NuevaPagina();
                foreach (string linea in contenido.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                {
                    string texto = new(linea.Replace("\t", "    ").Where(c => !char.IsControl(c)).ToArray());
                    foreach (string renglon in AjustarLinea(texto, grafico!, fuente, pagina!.Width.Point - 2 * margen).ToArray())
                    {
                        if (y + altoLinea > pagina!.Height.Point - 52) NuevaPagina();
                        if (renglon.Length > 0) grafico!.DrawString(renglon, fuente, XBrushes.Black,
                            new XRect(margen, y, pagina!.Width.Point - 2 * margen, altoLinea), XStringFormats.TopLeft);
                        y += altoLinea;
                    }
                }
            }
            finally { grafico?.Dispose(); }
            documento.Save(temporal);
        });
    }

    private static IEnumerable<string> AjustarLinea(string texto, XGraphics grafico, XFont fuente, double ancho)
    {
        if (texto.Length == 0) { yield return ""; yield break; }
        while (texto.Length > 0)
        {
            if (grafico.MeasureString(texto, fuente).Width <= ancho) { yield return texto; yield break; }
            int inicio = 1, fin = texto.Length, caben = 1;
            while (inicio <= fin)
            {
                int mitad = inicio + (fin - inicio) / 2;
                if (grafico.MeasureString(texto[..mitad], fuente).Width <= ancho) { caben = mitad; inicio = mitad + 1; }
                else fin = mitad - 1;
            }
            int espacio = texto.LastIndexOf(' ', Math.Min(caben - 1, texto.Length - 1));
            int corte = espacio > 0 ? espacio : caben;
            if (corte < texto.Length && char.IsHighSurrogate(texto[corte - 1]) && char.IsLowSurrogate(texto[corte])) corte = corte > 1 ? corte - 1 : 2;
            yield return texto[..corte].TrimEnd(); texto = texto[corte..].TrimStart();
        }
    }

    private static void GuardarArchivo(string ruta, Action<string> escribir)
    {
        string destino = Path.GetFullPath(ruta);
        string temporal = Path.Combine(Path.GetDirectoryName(destino)!, "." + Path.GetFileNameWithoutExtension(destino) + "." + Guid.NewGuid().ToString("N") + Path.GetExtension(destino));
        try { escribir(temporal); File.Move(temporal, destino, true); }
        finally { if (File.Exists(temporal)) File.Delete(temporal); }
    }
}
