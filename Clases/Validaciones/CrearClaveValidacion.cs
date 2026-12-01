namespace Sistema_ERP;

internal static class CrearClaveValidacion
{
    internal static void Validar(string clave)
    {
        if (clave.Length is < 12 or > IniciarSesionValidacion.MaximoClave) throw new ArgumentException($"La contraseña debe tener entre 12 y {IniciarSesionValidacion.MaximoClave} caracteres.");
        ValidacionDatos.NoSoloCeros(clave, "Contraseña");
    }
}
