using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using LoginERP;

internal static partial class Program
{
    private static void ProbarLoginFusionado()
    {
        const BindingFlags instancia = BindingFlags.Instance | BindingFlags.NonPublic;
        using var login = new FrmLogin
        {
            ShowInTaskbar = false, Opacity = 0, StartPosition = FormStartPosition.Manual,
            Location = new Point(-10000, -10000)
        };
        T Campo<T>(string nombre) => (T)typeof(FrmLogin).GetField(nombre, instancia)!.GetValue(login)!;
        login.Show();
        var panel = Campo<Panel>("pnlLogin");
        var passkey = Campo<Button>("btnUsarPasskey");
        var confirmar = Campo<TextBox>("txtConfirmacion");
        var estado = Campo<Label>("lblEstado");
        Igual(true, passkey.Visible && panel.Controls.Contains(passkey), "La fusión conserva el acceso con passkey");
        Igual(true, panel.ClientRectangle.Contains(passkey.Bounds) && panel.ClientRectangle.Contains(estado.Bounds),
            "El diseño mantiene el botón de passkey y los mensajes dentro del panel");
        Igual(true, panel.Controls.Contains(confirmar) && !confirmar.Visible && confirmar.UseSystemPasswordChar,
            "La confirmación de nueva contraseña se conserva oculta y protegida");
        Campo<TextBox>("txtUsuario").Text = " ";
        passkey.PerformClick();
        Igual("Escribe tu usuario.", estado.Text, "El botón de passkey conserva la validación local de usuario");
        Igual(true, passkey.Enabled, "Una entrada inválida no bloquea el acceso con passkey");
        Campo<TextBox>("txtUsuario").Text = "admin";
        Campo<Button>("btnIngresar").PerformClick();
        Igual("Escribe tu contraseña.", estado.Text, "El acceso por contraseña conserva la validación antes de consultar SQL");
        login.Close();
        Console.WriteLine("OK: login integrado con passkeys, confirmación protegida, disposición y validaciones sin SQL.");
    }

    private static void ProbarGraficosR()
    {
        var generar = app.GetType("Sistema_ERP.Clases.ProyectoR")!.GetMethod("GenerarAsync", estaticos)!;
        Task<string[]> Generar(CancellationToken token) => (Task<string[]>)generar.Invoke(null, [token])!;
        void Esperar(Task tarea)
        {
            var reloj = Stopwatch.StartNew();
            while (!tarea.IsCompleted && reloj.Elapsed < TimeSpan.FromMinutes(3))
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }
            Igual(true, tarea.IsCompleted, "R termina dentro del tiempo de prueba");
        }

        var ejecucion = Generar(CancellationToken.None);
        Esperar(ejecucion);
        string[] rutas = ejecucion.GetAwaiter().GetResult();
        Igual(2, rutas.Length, "Se producen ambos gráficos con R real");
        string destino = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Sistema_ERP", "GraficosR");
        foreach (string ruta in rutas)
        {
            Igual(destino, Path.GetDirectoryName(ruta)!, "Los PNG se guardan en el perfil del usuario");
            using var imagen = Image.FromFile(ruta);
            Igual(true, imagen.Width > 0 && imagen.Height > 0, "El gráfico generado es una imagen legible");
        }
        string Huella(string ruta) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(ruta)));
        string[] anteriores = rutas.Select(Huella).ToArray();
        using var cancelacion = new CancellationTokenSource();
        cancelacion.Cancel();
        var cancelada = Generar(cancelacion.Token);
        Esperar(cancelada);
        bool canceladaCorrectamente = false;
        try { cancelada.GetAwaiter().GetResult(); }
        catch (OperationCanceledException) { canceladaCorrectamente = true; }
        Igual(true, canceladaCorrectamente, "La generación respeta la cancelación");
        Igual(true, anteriores.SequenceEqual(rutas.Select(Huella)), "Cancelar conserva los gráficos anteriores");
        Console.WriteLine("OK: R genera dos PNG legibles en el perfil del usuario y cancelar conserva las salidas.");
    }
}
