using Microsoft.Data.SqlClient;

namespace Sistema_ERP
{
    public sealed partial class AgregarDirectorio : FormularioTematico
    {
        private readonly TipoDirectorio tipo;
        public AgregarDirectorio() : this(TipoDirectorio.Clientes) { }

        public AgregarDirectorio(TipoDirectorio tipo)
        {
            this.tipo = tipo;
            InitializeComponent();
            ConfigurarPresentacion();
            if (tipo == TipoDirectorio.Empleados) RecargaManual.Agregar(acciones, CargarTiendas);
            guardar.Click += (_, _) => Guardar();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            CargarTiendas();
        }

        private void CargarTiendas()
        {
            if (ModoDiseno.Activo(this) || tipo != TipoDirectorio.Empleados) return;
            try
            {
                object? anterior = tienda.SelectedValue;
                tienda.DisplayMember = "nombre"; tienda.ValueMember = "id_tienda";
                tienda.DataSource = DirectorioDatos.Tiendas(); tienda.SelectedIndex = -1;
                if (anterior is int id) tienda.SelectedValue = id;
                guardar.Enabled = tienda.Items.Count > 0;
                MensajesInterfaz.Actualizar(estado, "");
                if (tienda.Items.Count == 0) { MensajesInterfaz.Actualizar(estado, "Registra una tienda activa antes de agregar empleados.", error: true); guardar.Enabled = false; }
            }
            catch (Exception ex) { MensajesInterfaz.Actualizar(estado, "No se pudieron cargar las tiendas. " + ex.Message, error: true); guardar.Enabled = false; }
        }

        private void Guardar()
        {
            guardar.Enabled = false;
            try
            {
                DirectorioDatos.Agregar(tipo, nombre.Text, telefono.Text, correo.Text, identificador.Text,
                    direccion.Text, contacto.Text, tienda.SelectedValue is int id ? id : null);
                DialogResult = DialogResult.OK;
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            { MensajesInterfaz.Actualizar(estado, "Ya existe un registro con ese código, RTN o documento fiscal.", error: true); }
            catch (ArgumentException ex) { MensajesInterfaz.Actualizar(estado, ex.Message, error: true); }
            catch (Exception ex) { MensajesInterfaz.Actualizar(estado, "No se pudo guardar el registro. " + ex.Message, error: true); }
            finally { guardar.Enabled = true; }
        }
    }
}
