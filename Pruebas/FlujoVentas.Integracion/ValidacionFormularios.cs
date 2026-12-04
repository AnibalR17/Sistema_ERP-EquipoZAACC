using System.Data;
using System.Reflection;
using Sistema_ERP;

internal static partial class Program
{
    private static void ProbarValidacionFormularios()
    {
        const BindingFlags instancia = BindingFlags.Instance | BindingFlags.NonPublic;
        int comprobaciones = 0, sonidos = 0;
        void Comprobar(bool condicion, string caso) { Igual(true, condicion, caso); comprobaciones++; }
        object? Ejecutar(object objeto, string metodo, params object?[] argumentos)
        {
            try { return objeto.GetType().GetMethod(metodo, instancia)!.Invoke(objeto, argumentos); }
            catch (TargetInvocationException ex) when (ex.InnerException is not null) { throw ex.InnerException; }
        }
        T Campo<T>(object objeto, string nombre) => (T)objeto.GetType().GetField(nombre, instancia)!.GetValue(objeto)!;
        void Asignar(object objeto, string nombre, object valor) => objeto.GetType().GetField(nombre, instancia)!.SetValue(objeto, valor);
        IEnumerable<Control> Controles(Control c) => new[] { c }.Concat(c.Controls.Cast<Control>().SelectMany(Controles));
        Color Rojo() => (Color)app.GetType("Sistema_ERP.ProductoEstilo")!.GetProperty("Error", estaticos)!.GetValue(null)!;
        var avisos = app.GetType("Sistema_ERP.MensajesInterfaz")!;
        var sonido = avisos.GetProperty("SonidoError", estaticos)!;
        var anterior = (Action)sonido.GetValue(null)!;
        sonido.SetValue(null, (Action)(() => sonidos++));
        void ErrorInline(Control pantalla, string campo, Action accion, string caso)
        {
            Console.WriteLine("CASO: " + caso);
            int antes = sonidos;
            accion();
            var mensaje = Campo<Label>(pantalla, campo);
            Comprobar(mensaje.ForeColor == Rojo() && !string.IsNullOrWhiteSpace(mensaje.Text), caso + ": texto rojo");
            Comprobar(!mensaje.Text.Contains("DBNull", StringComparison.OrdinalIgnoreCase), caso + ": mensaje comprensible");
            Comprobar(sonidos == antes + 1, caso + ": una señal sonora");
        }
        string ErrorModal(Action accion, string caso)
        {
            Console.WriteLine("CASO: " + caso);
            string? texto = null;
            bool rojo = false;
            int antes = sonidos;
            using var cerrar = new System.Windows.Forms.Timer { Interval = 20 };
            cerrar.Tick += (_, _) =>
            {
                var ventana = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Name == "dialogoError");
                if (ventana is null) return;
                var mensaje = ventana.Controls.Find("mensajeError", true).Single();
                texto = mensaje.Text; rojo = mensaje.ForeColor == Rojo();
                ventana.DialogResult = DialogResult.OK;
            };
            cerrar.Start(); accion(); cerrar.Stop();
            Comprobar(!string.IsNullOrWhiteSpace(texto) && rojo, caso + ": diálogo con error rojo");
            Comprobar(sonidos == antes + 1, caso + ": una señal sonora");
            Comprobar(!texto!.Contains("DBNull", StringComparison.OrdinalIgnoreCase), caso + ": sin excepción técnica");
            return texto;
        }
        string ErrorMessageBox(Action accion, string caso, Form? propietario = null)
        {
            Console.WriteLine("CASO: " + caso);
            int antes = sonidos;
            var (mensajes, personalizado) = ObservarMessageBoxNativo(accion);
            Comprobar(!personalizado, caso + ": no abre el formulario personalizado de errores");
            Comprobar(mensajes.Count == 1 && mensajes[0].BotonAceptar, caso + ": un único MessageBox con Aceptar");
            var mensaje = mensajes[0];
            Comprobar(mensaje.Titulo == "Traspasos" && !string.IsNullOrWhiteSpace(mensaje.Texto), caso + ": título y detalle visibles");
            Comprobar(!mensaje.Texto.Contains("DBNull", StringComparison.OrdinalIgnoreCase), caso + ": sin excepción técnica");
            Comprobar(sonidos == antes, caso + ": no agrega otra alarma al sonido nativo de Windows");
            if (propietario is not null)
                Comprobar(mensaje.Propietario == propietario.Handle, caso + ": MessageBox vinculado a su ventana");
            return mensaje.Texto;
        }
        try
        {
            using var productos = new DataTable();
            productos.Columns.Add("id_producto", typeof(int)); productos.Columns.Add("nombre"); productos.Columns.Add("disponible", typeof(int));
            productos.Rows.Add(1, "Producto con saldo", 5); productos.Rows.Add(2, "Producto sin saldo", 0);
            using var detalle = new DataTable();
            detalle.Columns.Add("id_producto", typeof(int)); detalle.Columns.Add("cantidad", typeof(int)); detalle.Columns.Add("precio_referencia", typeof(decimal));
            foreach (var (id, cantidad, precio, mensaje) in new (object, object, object, string)[]
            {
                (1, 0, DBNull.Value, "mayor que cero"), (1, -1, 1m, "mayor que cero"),
                (1, DBNull.Value, 1m, "mayor que cero"), (DBNull.Value, 0, DBNull.Value, "selecciona un producto"),
                (1, 1, DBNull.Value, "precio de referencia"), (1, 1, -1m, "no negativo"),
                (1, 6, 1m, "supera"), (2, 1, 1m, "No hay existencias"), (99, 1, 1m, "No hay existencias")
            })
            {
                detalle.Clear(); detalle.Rows.Add(id, cantidad, precio);
                try { Invocar("GuardarTraspasoValidacion", "Captura", detalle, productos); throw new Exception("Se aceptó una línea inválida."); }
                catch (ArgumentException ex) { Comprobar(ex.Message.Contains(mensaje) && !ex.Message.Contains("DBNull"), "Traspaso: " + mensaje); }
            }
            detalle.Clear(); detalle.Rows.Add(1, 5, 0m); detalle.Rows.Add(DBNull.Value, DBNull.Value, DBNull.Value);
            var validas = (LineaTraspaso[])Invocar("GuardarTraspasoValidacion", "Captura", detalle, productos)!;
            Comprobar(validas.Length == 1 && validas[0].Cantidad == 5 && validas[0].Precio == 0, "Se admite el saldo exacto y precio cero; se omite la fila nueva vacía");

            using var devolucion = new DataTable();
            devolucion.Columns.Add("Id", typeof(int)); devolucion.Columns.Add("Devolver", typeof(int));
            devolucion.Columns.Add("Disponible", typeof(int)); devolucion.Columns.Add("Reintegrar", typeof(bool));
            foreach (var valores in new object[][]
            {
                [1, DBNull.Value, 5, true], [1, 1, DBNull.Value, true], [1, 1, 5, DBNull.Value],
                [DBNull.Value, 1, 5, true], [1, -1, 5, true], [1, 6, 5, true]
            })
            {
                devolucion.Clear(); devolucion.Rows.Add(valores);
                try { Invocar("GuardarDevolucionValidacion", "Captura", 1, devolucion); throw new Exception("Se aceptó una devolución inválida."); }
                catch (ArgumentException ex) { Comprobar(!ex.Message.Contains("DBNull"), "Devolución: campos vacíos y cantidades inválidas producen un error comprensible"); }
            }

            using var venta = new PuntoVenta();
            ErrorInline(venta, "estado", () => Ejecutar(venta, "Emitir"), "Venta sin tienda, cliente, pago ni productos");
            ErrorInline(venta, "estado", () => Ejecutar(venta, "Emitir"), "Repetir la misma venta inválida vuelve a avisar");
            Ejecutar(venta, "MostrarEstado", "Datos actualizados", false);
            Comprobar(Campo<Label>(venta, "estado").ForeColor != Rojo(), "La información normal deja de mostrarse en rojo");
            using var login = new LoginERP.FrmLogin();
            ErrorInline(login, "lblEstado", () => Ejecutar(login, "btnIngresar_Click", login, EventArgs.Empty), "Acceso sin usuario");
            using var nuevo = new Nuevo_Producto();
            ErrorModal(() => Ejecutar(nuevo, "Validar", 0, 0), "Producto sin campos obligatorios");
            using var clientes = new Sistema_ERP.Vistas.PantallaClientes();
            ErrorModal(() => Ejecutar(clientes, "Guardar"), "Cliente sin nombre");
            using var proveedores = new Sistema_ERP.Vistas.PantallaProveedores();
            ErrorModal(() => Ejecutar(proveedores, "GuardarProveedor", false), "Proveedor sin empresa");
            using var catalogo = new Catalogo_Productos();
            catalogo.Site = new SitioDiseno(catalogo);
            ErrorModal(() => Ejecutar(catalogo, "GuardarCategoria", false), "Categoría sin nombre");
            ErrorInline(catalogo, "estadoEscaner", () => Ejecutar(catalogo, "LocalizarCodigo"), "Escaneo sin catálogo cargado");
            ErrorModal(() => Ejecutar(catalogo, "BtnEditar_Click", catalogo, EventArgs.Empty), "Editar producto sin selección");
            Ejecutar(catalogo, "ConfigurarGrid");
            using var productosCatalogo = new DataTable();
            foreach (string nombre in new[] { "id_producto", "codigo_barras", "nombre", "categoria", "stock_actual", "precio_unitario", "id_categoria", "id_proveedor", "activo", "motivo_desactivacion" })
                productosCatalogo.Columns.Add(nombre, nombre == "activo" ? typeof(bool)
                    : nombre == "precio_unitario" ? typeof(decimal)
                    : nombre.StartsWith("id_") || nombre == "stock_actual" ? typeof(int) : typeof(string));
            productosCatalogo.Rows.Add(1, "COD-1", "Producto de prueba", "Categoría", 5, 10m, 1, 1, true, DBNull.Value);
            catalogo.BindingContext = new BindingContext();
            Asignar(catalogo, "vistaProductos", productosCatalogo.DefaultView);
            Campo<DataGridView>(catalogo, "dgvProductos").DataSource = productosCatalogo.DefaultView;
            Campo<TextBox>(catalogo, "txtEscanearCodigo").Text = "NO-EXISTE";
            ErrorInline(catalogo, "estadoEscaner", () => Ejecutar(catalogo, "LocalizarCodigo"), "Código no encontrado");
            Campo<TextBox>(catalogo, "txtEscanearCodigo").Text = "";
            ErrorInline(catalogo, "estadoEscaner", () => Ejecutar(catalogo, "LocalizarCodigo"), "Código vacío");
            int sonidosAntesDeCorregir = sonidos;
            Campo<TextBox>(catalogo, "txtEscanearCodigo").Text = "COD-1";
            Ejecutar(catalogo, "LocalizarCodigo");
            Comprobar(Campo<Label>(catalogo, "estadoEscaner").ForeColor != Rojo()
                && Campo<Label>(catalogo, "estadoEscaner").Text.Contains("Producto de prueba"), "El escaneo correcto reemplaza el error por el producto encontrado");
            Comprobar(sonidos == sonidosAntesDeCorregir, "El escaneo correcto no emite un sonido de error");
            using var carga = new CargaMasiva();
            Asignar(carga, "tablaPrevia", new DataTable());
            Asignar(carga, "catalogos", Activator.CreateInstance(typeof(CargaMasiva).GetNestedType("Catalogos", BindingFlags.NonPublic)!)!);
            ErrorModal(() => Ejecutar(carga, "ImportarDatos"), "Importación sin filas válidas");
            using var apartados = new ApartadosDevoluciones();
            ErrorModal(() => Ejecutar(apartados, "Ejecutar", (Action)(() => throw new ArgumentException("Revisa el monto del abono."))), "Error de apartados en etiqueta y diálogo");
            Comprobar(Campo<Label>(apartados, "mensaje").ForeColor == Rojo()
                && Campo<Label>(apartados, "mensaje").AccessibleDescription!.StartsWith("Error:"), "Apartados mantiene el aviso rojo y accesible después de cerrar el diálogo");
            sonidosAntesDeCorregir = sonidos;
            Ejecutar(apartados, "Ejecutar", (Action)(() => Campo<Label>(apartados, "mensaje").Text = "Operación completada."));
            Comprobar(Campo<Label>(apartados, "mensaje").ForeColor != Rojo() && sonidos == sonidosAntesDeCorregir,
                "La operación correcta en apartados recupera el color normal sin otra alarma");
            using var directorio = new DirectorioRoles();
            foreach (var tipo in Enum.GetValues<TipoDirectorio>())
            {
                Asignar(directorio, "tipoActual", tipo);
                ErrorInline(directorio, "estado", () => Ejecutar(directorio, "Guardar", false), "Directorio " + tipo);
                using var agregar = new AgregarDirectorio(tipo);
                ErrorInline(agregar, "estado", () => Ejecutar(agregar, "Guardar"), "Alta rápida " + tipo);
            }
            using var seguridad = new UsuariosRolesPermisos();
            foreach (var tipo in new[] { TipoSeguridad.Usuarios, TipoSeguridad.Roles })
            {
                Asignar(seguridad, "tipo", tipo); Asignar(seguridad, "disponible", true);
                ErrorInline(seguridad, "estado", () => Ejecutar(seguridad, "Guardar", false), "Seguridad " + tipo);
            }
            using var permisos = new EditorPermisosRol();
            Asignar(permisos, "disponible", true);
            ErrorInline(permisos, "estado", () => Ejecutar(permisos, "Guardar", false), "Permiso sin acción ni descripción");
            using var motivo = new MotivoDesactivacion();
            ErrorInline(motivo, "error", () => Ejecutar(motivo, "Confirmar"), "Desactivación sin motivo");
            using var configuracion = new ConfiguracionAuditoria();
            ErrorInline(configuracion, "estado", () => Ejecutar(configuracion, "Guardar", false), "Tienda sin código ni nombre");
            var guardarCai = Controles(configuracion).OfType<Button>().Single(b => b.Text == "Guardar CAI");
            ErrorInline(configuracion, "mensajeCai", () => typeof(Button).GetMethod("OnClick", instancia)!.Invoke(guardarCai, [EventArgs.Empty]), "Facturación sin tienda para el CAI");
            var tipoConexion = app.GetType("Sistema_ERP.ConfiguracionConexionInicial")!;
            using var conexion = (Control)Activator.CreateInstance(tipoConexion, instancia | BindingFlags.Public, null, [null, null], null)!;
            Campo<TextBox>(conexion, "servidor").Clear();
            ErrorInline(conexion, "estado", () => ((Task<bool>)Ejecutar(conexion, "ProbarActualAsync")!).GetAwaiter().GetResult(), "Conexión sin servidor");
            var tipoAcceso = app.GetType("Sistema_ERP.AccesoUsuario")!;
            var acceso = Activator.CreateInstance(tipoAcceso, [1, "Prueba", "Prueba", false, new byte[8], 1L])!;
            using var passkeys = (Control)Activator.CreateInstance(app.GetType("Sistema_ERP.GestionarPasskeys")!, instancia | BindingFlags.Public, null, [acceso], null)!;
            Campo<TextBox>(passkeys, "nombrePasskey").Clear();
            ErrorInline(passkeys, "estado", () => Ejecutar(passkeys, "Registrar_Click", passkeys, EventArgs.Empty), "Passkey sin nombre");
            bool fallarAlertas = true;
            using var alertas = (Control)Activator.CreateInstance(typeof(Notificaciones), instancia, null,
                [(Func<Task<DataTable>>)(() => fallarAlertas ? Task.FromException<DataTable>(new InvalidOperationException("Error al consultar inventario")) : Task.FromResult(new DataTable())), "Prueba"], null)!;
            ErrorInline(alertas, "estado", () => ((Task)Ejecutar(alertas, "CargarAlertas")!).GetAwaiter().GetResult(), "Error al cargar notificaciones");
            Comprobar(Campo<Label>(alertas, "resumen").ForeColor == Rojo(), "El resumen de notificaciones también destaca el fallo");
            fallarAlertas = false; sonidosAntesDeCorregir = sonidos;
            ((Task)Ejecutar(alertas, "CargarAlertas")!).GetAwaiter().GetResult();
            Comprobar(Campo<Label>(alertas, "estado").ForeColor != Rojo() && Campo<Label>(alertas, "resumen").ForeColor != Rojo()
                && sonidos == sonidosAntesDeCorregir, "La recarga correcta de notificaciones elimina ambos avisos de error");
            using var compras = new Sistema_ERP.Vistas.PantallaCompras();
            Asignar(compras, "catalogosListos", true);
            ErrorInline(compras, "lblMensaje", () => Ejecutar(compras, "EditarLinea", false), "Compra sin producto seleccionado");

            // Los fallos de carga se provocan antes de conectar; no se consulta ninguna base real.
            string? conexionAnterior = Environment.GetEnvironmentVariable("SISTEMA_ERP_CONNECTION_STRING");
            Environment.SetEnvironmentVariable("SISTEMA_ERP_CONNECTION_STRING", "cadena de conexión inválida");
            try
            {
                foreach (var (pantalla, cargar, campo, contador) in new[]
                {
                    ((Control)configuracion, "CargarTiendas", "estado", "estadoLista"),
                    ((Control)directorio, "Cargar", "estado", "contador"),
                    ((Control)seguridad, "Cargar", "estado", "contador")
                })
                {
                    ErrorInline(pantalla, campo, () => Ejecutar(pantalla, cargar), "Fallo de carga en " + pantalla.GetType().Name);
                    Comprobar(Campo<Label>(pantalla, contador).ForeColor == Rojo(), "El contador también muestra el fallo en rojo sin una segunda alarma");
                    using var vacia = new DataTable();
                    Asignar(pantalla, "vista", vacia.DefaultView);
                    sonidosAntesDeCorregir = sonidos;
                    Ejecutar(pantalla, "Filtrar");
                    Comprobar(Campo<Label>(pantalla, contador).ForeColor != Rojo() && sonidos == sonidosAntesDeCorregir,
                        "Al cargar un resultado válido se restablece el contador de " + pantalla.GetType().Name);
                }
            }
            finally { Environment.SetEnvironmentVariable("SISTEMA_ERP_CONNECTION_STRING", conexionAnterior); }
            using var inventario = new Inventario();
            var sesion = app.GetType("Sistema_ERP.SesionActual")!.GetProperty("Usuario", estaticos)!;
            object? sesionAnterior = sesion.GetValue(null);
            sesion.SetValue(null, null);
            try
            {
                ErrorInline(inventario, "estadoInventario", () => ((Task)Ejecutar(inventario, "CargarInventario", true)!).GetAwaiter().GetResult(), "Carga de inventario sin sesión");
                Comprobar(Campo<Label>(inventario, "resumenInventario").ForeColor == Rojo(), "Inventario destaca también el resumen del error");
            }
            finally { sesion.SetValue(null, sesionAnterior); }
            using var graficos = (Control)Activator.CreateInstance(app.GetType("Sistema_ERP.GraficosR")!, instancia, null,
                [(Func<CancellationToken, Task<string[]>>)(_ => Task.FromException<string[]>(new InvalidOperationException("No se pudo iniciar R. Revisa su instalación.")))], null)!;
            ErrorModal(() => ((Task)Ejecutar(graficos, "GenerarAsync")!).GetAwaiter().GetResult(), "Fallo al generar gráficos en R");
            Comprobar(Campo<Label>(graficos, "estado").ForeColor == Rojo(), "El error de R también queda visible en la pantalla");
            var tipoBusqueda = app.GetType("Sistema_ERP.PantallaBusquedaGlobal")!;
            using var busqueda = (Control)Activator.CreateInstance(tipoBusqueda, instancia, null, [], null)!;
            ErrorInline(busqueda, "estado", () => Ejecutar(busqueda, "MostrarEstado", "No se pudo completar la búsqueda. Vuelve a intentarlo.", true), "Fallo de búsqueda global");
            sonidosAntesDeCorregir = sonidos;
            Ejecutar(busqueda, "MostrarEstado", "Preparando búsqueda…", false);
            Comprobar(Campo<Label>(busqueda, "estado").ForeColor != Rojo() && sonidos == sonidosAntesDeCorregir,
                "Una nueva búsqueda restablece el estado sin una alarma");

            using (var contenedorCampo = new Form { ShowInTaskbar = false, Opacity = 0, ClientSize = new Size(700, 400),
                StartPosition = FormStartPosition.Manual, Location = new Point(-10000, -10000) })
            {
                var opcionesCampo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
                opcionesCampo.Items.AddRange(["Tienda Norte", "Tienda Centro"]);
                contenedorCampo.Controls.Add(opcionesCampo);
                Invocar("TemaAplicacion", "Aplicar", contenedorCampo);
                contenedorCampo.Show(); Application.DoEvents();
                opcionesCampo.Text = "NO EXISTE"; sonidosAntesDeCorregir = sonidos;
                Comprobar(!contenedorCampo.ValidateChildren() && opcionesCampo.ForeColor == Rojo()
                    && opcionesCampo.AccessibleDescription!.StartsWith("Error:") && sonidos == sonidosAntesDeCorregir + 1,
                    "Una selección inexistente se señala en rojo, con explicación accesible y una alarma");
                Comprobar(opcionesCampo.Text == "NO EXISTE", "El aviso no reemplaza el texto que debe corregirse");
                var preparados = (System.Runtime.CompilerServices.ConditionalWeakTable<Control, object>)app.GetType("Sistema_ERP.BusquedaCombos")!.GetField("preparados", estaticos)!.GetValue(null)!;
                Comprobar(preparados.TryGetValue(opcionesCampo, out var estadoCampo)
                    && Campo<ToolTip>(estadoCampo!, "ayudaError").OwnerDraw
                    && Campo<ToolTip>(estadoCampo!, "ayudaError").GetToolTip(opcionesCampo)!.Contains("Selecciona una opción existente"),
                    "El campo dispone de un mensaje emergente con dibujo de error propio");
                opcionesCampo.Text = "Tienda Norte"; sonidosAntesDeCorregir = sonidos;
                Comprobar(contenedorCampo.ValidateChildren() && opcionesCampo.ForeColor != Rojo()
                    && !opcionesCampo.AccessibleDescription!.StartsWith("Error:") && sonidos == sonidosAntesDeCorregir,
                    "Elegir una opción válida retira el aviso sin una nueva alarma");
                using var referencias = new DataTable(); referencias.Columns.Add("Id", typeof(int)); referencias.Columns.Add("Nombre");
                referencias.Rows.Add(1, "Producto Uno"); referencias.Rows.Add(2, "Producto Dos");
                using var registros = new DataTable(); registros.Columns.Add("Producto", typeof(int)); registros.Rows.Add(1);
                var lista = new DataGridView { Top = 60, Width = 650, Height = 250, AutoGenerateColumns = false,
                    AllowUserToAddRows = false, DataSource = registros };
                lista.Columns.Add(new DataGridViewComboBoxColumn { DataPropertyName = "Producto", DataSource = referencias,
                    ValueMember = "Id", DisplayMember = "Nombre", Width = 320 });
                contenedorCampo.Controls.Add(lista); Invocar("TemaAplicacion", "Aplicar", lista);
                lista.CurrentCell = lista.Rows[0].Cells[0]; lista.BeginEdit(true);
                var editorCampo = (ComboBox)lista.EditingControl!;
                editorCampo.Text = "NO EXISTE";
                typeof(ComboBox).GetMethod("OnTextUpdate", instancia)!.Invoke(editorCampo, [EventArgs.Empty]);
                sonidosAntesDeCorregir = sonidos;
                typeof(DataGridView).GetMethod("ProcessDialogKey", instancia)!.Invoke(lista, [Keys.Enter]);
                Comprobar(lista.IsCurrentCellInEditMode && editorCampo.ForeColor == Rojo() && sonidos == sonidosAntesDeCorregir + 1
                    && registros.Rows[0].Field<int>("Producto") == 1, "Enter sobre un producto inexistente en una tabla muestra una sola alarma y conserva los datos");
                editorCampo.SelectedValue = 2; sonidosAntesDeCorregir = sonidos;
                typeof(DataGridView).GetMethod("ProcessDialogKey", instancia)!.Invoke(lista, [Keys.Enter]);
                Comprobar(!lista.IsCurrentCellInEditMode && registros.Rows[0].Field<int>("Producto") == 2 && sonidos == sonidosAntesDeCorregir,
                    "Una selección corregida se confirma sin otra alarma");
            }

            // Reproduce el guardado del editor real sin ejecutar su Load, que consulta SQL.
            var tipoEditor = app.GetType("Sistema_ERP.FlujoTraspasos+EditorTraspaso")!;
            using var editor = (Control)Activator.CreateInstance(tipoEditor, instancia, null, [null, (Func<int>)(() => 1), false], null)!;
            var tabla = Controles(editor).OfType<DataGridView>().Single();
            var opciones = (DataTable)((DataGridViewComboBoxColumn)tabla.Columns[0]).DataSource!;
            opciones.Rows.Add(1, "Producto con saldo", 10m, 5);
            opciones.Rows.Add(2, "Producto sin saldo", 10m, 0);
            var filas = (DataTable)tabla.DataSource!;
            Comprobar(!Controles(editor).Any(c => c.Name == "errorTraspaso"), "Traspasos muestra sus errores solo en el MessageBox, sin otra etiqueta");
            var guardar = Controles(editor).OfType<Button>().Single(b => b.Name == "btnGuardarSolicitud");
            guardar.Enabled = true;
            foreach (string tema in new[] { "Oscuro", "Claro" })
            {
                var enumTema = app.GetType("Sistema_ERP.TemaVisual")!;
                Invocar("TemaAplicacion", "Cambiar", Enum.Parse(enumTema, tema), false);
                string texto = ErrorMessageBox(() => typeof(Button).GetMethod("OnClick", instancia)!.Invoke(guardar, [EventArgs.Empty]),
                    "Traspaso vacío en tema " + tema);
                Comprobar(texto.Contains("tiendas distintas"), "El MessageBox explica qué falta al guardar el formulario vacío");
            }
            foreach (var (id, unidades, precio, esperado) in new (int, object, object, string)[]
            {
                (1, 0, DBNull.Value, "mayor que cero"), (1, -1, 1m, "mayor que cero"),
                (1, DBNull.Value, 1m, "mayor que cero"), (1, 6, 1m, "supera"),
                (2, 1, 1m, "No hay existencias"), (1, 1, DBNull.Value, "precio de referencia")
            })
            {
                filas.Clear(); filas.Rows.Add(id, unidades, precio);
                string texto = ErrorMessageBox(() => typeof(Button).GetMethod("OnClick", instancia)!.Invoke(guardar, [EventArgs.Empty]), "Guardar traspaso inválido desde su botón");
                Comprobar(texto.Contains(esperado), "El editor señala el campo o la disponibilidad, sin convertir DBNull");
            }

            // Ejercita el editor nativo de la celda, incluida la recuperación tras DataError.
            filas.Clear(); filas.Rows.Add(1, 1, 1m);
            using (var contenedor = new Form { ShowInTaskbar = false, Opacity = 0, ClientSize = new Size(900, 400),
                StartPosition = FormStartPosition.Manual, Location = new Point(-10000, -10000) })
            {
                contenedor.Controls.Add(tabla); contenedor.Show(); tabla.BindingContext = contenedor.BindingContext;
                Application.DoEvents();
                foreach (var (columna, invalido, corregido) in new[]
                { (1, "texto", "2"), (1, "1.5", "3"), (1, "2147483648", "4"), (2, "texto", "2") })
                {
                    tabla.CurrentCell = tabla.Rows[0].Cells[columna];
                    Comprobar(tabla.BeginEdit(true) && tabla.EditingControl is TextBox, "El traspaso permite editar la celda con el control nativo");
                    var entrada = (TextBox)tabla.EditingControl!; entrada.Text = invalido;
                    string texto = ErrorMessageBox(() => Comprobar(!tabla.EndEdit(), "El dato inválido no se confirma"),
                        "Celda de traspaso inválida: " + invalido, contenedor);
                    Comprobar(texto.Contains("cantidad entera"), "El MessageBox explica los datos válidos de la celda");
                    entrada.Text = corregido; sonidosAntesDeCorregir = sonidos;
                    Comprobar(tabla.EndEdit(), "Corregir la celda permite finalizar la edición");
                    Comprobar(sonidos == sonidosAntesDeCorregir, "La corrección de traspasos no agrega otra alarma");
                }
            }

            foreach (string tema in new[] { "Oscuro", "Claro" })
            {
                var enumTema = app.GetType("Sistema_ERP.TemaVisual")!;
                Invocar("TemaAplicacion", "Cambiar", Enum.Parse(enumTema, tema), false);
                ErrorInline(venta, "estado", () => Ejecutar(venta, "Emitir"), "Aviso de venta en tema " + tema);
                Invocar("TemaAplicacion", "Aplicar", venta);
                Comprobar(Campo<Label>(venta, "estado").ForeColor == Rojo(), "El tema conserva el color de error");
                using var dialogo = (Form)avisos.GetMethod("CrearError", estaticos)!.Invoke(null, ["Error de prueba", "Revisa los datos"])!;
                Invocar("TemaAplicacion", "Aplicar", dialogo);
                Comprobar(dialogo.Controls.Find("mensajeError", true).Single().ForeColor == Rojo(), "El diálogo mantiene el error rojo en " + tema);
                var detalleError = (TextBox)dialogo.Controls.Find("mensajeError", true).Single();
                string mensajeLargo = string.Join(Environment.NewLine, Enumerable.Repeat("Revisa los datos y vuelve a intentar la operación.", 40));
                detalleError.Text = mensajeLargo;
                Comprobar(detalleError.ReadOnly && detalleError.ScrollBars == ScrollBars.Vertical && detalleError.Text == mensajeLargo,
                    "El mensaje largo se conserva completo y permite desplazamiento en " + tema);
            }
            Console.WriteLine($"OK: {comprobaciones} comprobaciones de captura de traspasos, acciones de formularios, errores rojos, señales sonoras y ambos temas, sin SQL.");
        }
        finally { sonido.SetValue(null, anterior); }
    }
}
