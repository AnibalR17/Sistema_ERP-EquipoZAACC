using Microsoft.Data.SqlClient;

namespace Sistema_ERP
{
    public partial class Nuevo_Producto : FormularioTematico
    {
        private readonly Producto? editando;

        public Nuevo_Producto() : this(null) { }

        public Nuevo_Producto(Producto? producto)
        {
            InitializeComponent();
            if (Sistema_ERP.ModoDiseno.Activo(this)) return;
            ConfigurarPresentacion();
            editando = producto;
            var reiniciar = RecargaManual.Agregar(this, CargarReferencias);
            reiniciar.SetBounds(32, 582, 120, 44);
            reiniciar.TabIndex = 8;
            PermisosInterfaz.Configurar(this, Modulos.productos, btnGuardar, btnGenerarCodigo);

            Load += FormProducto_Load;
            btnGuardar.Click += BtnGuardar_Click;
            btnGenerarCodigo.Click += (_, _) => GenerarCodigo();
            // Enter pertenece al lector mientras el código tiene el foco, incluso con AcceptButton configurado.
            txtCodigo.PreviewKeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) e.IsInputKey = true; };
            txtCodigo.KeyDown += (_, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.Handled = e.SuppressKeyPress = true;
                txtNombre.Focus();
            };
            btnCancelar.Click += (_, _) => DialogResult = DialogResult.Cancel;
            AcceptButton = btnGuardar;
            CancelButton = btnCancelar;
        }

        private void FormProducto_Load(object? sender, EventArgs e)
        {
            if (Sistema_ERP.ModoDiseno.Activo(this)) return;
            txtStock.ReadOnly = true;
            txtStock.TabStop = false;
            txtStock.Text = "0";

            nudPrecio.DecimalPlaces = 2;
            nudPrecio.Minimum = 0;
            nudPrecio.Maximum = ValidacionDatos.MaximoPrecioProducto;
            nudPrecio.ThousandsSeparator = true;

            try
            {
                CargarReferencias();
            }
            catch (Exception ex)
            {
                MensajesInterfaz.Mostrar(this, "No se pudieron cargar las categorías y los proveedores.\n" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                DialogResult = DialogResult.Cancel;
                return;
            }

            if (editando is not null)
            {
                Text = "Editar producto";
                titleLabel.Text = "Editar producto";
                btnGuardar.Text = "Guardar cambios";
                txtCodigo.Text = editando.CodigoBarras;
                txtNombre.Text = editando.Nombre;
                nudPrecio.Value = Math.Min(editando.PrecioUnitario, nudPrecio.Maximum);
                txtStock.Text = editando.StockActual.ToString();
                cmbCategoria.SelectedValue = editando.IdCategoria;
                cmbProveedor.SelectedValue = editando.IdProveedor;
            }
            else
            {
                Text = "Nuevo producto";
                if (string.IsNullOrWhiteSpace(txtCodigo.Text)) GenerarCodigo();
            }
        }

        private void GenerarCodigo()
        {
            txtCodigo.Text = CodigoBarras.Generar();
            txtCodigo.Focus();
            txtCodigo.SelectAll();
        }

        private void CargarReferencias()
        {
            object? categoria = cmbCategoria.SelectedValue, proveedor = cmbProveedor.SelectedValue;
            var categorias = CategoriaDatos.Listar();
            var proveedores = ProveedorDatos.ListarParaCombo();
            ConfigurarCombo(cmbCategoria, categorias, "nombre", "id_categoria");
            ConfigurarCombo(cmbProveedor, proveedores, "nombre_empresa", "id_proveedor");
            if (categoria is int c) cmbCategoria.SelectedValue = c;
            if (proveedor is int p) cmbProveedor.SelectedValue = p;
        }

        private static void ConfigurarCombo(ComboBox combo, System.Data.DataTable datos, string mostrar, string valor)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.DisplayMember = mostrar;
            combo.ValueMember = valor;
            combo.DataSource = datos;
            combo.SelectedIndex = -1;
        }

        private void BtnGuardar_Click(object? sender, EventArgs e)
        {
            if (!Validar(out int idCategoria, out int idProveedor)) return;

            var producto = new Producto
            {
                IdProducto = editando?.IdProducto ?? 0,
                CodigoBarras = txtCodigo.Text.Trim(),
                Nombre = txtNombre.Text.Trim(),
                PrecioUnitario = nudPrecio.Value,
                IdCategoria = idCategoria,
                IdProveedor = idProveedor
            };

            try
            {
                GuardarProductoValidacion.CodigoDisponible(ProductoDatos.ExisteCodigo(producto.CodigoBarras, editando?.IdProducto));

                if (editando is null) ProductoDatos.Agregar(producto);
                else ProductoDatos.Editar(producto);

                DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex)
            {
                Error(ex.Message, txtCodigo);
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                Error("Ya existe un producto con ese código de barras. Escanea otro código o genera uno nuevo.", txtCodigo);
            }
            catch (SqlException)
            {
                MensajesInterfaz.Mostrar(this, "No se pudo guardar el producto. Verifique la conexión a la base de datos.",
                    "Error de base de datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool Validar(out int idCategoria, out int idProveedor)
        {
            idCategoria = idProveedor = 0;

            try
            {
                (idCategoria, idProveedor) = GuardarProductoValidacion.Captura(txtCodigo.Text, txtNombre.Text, nudPrecio.Value,
                    cmbCategoria.SelectedValue as int?, cmbProveedor.SelectedValue as int?);
                return true;
            }
            catch (ErrorCampoValidacion ex)
            {
                Control foco = ex.Campo switch { "Nombre" => txtNombre, "PrecioUnitario" => nudPrecio,
                    "IdCategoria" => cmbCategoria, "IdProveedor" => cmbProveedor, _ => txtCodigo };
                Error(ex.Message, foco); return false;
            }
        }

        private void Error(string mensaje, Control foco)
        {
            MensajesInterfaz.Mostrar(this, mensaje, "Validación", MessageBoxButtons.OK, MessageBoxIcon.Error);
            foco.Focus();
        }
    }
}
