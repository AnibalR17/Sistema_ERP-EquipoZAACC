
namespace Sistema_ERP;
internal static class ImprimirCodigoBarrasValidacion
{
    internal static void Codigo(string codigo)
    {
        GuardarProductoValidacion.Codigo(codigo);
        if (codigo.Any(c => c < ' ' || c > '~'))
            throw new ArgumentException("Para imprimir en Code 128, el código debe contener únicamente letras sin acentos, números y símbolos ASCII imprimibles.");
    }

    internal static void Cantidad(int cantidad)
    {
        if (cantidad is < 1 or > 1000) throw new ArgumentException("Seleccione entre 1 y 1000 etiquetas.");
    }
}
