using System.Data;

namespace Sistema_ERP
{
    public sealed partial class Notificaciones : FormularioTematico
    {
        private readonly Func<Task<DataTable>> cargar;
        private bool cargando;

        internal event Action<DataTable>? Actualizadas;
        internal event Action? ErrorCarga;

        public Notificaciones() : this(
            () => Task.Run(() => InventarioDatos.AlertasStock()), InventarioDatos.descripcionAlerta) { }

        internal Notificaciones(Func<Task<DataTable>> cargar, string criterio)
        {
            this.cargar = cargar ?? throw new ArgumentNullException(nameof(cargar));
            InitializeComponent();
            descripcion.Text = criterio;
            if (ModoDiseno.Activo(this)) return;
            ProductoEstilo.Boton(actualizar);
            RecargaManual.Preparar(actualizar);
            ProductoEstilo.Boton(cerrar, true);
            actualizar.Width = cerrar.Width = 120;
            actualizar.Click += async (_, _) => await CargarAlertas();
            Shown += async (_, _) => await CargarAlertas();
        }

        private async Task CargarAlertas()
        {
            if (cargando || ModoDiseno.Activo(this)) return;
            cargando = true;
            actualizar.Enabled = false;
            MensajesInterfaz.Actualizar(estado, "Consultando existencias por tienda...");
            MensajesInterfaz.Actualizar(resumen, "Consultando alertas...");
            tablaAlertas.DataSource = null;
            try
            {
                DataTable datos = await cargar();
                if (IsDisposed || Disposing) return;
                tablaAlertas.DataSource = datos;
                MensajesInterfaz.Actualizar(resumen, datos.Rows.Count == 0
                    ? "No hay alertas de stock con el criterio indicado."
                    : $"{datos.Rows.Count} {(datos.Rows.Count == 1 ? "producto por tienda requiere" : "productos por tienda requieren")} revisión.");
                MensajesInterfaz.Actualizar(estado, $"Datos consultados: {DateTime.Now:dd/MM/yyyy HH:mm:ss}. Reiniciar vuelve a consultar las existencias actuales.");
                Actualizadas?.Invoke(datos);
            }
            catch (Exception ex)
            {
                if (IsDisposed || Disposing) return;
                tablaAlertas.DataSource = null;
                MensajesInterfaz.Actualizar(resumen, "No se pudieron consultar las alertas.", error: true, notificar: false);
                MensajesInterfaz.Actualizar(estado, ex.Message, error: true);
                ErrorCarga?.Invoke();
            }
            finally
            {
                if (!IsDisposed && !Disposing)
                {
                    cargando = false;
                    actualizar.Enabled = true;
                }
            }
        }
    }
}
