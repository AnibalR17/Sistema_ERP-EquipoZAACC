using System.Data;
using Sistema_ERP;

internal static partial class Program
{
    private static void ProbarCatalogoPdf(string? muestra = null)
    {
        int comprobaciones = 0;
        void Comprobar(bool condicion, string caso) { Igual(true, condicion, caso); comprobaciones++; }
        string Normalizar(string texto) => System.Text.RegularExpressions.Regex.Replace(texto, @"\s", "");
        string carpeta = Path.Combine(Path.GetTempPath(), "ERP-catalogo-pdf-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(carpeta);
        try
        {
            using var productos = new DataTable();
            productos.Columns.Add("codigo_barras"); productos.Columns.Add("nombre"); productos.Columns.Add("categoria");
            productos.Columns.Add("stock_actual", typeof(int)); productos.Columns.Add("precio_unitario", typeof(decimal));
            productos.Columns.Add("activo", typeof(bool)); productos.Columns.Add("motivo_desactivacion");
            for (int i = 1; i <= 8; i++)
                productos.Rows.Add(i.ToString("D12"), new[] { "Café molido", "Cuaderno de notas", "Bolígrafo azul", "Carpeta tamaño carta" }[(i - 1) % 4],
                    i % 2 == 0 ? "Papelería" : "Artículos de oficina", i == 8 ? 0 : i * 3, i * 12.50m, i != 8,
                    i == 8 ? "Producto descontinuado" : DBNull.Value);
            string corto = Path.Combine(carpeta, "catalogo.pdf");
            Invocar("ExportacionArchivos", "EscribirCatalogoPdf", productos, corto, "Todas las tiendas", "", true);
            using (var documento = UglyToad.PdfPig.PdfDocument.Open(corto))
            {
                Comprobar(documento.NumberOfPages == 1, "El catálogo corto reúne la información y los productos en una página");
                string texto = Normalizar(documento.GetPage(1).Text);
                foreach (string dato in new[] { "Albor", "Catálogo de productos", "Todas las tiendas", "Todos los productos", "Incluir inactivos",
                    "Productos exportados", "Generado (Honduras)", "Precio base antes del ISV", "Producto", "Descripción", "Categoría",
                    "Stock", "Estado", "Motivo de desactivación", "000000000001", "Café molido", "12.50", "Inactivo", "Producto descontinuado", "Página 1 de 1" })
                    Comprobar(texto.Contains(Normalizar(dato)), "El reporte conserva " + dato);
                Comprobar(texto.IndexOf(Normalizar("Generado (Honduras)"), StringComparison.Ordinal)
                    < texto.IndexOf("000000000001", StringComparison.Ordinal), "La información general se presenta antes del primer producto");
                Comprobar(documento.GetPage(1).GetImages().Any(), "El reporte incorpora el símbolo de Albor");
                Comprobar(documento.GetPage(1).Letters.All(l => l.GlyphRectangle.Left >= 25 && l.GlyphRectangle.Right <= documento.GetPage(1).Width - 25),
                    "El texto del reporte corto queda dentro de los márgenes");
            }
            if (muestra is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(muestra))!);
                File.Copy(corto, muestra, true);
                Console.WriteLine("MUESTRA: " + Path.GetFullPath(muestra));
            }
            productos.Clear();
            for (int i = 1; i <= 100; i++)
                productos.Rows.Add(i == 1 ? new string('0', 38) + "123456789012" : "CAT-" + i.ToString("D8"), i == 100 ? "ÚLTIMO PRODUCTO DEL CATÁLOGO" : "Producto de prueba " + i,
                    "Categoría de prueba", i == 1 ? int.MaxValue : i, i == 1 ? 99999999.99m : 10m, false,
                    i % 10 == 0 ? new string('Ñ', 300) : "Producto de prueba inactivo");
            string largo = Path.Combine(carpeta, "catalogo-extenso.pdf");
            Invocar("ExportacionArchivos", "EscribirCatalogoPdf", productos, largo,
                "Sucursal de prueba con nombre largo para comprobar el encabezado", new string('X', 150), true);
            using (var documento = UglyToad.PdfPig.PdfDocument.Open(largo))
            {
                Comprobar(documento.NumberOfPages > 1, "Los catálogos largos continúan en otras páginas");
                string completo = Normalizar(string.Join("\n", documento.GetPages().Select(p => p.Text)));
                foreach (DataRow producto in productos.Rows)
                    Comprobar(completo.Contains((string)producto["codigo_barras"]), "El reporte conserva " + producto["codigo_barras"]);
                Comprobar(completo.Contains(Normalizar("ÚLTIMO PRODUCTO DEL CATÁLOGO")), "No se pierde el último producto");
                Comprobar(documento.GetPages().SelectMany(p => p.Letters).Count(l => l.Value == "Ñ") == 3000,
                    "Los motivos extensos se ajustan sin perder caracteres");
                foreach (var pagina in documento.GetPages())
                {
                    string texto = Normalizar(pagina.Text);
                    Comprobar(texto.Contains(Normalizar($"Página {pagina.Number} de {documento.NumberOfPages}")), "Las páginas tienen numeración completa");
                    Comprobar(texto.Contains(Normalizar("Descripción")) && texto.Contains(Normalizar("Precio base")), "Las páginas repiten los encabezados de la tabla");
                    Comprobar(pagina.Letters.All(l => l.GlyphRectangle.Left >= 25 && l.GlyphRectangle.Right <= pagina.Width - 25
                        && l.GlyphRectangle.Bottom >= 15 && l.GlyphRectangle.Top <= pagina.Height - 20), "El texto del catálogo extenso respeta los márgenes");
                }
            }
            if (muestra is not null)
            {
                string revision = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../tmp/pdfs/catalogo-extenso.pdf"));
                Directory.CreateDirectory(Path.GetDirectoryName(revision)!);
                File.Copy(largo, revision, true);
            }
            using var vista = new Catalogo_Productos();
            Comprobar(vista.Controls.Find("btnExportarCatalogoPdf", true).OfType<Button>().Single().Text == "Exportar PDF",
                "El catálogo ofrece el nuevo formato PDF en su botón de exportación");
            Console.WriteLine($"OK: {comprobaciones} comprobaciones del catálogo PDF, información inicial, códigos, acentos, formato, paginación y márgenes, sin SQL.");
        }
        finally
        {
            foreach (string archivo in Directory.EnumerateFiles(carpeta)) File.Delete(archivo);
            Directory.Delete(carpeta);
        }
    }
}
