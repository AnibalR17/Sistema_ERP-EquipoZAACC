using System.Data;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Reflection;
using System.Runtime.InteropServices;
using Sistema_ERP;
using ZXing;
using ZXing.Common;

internal static partial class Program
{
    private static void ProbarCodigoBarras()
    {
        int comprobaciones = 0;
        void Comprobar(bool condicion, string contexto) { Igual(true, condicion, contexto); comprobaciones++; }
        var generados = Enumerable.Range(0, 1000).Select(_ => (string)Invocar("CodigoBarras", "Generar")!).ToArray();
        Comprobar(generados.Distinct().Count() == generados.Length
            && generados.All(c => c.Length == 18 && c.StartsWith("20") && c.All(char.IsAsciiDigit)),
            "Los códigos internos son numéricos, distintos y aptos para Code 128");

        var lector = new BarcodeReaderGeneric
        {
            Options = new DecodingOptions { PossibleFormats = [BarcodeFormat.CODE_128], TryHarder = true, PureBarcode = true }
        };
        foreach (string codigo in new[] { "001234567890", "AB'[%]*-09", generados[0], new string('A', 50), "abc XYZ-123" })
        foreach (int escala in new[] { 1, 2, 3 })
        {
            using var imagen = (Bitmap)Invocar("CodigoBarras", "CrearImagen", codigo, escala, 60)!;
            Comprobar(Decodificar(imagen)?.Text == codigo, $"La imagen Code 128 se decodifica sin cambiar {codigo} a escala {escala}");
            Comprobar(Enumerable.Range(0, 10 * escala).All(x => imagen.GetPixel(x, 30).ToArgb() == Color.White.ToArgb()
                && imagen.GetPixel(imagen.Width - 1 - x, 30).ToArgb() == Color.White.ToArgb()),
                "Las dos zonas blancas laterales conservan al menos diez módulos");
        }

        foreach (string invalido in new[] { "", "0000", "CON-ACENTO-ñ", "ABC\nDEF", new string('A', 51) })
            Fallar(() => Invocar("CodigoBarras", "CrearImagen", invalido, 3, 60));
        foreach (int invalida in new[] { 0, 1001 }) Fallar(() => Invocar("ImprimirCodigoBarrasValidacion", "Cantidad", invalida));

        using var tabla = new DataTable(); tabla.Columns.Add("Codigo");
        tabla.Rows.Add("00123"); tabla.Rows.Add("123"); tabla.Rows.Add("AB'[%]*"); tabla.Rows.Add("Café");
        DataRow? Buscar(string lectura) => (DataRow?)Invocar("CodigoBarras", "BuscarProducto", tabla, "Codigo", lectura);
        Comprobar(ReferenceEquals(tabla.Rows[0], Buscar("00123\r\n\t")), "Se retiran terminadores del lector y se conservan ceros iniciales");
        Comprobar(ReferenceEquals(tabla.Rows[2], Buscar("ab'[%]*")), "Los códigos se comparan completos y sus símbolos son literales");
        Comprobar(ReferenceEquals(tabla.Rows[3], Buscar("Café")), "La lectura de productos existentes conserva caracteres que no son imprimibles en Code 128");
        tabla.DefaultView.RowFilter = "Codigo='123'";
        Comprobar(ReferenceEquals(tabla.Rows[0], Buscar("00123")), "La lectura recorre el catálogo cargado aunque un filtro oculte la fila");
        Comprobar(Buscar("0123") is null && Buscar("00123-OTRO") is null, "Una lectura parcial o desconocida no coincide con otro código");
        Fallar(() => Buscar("")); Fallar(() => Buscar(new string('X', 51)));
        tabla.Rows.Add("00123"); Fallar(() => Buscar("00123"));

        const BindingFlags instancia = BindingFlags.Instance | BindingFlags.NonPublic;
        var tipoEtiquetas = app.GetType("Sistema_ERP.EtiquetasProducto")!;
        using var etiquetas = (Form)Activator.CreateInstance(tipoEtiquetas, instancia, null,
            [new Producto { IdProducto = 1, CodigoBarras = generados[0], Nombre = "Producto de prueba", PrecioUnitario = 12.50m }], null)!;
        var cantidad = etiquetas.Controls.Find("cantidadEtiquetas", true).OfType<NumericUpDown>().Single();
        Comprobar(cantidad.Minimum == 1 && cantidad.Maximum == 1000, "La impresión permite elegir una cantidad acotada de etiquetas");
        cantidad.Value = 31;
        using var documento = (PrintDocument)tipoEtiquetas.GetMethod("CrearDocumento", instancia)!.Invoke(etiquetas, null)!;
        Comprobar(documento.DocumentName.Contains("Producto de prueba"), "El trabajo de impresión identifica el producto");
        if (documento.PrinterSettings.IsValid)
        {
            // Se dibuja en memoria; nunca se envía el documento a la impresora.
            using var pagina = new Bitmap(850, 1100); pagina.SetResolution(100, 100);
            using var grafico = Graphics.FromImage(pagina);
            var iniciar = typeof(PrintDocument).GetMethod("OnBeginPrint", instancia)!;
            var dibujar = typeof(PrintDocument).GetMethod("OnPrintPage", instancia)!;
            int Paginas()
            {
                iniciar.Invoke(documento, [new PrintEventArgs()]);
                int total = 0; bool quedan;
                do
                {
                    grafico.Clear(Color.White);
                    var argumentos = new PrintPageEventArgs(grafico, new Rectangle(30, 30, 790, 980),
                        new Rectangle(0, 0, 850, 1100), documento.DefaultPageSettings);
                    dibujar.Invoke(documento, [argumentos]); quedan = argumentos.HasMorePages;
                    if (++total > 31) throw new Exception("La impresión no termina de paginar.");
                } while (quedan);
                return total;
            }
            int paginas = Paginas();
            Comprobar(paginas > 1 && Paginas() == paginas,
                "El lote pagina y reinicia su posición al volver de la vista previa a la impresión");
            Comprobar(Decodificar(pagina)?.Text == generados[0],
                "Las barras dibujadas por el documento de impresión también se pueden leer");
            iniciar.Invoke(documento, [new PrintEventArgs()]);
            var papelPequeno = new PrintPageEventArgs(grafico, new Rectangle(30, 30, 10, 10),
                new Rectangle(0, 0, 100, 100), documento.DefaultPageSettings);
            dibujar.Invoke(documento, [papelPequeno]);
            Comprobar(papelPequeno.Cancel && !papelPequeno.HasMorePages,
                "Un papel insuficiente cancela la impresión sin comprimir ni recortar las barras");
        }
        Console.WriteLine($"OK: {comprobaciones} comprobaciones de generación, decodificación Code 128, lectura y etiquetas, sin enviar trabajos de impresión.");

        Result? Decodificar(Bitmap imagen)
        {
            var bits = imagen.LockBits(new Rectangle(Point.Empty, imagen.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var pixeles = new byte[bits.Stride * bits.Height]; Marshal.Copy(bits.Scan0, pixeles, 0, pixeles.Length);
                return lector.Decode(new RGBLuminanceSource(pixeles, imagen.Width, imagen.Height, RGBLuminanceSource.BitmapFormat.BGRA32));
            }
            finally { imagen.UnlockBits(bits); }
        }
    }
}
