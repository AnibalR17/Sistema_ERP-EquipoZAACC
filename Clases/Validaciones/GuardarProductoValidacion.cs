using Sistema_ERP.Clases;

namespace Sistema_ERP;

internal static class GuardarProductoValidacion
{
    internal static void CodigoConsultable(string codigo) => ValidacionDatos.NoSoloCeros(codigo, "Código de barras");

    internal static void Codigo(string? codigo) => ValidacionDatos.Texto(codigo?.Trim(), 50, "El código de barras", true);
    internal static void Nombre(string? nombre) => ValidacionDatos.Nombre(nombre?.Trim(), "Nombre del producto", maximo: 150);
    internal static void Precio(decimal precio) => ValidacionDatos.Importe(precio, "El precio unitario", maximo: ValidacionDatos.MaximoPrecioProducto);

    internal static (int Categoria, int Proveedor) Captura(string codigo, string nombre, decimal precio, int? categoria, int? proveedor)
    {
        ErrorCampoValidacion.Comprobar("CodigoBarras", () => Codigo(codigo));
        ErrorCampoValidacion.Comprobar("Nombre", () => Nombre(nombre));
        ErrorCampoValidacion.Comprobar("PrecioUnitario", () => Precio(precio));
        if (!ValidacionDatos.IdValido(categoria)) throw new ErrorCampoValidacion("IdCategoria", "Seleccione una categoria.");
        if (!ValidacionDatos.IdValido(proveedor)) throw new ErrorCampoValidacion("IdProveedor", "Seleccione un proveedor.");
        return (categoria!.Value, proveedor!.Value);
    }

    internal static void CodigoDisponible(bool existe)
    {
        if (existe) throw new ErrorCampoValidacion("CodigoBarras", "Ya existe un producto con ese codigo de barras.");
    }

    internal static void Validar(Producto producto)
    {
        Captura(producto.CodigoBarras, producto.Nombre, producto.PrecioUnitario, producto.IdCategoria, producto.IdProveedor);
    }
}
