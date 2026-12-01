using System.Data;
using System.Security.Cryptography;
using ZXing.OneD;

namespace Sistema_ERP;

internal static class CodigoBarras
{
    internal const int margenModulos = 10;

    internal static string Generar()
    {
        Span<char> digitos = stackalloc char[18];
        digitos[0] = '2'; digitos[1] = '0';
        for (int i = 2; i < digitos.Length; i++) digitos[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        return new string(digitos);
    }

    internal static DataRow? BuscarProducto(DataTable tabla, string columna, string lectura)
    {
        string codigo = lectura.TrimEnd('\r', '\n', '\t');
        GuardarProductoValidacion.Codigo(codigo);
        DataRow? encontrado = null;
        foreach (DataRow fila in tabla.Rows)
        {
            if (fila.RowState == DataRowState.Deleted ||
                !string.Equals(Convert.ToString(fila[columna]), codigo, StringComparison.OrdinalIgnoreCase)) continue;
            if (encontrado is not null) throw new ArgumentException("El código coincide con más de un producto. Revise el catálogo antes de continuar.");
            encontrado = fila;
        }
        return encontrado;
    }

    internal static bool[] Modulos(string codigo)
    {
        ImprimirCodigoBarrasValidacion.Codigo(codigo);
        return new Code128Writer().encode(codigo);
    }

    internal static Bitmap CrearImagen(string codigo, int escala = 3, int alto = 100)
    {
        if (escala is < 1 or > 10 || alto is < 1 or > 2000) throw new ArgumentOutOfRangeException(nameof(escala));
        bool[] modulos = Modulos(codigo);
        var imagen = new Bitmap((modulos.Length + margenModulos * 2) * escala, alto);
        using var grafico = Graphics.FromImage(imagen);
        grafico.Clear(Color.White);
        for (int i = 0; i < modulos.Length; i++)
            if (modulos[i]) grafico.FillRectangle(Brushes.Black, (i + margenModulos) * escala, 0, escala, alto);
        return imagen;
    }
}
