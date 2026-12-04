using System.Data;
using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Sistema_ERP;

internal static partial class ExportacionArchivos
{
    internal static void CatalogoPdf(DataTable productos, string ruta, string tienda, string filtro, bool incluirInactivos)
    {
        AutorizacionDatos.Exigir(Modulos.productos);
        ExportarCatalogoValidacion.Validar(productos.Rows.Count);
        GuardarArchivo(ruta, temporal => EscribirCatalogoPdf(productos, temporal, tienda, filtro, incluirInactivos));
    }

    private static void EscribirCatalogoPdf(DataTable productos, string ruta, string tienda, string filtro, bool incluirInactivos)
    {
        using var documento = new PdfDocument();
        documento.Info.Title = "Catálogo de productos";
        documento.Info.Author = IdentidadVisual.Nombre;
        using var recurso = typeof(IdentidadVisual).Assembly.GetManifestResourceStream("Sistema_ERP.Marca.Simbolo.png");
        using var logo = recurso is null ? null : XImage.FromStream(recurso);
        var marca = new XFont("Segoe UI", 16, XFontStyleEx.Regular);
        var titulo = new XFont("Segoe UI", 15, XFontStyleEx.Bold);
        var encabezado = new XFont("Segoe UI", 8, XFontStyleEx.Bold);
        var cuerpo = new XFont("Segoe UI", 8.5, XFontStyleEx.Regular);
        var pie = new XFont("Segoe UI", 8, XFontStyleEx.Regular);
        var cultura = CultureInfo.GetCultureInfo("es-HN");
        string generado = InicioDatos.AhoraHonduras.ToString("dd/MM/yyyy HH:mm:ss", cultura);
        string[] titulos = ["Producto", "Descripción", "Categoría", "Stock", "Precio base\n(L)", "Estado", "Motivo de\ndesactivación"];
        double[] proporciones = [.14, .27, .13, .12, .13, .09, .12];
        const double margen = 32, altoLinea = 11, relleno = 4;
        PdfPage? pagina = null;
        XGraphics? grafico = null;
        double y = 0, inicioTabla = 0;
        double[] anchos = [];

        string[] Ajustar(string texto, XFont fuente, double ancho) => texto.Replace("\r\n", "\n").Replace('\r', '\n')
            .Split('\n').SelectMany(linea => AjustarLinea(new string(linea.Where(c => !char.IsControl(c)).ToArray()), grafico!, fuente, ancho)).ToArray();

        void Campo(string etiqueta, string valor)
        {
            double ancho = pagina!.Width.Point - 2 * margen;
            var lineas = Ajustar(valor, cuerpo, ancho - 120);
            grafico!.DrawString(etiqueta + ":", encabezado, XBrushes.Black, new XRect(margen, y, 116, altoLinea), XStringFormats.TopLeft);
            for (int i = 0; i < lineas.Length; i++)
                grafico.DrawString(lineas[i], cuerpo, XBrushes.Black, new XRect(margen + 120, y + i * altoLinea, ancho - 120, altoLinea), XStringFormats.TopLeft);
            y += Math.Max(1, lineas.Length) * altoLinea + 3;
        }

        void NuevaPagina(bool primera)
        {
            grafico?.Dispose();
            pagina = documento.AddPage(); pagina.Size = PdfSharp.PageSize.A4;
            grafico = XGraphics.FromPdfPage(pagina);
            double ancho = pagina.Width.Point - 2 * margen;
            anchos = proporciones.Select(p => p * ancho).ToArray();
            if (logo is not null) grafico.DrawImage(logo, margen, 28, 42, 42);
            grafico.DrawString(IdentidadVisual.Nombre + " · Sistema ERP", marca, XBrushes.Black,
                new XRect(margen + 50, 31, ancho - 50, 24), XStringFormats.TopCenter);
            grafico.DrawString("Catálogo de productos", titulo, XBrushes.Black,
                new XRect(margen, 66, ancho, 24), XStringFormats.TopCenter);
            grafico.DrawLine(XPens.Black, margen, 92, margen + ancho, 92);
            y = 102;
            Campo("Tienda", tienda);
            if (primera)
            {
                Campo("Búsqueda", filtro.Length == 0 ? "Todos los productos" : filtro);
                Campo("Incluir inactivos", incluirInactivos ? "Sí" : "No");
                Campo("Productos exportados", productos.Rows.Count.ToString(cultura));
            }
            Campo("Generado (Honduras)", generado);
            if (primera)
            {
                Campo("Precio", "Precio base antes del ISV, en lempiras (L)");
                Campo("Stock", "Existencia de la tienda seleccionada, o stock total de todas las tiendas");
            }
            y += 8;
            var lineas = titulos.Select((t, i) => Ajustar(t, encabezado, anchos[i] - 2 * relleno)).ToArray();
            double alto = lineas.Max(l => l.Length) * altoLinea + 2 * relleno;
            grafico.DrawLine(XPens.Black, margen, y, margen + ancho, y);
            double x = margen;
            for (int i = 0; i < titulos.Length; i++)
            {
                for (int j = 0; j < lineas[i].Length; j++)
                    grafico.DrawString(lineas[i][j], encabezado, XBrushes.Black,
                        new XRect(x + relleno, y + relleno + j * altoLinea, anchos[i] - 2 * relleno, altoLinea), XStringFormats.TopLeft);
                x += anchos[i];
            }
            y += alto;
            grafico.DrawLine(XPens.Black, margen, y, margen + ancho, y);
            inicioTabla = y;
        }

        try
        {
            NuevaPagina(true);
            foreach (DataRow producto in productos.Rows)
            {
                string[] valores = [Convert.ToString(producto["codigo_barras"]) ?? "", Convert.ToString(producto["nombre"]) ?? "",
                    Convert.ToString(producto["categoria"]) ?? "", Convert.ToInt32(producto["stock_actual"]).ToString("N0", cultura),
                    Convert.ToDecimal(producto["precio_unitario"]).ToString("N2", cultura), Convert.ToBoolean(producto["activo"]) ? "Activo" : "Inactivo",
                    Convert.ToString(producto["motivo_desactivacion"]) ?? ""];
                var lineas = valores.Select((v, i) => Ajustar(v, cuerpo, anchos[i] - 2 * relleno)).ToArray();
                int total = lineas.Max(l => l.Length), desde = 0;
                double limite = pagina!.Height.Point - 46;
                double alto = total * altoLinea + 2 * relleno;
                if (y + alto > limite && y > inicioTabla && alto <= limite - inicioTabla) NuevaPagina(false);
                while (desde < total)
                {
                    int caben = (int)Math.Floor((limite - y - 2 * relleno) / altoLinea);
                    if (caben <= 0) { NuevaPagina(false); continue; }
                    int cantidad = Math.Min(caben, total - desde);
                    double x = margen;
                    for (int i = 0; i < valores.Length; i++)
                    {
                        for (int j = 0; j < cantidad; j++)
                        {
                            string texto = desde + j < lineas[i].Length ? lineas[i][desde + j] : "";
                            if (i == 0 && j == 0 && desde > 0 && texto.Length == 0) texto = "(continúa)";
                            grafico!.DrawString(texto, cuerpo, XBrushes.Black,
                                new XRect(x + relleno, y + relleno + j * altoLinea, anchos[i] - 2 * relleno, altoLinea),
                                i is 3 or 4 ? XStringFormats.TopRight : XStringFormats.TopLeft);
                        }
                        x += anchos[i];
                    }
                    y += cantidad * altoLinea + 2 * relleno;
                    grafico!.DrawLine(XPens.LightGray, margen, y, pagina.Width.Point - margen, y);
                    desde += cantidad;
                    if (desde < total) NuevaPagina(false);
                }
            }
        }
        finally { grafico?.Dispose(); }
        for (int i = 0; i < documento.PageCount; i++)
        {
            var hoja = documento.Pages[i];
            using var footer = XGraphics.FromPdfPage(hoja, XGraphicsPdfPageOptions.Append);
            footer.DrawString(IdentidadVisual.Nombre, pie, XBrushes.Gray,
                new XRect(margen, hoja.Height.Point - 29, 100, 12), XStringFormats.TopLeft);
            footer.DrawString($"Página {i + 1} de {documento.PageCount}", pie, XBrushes.Gray,
                new XRect(margen, hoja.Height.Point - 29, hoja.Width.Point - 2 * margen, 12), XStringFormats.TopRight);
        }
        documento.Save(ruta);
    }
}
