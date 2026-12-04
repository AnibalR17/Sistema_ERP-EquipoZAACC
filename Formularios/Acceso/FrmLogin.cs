using System.Reflection;
using Sistema_ERP;

namespace LoginERP
{
    public partial class FrmLogin : FormularioTematico
    {
        internal AccesoUsuario? Acceso { get; private set; }
        private AccesoUsuario? pendiente;
        private string claveAnterior = "";
        private bool trabajando;
        private readonly Func<string, string, Task<ResultadoAcceso>> autenticar;

        public FrmLogin() : this((usuario, clave) => Task.Run(() => AccesoDatos.Ingresar(usuario, clave))) { }
        internal FrmLogin(Func<string, string, Task<ResultadoAcceso>> autenticar)
        {
            this.autenticar = autenticar;
            InitializeComponent();
            Text = $"Iniciar sesión · {IdentidadVisual.Nombre}";
            IdentidadVisual.PrepararMarca(lblMarca);
            lblMarca.Size = new Size(300, 44);
            lblSubtitulo.Text = IdentidadVisual.Lema;
            lblSubtitulo.ForeColor = ProductoEstilo.TextoNaranja;
            var ensamblado = typeof(FrmLogin).Assembly;
            string? version = ensamblado.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
                ?? ensamblado.GetName().Version?.ToString();
            lblPie.Text = $"© 2026 {IdentidadVisual.Nombre} · v{version}";
        }
        private void FrmLogin_Load(object sender, EventArgs e) { if (!ModoDiseno.Activo(this)) txtUsuario.Focus(); }
        private void pnlLogin_Paint(object sender, PaintEventArgs e) { }
        private void cmbRol_SelectedIndexChanged(object sender, EventArgs e) { }

        private async void btnIngresar_Click(object sender, EventArgs e)
        {
            if (trabajando) return;
            string usuario = txtUsuario.Text.Trim(), clave = txtClave.Text;
            if (!ValidarUsuario(usuario)) return;
            try { IniciarSesionValidacion.Clave(clave, obligatoria: pendiente is null); }
            catch (ArgumentException ex)
            {
                MostrarError(ex.Message);
                txtClave.Focus();
                return;
            }

            trabajando = true;
            btnIngresar.Enabled = txtUsuario.Enabled = txtClave.Enabled = txtConfirmacion.Enabled = false;
            MensajesInterfaz.Actualizar(lblEstado, "Validando acceso...");
            try
            {
                if (pendiente != null)
                {
                    CambiarClaveValidacion.Confirmacion(clave, txtConfirmacion.Text);
                    var cambio = pendiente;
                    await Task.Run(() => AccesoDatos.CambiarClave(cambio, claveAnterior, clave));
                    pendiente = null; claveAnterior = "";
                    txtConfirmacion.Visible = false; lblRol.Visible = false;
                    btnUsarPasskey.Visible = true;
                    txtUsuario.ReadOnly = false; lblClave.Text = "Contraseña";
                    btnIngresar.Text = "Ingresar";
                }
                var respuesta = await autenticar(usuario, clave);
                if (respuesta.Usuario is not AccesoUsuario resultado)
                {
                    MostrarError(respuesta.Error ?? "No se pudo iniciar sesión. Revisa tus datos.");
                    return;
                }
                if (resultado.CambiarClave)
                {
                    pendiente = resultado; claveAnterior = clave;
                    btnUsarPasskey.Visible = false;
                    txtUsuario.ReadOnly = true;
                    txtClave.Clear(); txtConfirmacion.Clear();
                    txtConfirmacion.Visible = lblRol.Visible = true;
                    lblRol.Text = "Confirmar nueva contraseña";
                    lblClave.Text = "Nueva contraseña (12–128 caracteres)";
                    btnIngresar.Text = "Cambiar contraseña e ingresar";
                    MensajesInterfaz.Actualizar(lblEstado, "Debes cambiar tu contraseña antes de entrar.");
                }
                else
                {
                    Acceso = resultado;
                    txtClave.Clear(); txtConfirmacion.Clear(); claveAnterior = "";
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
            catch (ArgumentException ex) { MostrarError(ex.Message); }
            catch (InvalidOperationException ex) { MostrarError(ex.Message); }
            catch (Exception) { MostrarError("No se pudo conectar al sistema. Revisa la configuración de conexión e inténtalo nuevamente."); }
            finally
            {
                trabajando = false;
                if (!IsDisposed)
                {
                    btnIngresar.Enabled = txtUsuario.Enabled = txtClave.Enabled = txtConfirmacion.Enabled = true;
                    txtClave.Focus();
                }
            }
        }

        private void btnUsarPasskey_Click(object? sender, EventArgs e)
        {
            if (trabajando || pendiente != null) return;
            string usuario = txtUsuario.Text.Trim();
            if (!ValidarUsuario(usuario)) return;

            trabajando = true;
            btnIngresar.Enabled = btnUsarPasskey.Enabled = txtUsuario.Enabled = txtClave.Enabled = false;
            MensajesInterfaz.Actualizar(lblEstado, "Confirma el acceso en Windows Hello, el teléfono o la llave de seguridad…");
            try
            {
                var respuesta = AccesoDatos.IngresarConPasskey(usuario, Handle);
                if (respuesta.Usuario is not AccesoUsuario resultado)
                {
                    MostrarError(respuesta.Error ?? "No se pudo iniciar sesión con passkey.");
                    return;
                }
                Acceso = resultado;
                txtClave.Clear(); txtConfirmacion.Clear();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (OperationCanceledException) { MostrarError("Se canceló el acceso con passkey."); }
            catch (Exception) { MostrarError("No se pudo completar el acceso con passkey. Revisa la conexión e inténtalo nuevamente."); }
            finally
            {
                trabajando = false;
                if (!IsDisposed)
                {
                    btnIngresar.Enabled = btnUsarPasskey.Enabled = txtUsuario.Enabled = txtClave.Enabled = true;
                    txtUsuario.Focus();
                }
            }
        }

        private void MostrarError(string mensaje)
        {
            MensajesInterfaz.Actualizar(lblEstado, mensaje, error: true);
            txtClave.Clear();
            txtConfirmacion.Clear();
        }

        private bool ValidarUsuario(string usuario)
        {
            try { IniciarSesionValidacion.Usuario(usuario); return true; }
            catch (ArgumentException ex)
            {
                MostrarError(ex.Message);
                txtUsuario.Focus();
                return false;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (trabajando && DialogResult != DialogResult.OK) { e.Cancel = true; return; }
            claveAnterior = "";
            base.OnFormClosing(e);
        }
    }
}
