namespace Sistema_ERP;

internal static class IniciarSesionValidacion
{
    internal const int MaximoClave = 128;
    private const int minimoUsuario = 3, maximoUsuario = 50;

    internal static bool Credenciales(string usuario, string clave) =>
        usuario.Length is >= minimoUsuario and <= maximoUsuario && ClaveValida(clave);

    internal static bool ClaveValida(string clave) => clave.Length is >= 1 and <= MaximoClave;

    internal static void Usuario(string usuario)
    {
        if (usuario.Length == 0) throw new ArgumentException("Escribe tu usuario.");
        if (usuario.Length < minimoUsuario) throw new ArgumentException($"El usuario debe tener al menos {minimoUsuario} caracteres.");
        ValidacionDatos.Longitud(usuario, maximoUsuario, "El usuario");
    }

    internal static void Clave(string clave, bool obligatoria = true)
    {
        if (obligatoria && clave.Length == 0) throw new ArgumentException("Escribe tu contraseña.");
        ValidacionDatos.Longitud(clave, MaximoClave, "La contraseña");
    }
}
