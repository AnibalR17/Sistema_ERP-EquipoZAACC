using System.Data;

namespace Sistema_ERP;

internal record PermisoAsignable(int Id, string Modulo, string Accion, string Descripcion, bool Activo);

internal static class AsignarPermisoRolValidacion
{
    internal static HashSet<int> IncluirCreados(DataTable catalogo, IEnumerable<int> seleccion, IEnumerable<int> creados)
    {
        var elegidos = seleccion.ToHashSet();
        var nuevos = creados.ToHashSet();
        var iniciales = new HashSet<int>();
        var permisos = catalogo.AsEnumerable().Select(f => new PermisoAsignable(f.Field<int>("Id"),
            f.Field<string>("Modulo")!, f.Field<string>("Accion")!, "", f.Field<bool>("activo"))).ToArray();
        foreach (var permiso in permisos.Where(p => nuevos.Contains(p.Id) && PuedeAsignar(p, permisos)))
            Cambiar(permiso, true, permisos, elegidos, iniciales);
        return elegidos;
    }
    internal static bool Accion(PermisoAsignable permiso, string accion) => string.Equals(permiso.Accion, accion, StringComparison.OrdinalIgnoreCase);

    private static PermisoAsignable? Consulta(PermisoAsignable permiso, IEnumerable<PermisoAsignable> permisos) =>
        permisos.FirstOrDefault(p => p.Activo && string.Equals(p.Modulo, permiso.Modulo, StringComparison.OrdinalIgnoreCase) && Accion(p, "CONSULTAR"));

    internal static bool PuedeAsignar(PermisoAsignable permiso, IEnumerable<PermisoAsignable> permisos) =>
        permiso.Activo && (!Accion(permiso, "GESTIONAR") || Consulta(permiso, permisos) is not null);

    internal static void Cambiar(PermisoAsignable permiso, bool marcar, IReadOnlyCollection<PermisoAsignable> modulo,
        HashSet<int> seleccionados, IReadOnlySet<int> iniciales)
    {
        if (marcar)
        {
            if (!permiso.Activo && !iniciales.Contains(permiso.Id)) throw new InvalidOperationException("No se pueden asignar permisos inactivos.");
            if (permiso.Activo && Accion(permiso, "GESTIONAR"))
            {
                var consulta = Consulta(permiso, modulo);
                if (consulta is null) throw new InvalidOperationException("Este módulo necesita un permiso CONSULTAR activo para asignar GESTIONAR.");
                seleccionados.Add(consulta.Id);
            }
            seleccionados.Add(permiso.Id);
        }
        else
        {
            seleccionados.Remove(permiso.Id);
            if (Accion(permiso, "CONSULTAR")) seleccionados.ExceptWith(modulo.Where(p =>
                string.Equals(p.Modulo, permiso.Modulo, StringComparison.OrdinalIgnoreCase) && Accion(p, "GESTIONAR")).Select(p => p.Id));
        }
    }

    internal static string? SeleccionarModulo(IEnumerable<PermisoAsignable> permisos, HashSet<int> seleccionados)
    {
        var activos = permisos.Where(p => p.Activo).ToArray();
        var asignables = activos.Where(p => PuedeAsignar(p, activos)).ToArray();
        seleccionados.UnionWith(asignables.Select(p => p.Id));
        return asignables.Length != activos.Length
            ? "No se asignó GESTIONAR porque este módulo no tiene un permiso CONSULTAR activo." : null;
    }
}
