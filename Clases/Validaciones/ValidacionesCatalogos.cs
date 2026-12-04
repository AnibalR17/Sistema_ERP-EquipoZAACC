using Sistema_ERP.Clases;

namespace Sistema_ERP;
internal static class CambiarEstadoDirectorioValidacion
{
    internal static void Validar(int id, bool activar, string motivo)
    {
        if (activar) ReactivarRegistroValidacion.Validar(id);
        else DesactivarRegistroValidacion.Validar(id, motivo);
    }
}

internal static class DesactivarRegistroValidacion
{
    internal static string MotivoCapturado(string texto)
    {
        return RegistrarMotivoValidacion.Validar(texto, maximo: 300);
    }

    internal static void Validar(int id, string motivo)
    {
        ValidacionDatos.IdPositivo(id);
        RegistrarMotivoValidacion.Validar(motivo, maximo: 300);
    }

    internal static void Cliente(string motivo)
    {
        RegistrarMotivoValidacion.Validar(motivo, maximo: 250);
    }
}

internal static class GuardarCategoriaValidacion
{
    internal static void NombreConsultable(string nombre) => ValidacionDatos.Nombre(nombre.Trim(), "Nombre de la categoría", maximo: 100);
    internal static void NombreDisponible(bool existe)
    {
        if (existe) throw new ErrorCampoValidacion("Nombre", "Ya existe una categoría con ese nombre, posiblemente inactiva.");
    }
    internal static void Validar(string nombre, string? descripcion, int? id = null)
    {
        NombreConsultable(nombre);
        Descripcion(descripcion);
        if (id.HasValue) ValidacionDatos.IdPositivo(id.Value, "idCategoria");
    }

    internal static void Captura(string nombre, string descripcion)
    {
        ErrorCampoValidacion.Comprobar("Nombre", () => NombreConsultable(nombre));
        Descripcion(descripcion);
    }

    private static void Descripcion(string? descripcion) => ValidacionDatos.Texto(descripcion?.Trim(), 300, "La descripción", false);
}

internal static class GuardarClienteValidacion
{

    internal static void Validar(Cliente cliente)
    {
        ValidacionDatos.Obligatorio(cliente.Nombre, "El nombre del cliente");
        cliente.Nombre = cliente.Nombre.Trim();
        cliente.Telefono = string.IsNullOrWhiteSpace(cliente.Telefono) ? null : cliente.Telefono.Trim();
        cliente.Correo = string.IsNullOrWhiteSpace(cliente.Correo) ? null : cliente.Correo.Trim();
        ValidacionDatos.Nombre(cliente.Nombre, "Nombre del cliente", maximo: 150);
        ValidacionDatos.Texto(cliente.Telefono, 30, "Teléfono", false);
        ValidacionDatos.Correo(cliente.Correo, maximo: 150);
    }
}

internal static class GuardarDirectorioValidacion
{
    internal static void Edicion(int id) => ValidacionDatos.IdPositivo(id);
    internal static void Validar(TipoDirectorio tipo, string nombre, string telefono, string correo, string identificador, string direccion, string contacto, int? tienda)
    {
        if (tipo == TipoDirectorio.Proveedores)
        {
            var proveedor = new Proveedor
            {
                NombreEmpresa = nombre,
                Telefono = telefono,
                Correo = correo,
                Rtn = identificador,
                Direccion = direccion,
                Contacto = contacto
            };
            GuardarProveedorValidacion.Validar(proveedor);
            return;
        }

        ValidacionDatos.Nombre(nombre.Trim(), "Nombre", maximo: 150);
        ValidacionDatos.Texto(telefono.Trim(), 30, "Teléfono", false);
        ValidacionDatos.Correo(correo);
        ValidacionDatos.Texto(identificador.Trim(), 30, "Identificador", tipo == TipoDirectorio.Empleados);
        ValidacionDatos.Texto(direccion.Trim(), 300, "Dirección", false);
        ValidacionDatos.Texto(contacto.Trim(), 150, "Contacto", false);
        if (tipo == TipoDirectorio.Empleados && !ValidacionDatos.IdValido(tienda))
            throw new ArgumentException("Introduce el código y selecciona la tienda del empleado.");
        if (tipo == TipoDirectorio.Clientes) ValidacionDatos.Ascii(identificador, "El documento fiscal");
    }
}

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
        if (!ValidacionDatos.IdValido(categoria)) throw new ErrorCampoValidacion("IdCategoria", "Seleccione una categoría.");
        if (!ValidacionDatos.IdValido(proveedor)) throw new ErrorCampoValidacion("IdProveedor", "Seleccione un proveedor.");
        return (categoria!.Value, proveedor!.Value);
    }

    internal static void CodigoDisponible(bool existe)
    {
        if (existe) throw new ErrorCampoValidacion("CodigoBarras", "Ya existe un producto con ese código de barras.");
    }

    internal static void Validar(Producto producto)
    {
        Captura(producto.CodigoBarras, producto.Nombre, producto.PrecioUnitario, producto.IdCategoria, producto.IdProveedor);
    }
}

internal static class GuardarProveedorValidacion
{
    internal static void Edicion(int id) => ValidacionDatos.IdPositivo(id, "IdProveedor");
    internal static void RtnDisponible(bool existe)
    {
        if (existe) throw new ErrorCampoValidacion("RTN", "Ya existe un proveedor con ese RTN.");
    }

    internal static void Validar(Proveedor proveedor)
    {
        ValidacionDatos.Nombre(proveedor.NombreEmpresa.Trim(), "Nombre de empresa", maximo: 150);
        ValidacionDatos.Texto(proveedor.Rtn.Trim(), 30, "RTN", false);
        ValidacionDatos.Ascii(proveedor.Rtn, "El RTN");
        ValidacionDatos.Nombre(proveedor.Contacto.Trim(), "Contacto", opcional: true, maximo: 150);
        ValidacionDatos.Texto(proveedor.Telefono.Trim(), 30, "Teléfono", false);
        ValidacionDatos.Correo(proveedor.Correo);
        ValidacionDatos.Texto(proveedor.Direccion.Trim(), 300, "Dirección", false);
    }
}

internal static class GuardarTiendaValidacion
{
    internal static void Edicion(int id) => ValidacionDatos.IdPositivo(id, "idTienda");

    internal static void Validar(string codigo, string nombre, string direccion, string telefono)
    {
        ValidacionDatos.Texto(codigo.Trim(), 20, "Código de la tienda", true);
        ValidacionDatos.Ascii(codigo, "El código");
        ValidacionDatos.Nombre(nombre.Trim(), "Nombre de la tienda", maximo: 100);
        ValidacionDatos.Texto(direccion.Trim(), 300, "Dirección", false);
        ValidacionDatos.Texto(telefono.Trim(), 30, "Teléfono", false);
    }
}

internal static class ReactivarRegistroValidacion
{
    internal static void Validar(int id, string parametro = "id") => ValidacionDatos.IdPositivo(id, parametro);
}
