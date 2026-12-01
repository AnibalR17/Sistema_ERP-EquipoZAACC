using System.Globalization;
using System.Net.Mail;

namespace Sistema_ERP;

internal static class ValidacionDatos
{
    internal const decimal MaximoImporte = 9999999999999999.99m;
    internal const decimal MaximoPrecioProducto = 99999999.99m;

    internal static bool IdValido(int? id) => id is > 0;

    internal static void IdPositivo(int id, string parametro = "id")
    {
        if (!IdValido(id)) throw new ArgumentOutOfRangeException(parametro);
    }

    internal static void Obligatorio(string? texto, string campo)
    {
        if (string.IsNullOrWhiteSpace(texto)) throw new ArgumentException(campo + " es obligatorio.");
    }

    internal static void Longitud(string? texto, int maximo, string campo)
    {
        if (texto?.Length > maximo) throw new ArgumentException($"{campo} admite hasta {maximo} caracteres.");
    }

    internal static void Ascii(string? texto, string campo, bool imprimible = false)
    {
        if (texto?.Any(c => c > 127 || imprimible && char.IsControl(c)) == true)
            throw new ArgumentException(campo + (imprimible ? " debe usar caracteres ASCII imprimibles." : " debe contener caracteres ASCII."));
    }

    internal static void Texto(string? texto, int maximo, string campo, bool obligatorio, bool ascii = false)
    {
        if (obligatorio) Obligatorio(texto, campo);
        NoSoloCeros(texto, campo);
        Longitud(texto, maximo, campo);
        if (ascii) Ascii(texto, campo, imprimible: true);
    }

    internal static bool ImporteValido(decimal importe, bool permitirCero = false, decimal maximo = MaximoImporte) =>
        (permitirCero ? importe >= 0 : importe > 0) && importe <= maximo && decimal.Round(importe, 2) == importe;

    internal static void Importe(decimal importe, string campo = "El importe", bool permitirCero = false, decimal maximo = MaximoImporte)
    {
        if (!ImporteValido(importe, permitirCero, maximo))
            throw new ArgumentException($"{campo} debe ser {(permitirCero ? "no negativo" : "positivo")}, con hasta dos decimales y dentro del rango permitido.");
    }

    internal static decimal SumarImportes(decimal total, decimal importe)
    {
        if (!ImporteValido(total, permitirCero: true) || !ImporteValido(importe, permitirCero: true) || total > MaximoImporte - importe)
            throw new ArgumentException("El subtotal o total supera el importe permitido (decimal 18,2).");
        return total + importe;
    }

    internal static void Lineas<T>(IReadOnlyCollection<T> lineas, Func<T, int> producto, Func<T, int> cantidad, string mensaje)
    {
        if (lineas.Count == 0 || lineas.Any(l => !IdValido(producto(l)) || cantidad(l) <= 0)
            || lineas.Select(producto).Distinct().Count() != lineas.Count)
            throw new ArgumentException(mensaje);
    }

    internal static bool MismaVersion(byte[]? actual, byte[]? esperada) =>
        actual is null ? esperada is null : esperada is not null && actual.SequenceEqual(esperada);

    internal static void Estado(string? actual, string esperado, string mensaje)
    {
        if (actual != esperado) throw new InvalidOperationException(mensaje);
    }

    internal static bool SoloCeros(string? valor)
    {
        bool contieneCero = false;
        foreach (char caracter in valor ?? "")
        {
            if (char.IsDigit(caracter) && char.GetNumericValue(caracter) == 0)
                contieneCero = true;
            else if (!char.IsWhiteSpace(caracter) && caracter is not ('-' or '+' or '(' or ')' or '.' or ',' or '/' or '\\'))
                return false;
        }
        return contieneCero;
    }

    internal static void NoSoloCeros(string? valor, string campo)
    {
        if (SoloCeros(valor)) throw new ArgumentException($"El campo «{campo}» no puede contener solo ceros.");
    }

    internal static bool NombreValido(string? valor, bool opcional = false) =>
        (opcional && string.IsNullOrWhiteSpace(valor)) || (valor?.Count(char.IsLetter) ?? 0) >= 3;

    internal static void Nombre(string? valor, string campo, bool opcional = false, int maximo = int.MaxValue)
    {
        Texto(valor, maximo, campo, obligatorio: !opcional);
        if (!NombreValido(valor, opcional))
            throw new ArgumentException($"El campo «{campo}» debe contener al menos 3 letras.");
    }

    internal static bool CorreoValido(string? valor, int maximo = 254)
    {
        if (string.IsNullOrWhiteSpace(valor)) return true;
        string texto = valor.Trim();
        if (texto.Length > maximo || texto.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))
            || !MailAddress.TryCreate(texto, out var correo) || correo.Address != texto
            || correo.User.Length > 64 || correo.User.StartsWith('.') || correo.User.EndsWith('.') || correo.User.Contains(".."))
            return false;
        try
        {
            string dominio = new IdnMapping { UseStd3AsciiRules = true }.GetAscii(correo.Host);
            string[] partes = dominio.Split('.');
            return dominio.Length <= 253 && partes.Length >= 2
                && partes.All(p => p.Length is >= 1 and <= 63 && p[0] != '-' && p[^1] != '-'
                    && p.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
                && partes[^1].Length >= 2 && partes[^1].Any(char.IsAsciiLetter);
        }
        catch (ArgumentException) { return false; }
    }

    internal static void Correo(string? valor, string campo = "Correo", int maximo = 254)
    {
        NoSoloCeros(valor, campo);
        if (!CorreoValido(valor, maximo))
            throw new ArgumentException($"El campo «{campo}» debe contener un correo válido, como usuario@dominio.com, de hasta {maximo} caracteres.");
    }
}
