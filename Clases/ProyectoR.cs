using System.ComponentModel;
using System.Diagnostics;

namespace Sistema_ERP.Clases;

internal static class ProyectoR
{
    private static readonly string archivoProyecto = Path.Combine(
        AppContext.BaseDirectory, "ProyectoSegundoAvance", "ProyectoSegundoAvance.Rproj");
    internal static string CarpetaGraficos => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sistema_ERP", "GraficosR");
    private static readonly string[] archivosGraficos =
    [
        "Grafico_1_Comparacion_Exactitud.png",
        "Grafico_2_Comite_vs_Modelo_Individual.png"
    ];

    internal static void AbrirCarpetaGraficos()
    {
        string carpeta = Directory.CreateDirectory(CarpetaGraficos).FullName;
        using var proceso = Process.Start(new ProcessStartInfo
        {
            FileName = carpeta,
            UseShellExecute = true
        });
    }

    internal static async Task<string[]> GenerarAsync(CancellationToken cancelacion)
    {
        string carpetaProyecto = Path.GetDirectoryName(archivoProyecto)!;
        string[] entradas = ["SegundoAvance.R", "Ventas_limpias.csv", "Compras_Limpias.csv"];
        foreach (string archivo in entradas)
        {
            string ruta = Path.Combine(carpetaProyecto, archivo);
            if (!File.Exists(ruta))
                throw new FileNotFoundException("No se encontró el archivo necesario:\n" + ruta);
        }

        string rscript = BuscarRScript() ?? throw new InvalidOperationException(
            "No se encontró Rscript.exe. Instala R o agrega su carpeta bin al PATH de Windows.");
        // Cada ejecución tiene sus propias salidas: un fallo nunca muestra gráficos anteriores como nuevos.
        string temporal = Directory.CreateTempSubdirectory("SistemaERP-R-").FullName;
        try
        {
            foreach (string archivo in entradas)
                File.Copy(Path.Combine(carpetaProyecto, archivo), Path.Combine(temporal, archivo));

            var inicio = new ProcessStartInfo
            {
                FileName = rscript,
                WorkingDirectory = temporal,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            inicio.ArgumentList.Add("--vanilla");
            inicio.ArgumentList.Add("SegundoAvance.R");
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
            limite.CancelAfter(TimeSpan.FromMinutes(2));
            cancelacion.ThrowIfCancellationRequested();
            using var proceso = Process.Start(inicio)
                ?? throw new InvalidOperationException("No se pudo iniciar R.");
            Task<string> salida = proceso.StandardOutput.ReadToEndAsync();
            Task<string> errores = proceso.StandardError.ReadToEndAsync();
            try
            {
                await proceso.WaitForExitAsync(limite.Token);
            }
            catch (OperationCanceledException)
            {
                if (!proceso.HasExited) proceso.Kill(entireProcessTree: true);
                await proceso.WaitForExitAsync();
                await Task.WhenAll(salida, errores);
                cancelacion.ThrowIfCancellationRequested();
                throw new TimeoutException("R superó el límite de dos minutos para generar los gráficos.");
            }
            await Task.WhenAll(salida, errores);
            cancelacion.ThrowIfCancellationRequested();
            string diagnostico = (await errores).Trim();
            if (diagnostico.Length > 2500) diagnostico = diagnostico[^2500..];
            if (proceso.ExitCode != 0)
                throw new InvalidOperationException("R no pudo completar el script.\n" + diagnostico);
            foreach (string archivo in archivosGraficos)
            {
                var imagen = new FileInfo(Path.Combine(temporal, archivo));
                if (!imagen.Exists || imagen.Length == 0)
                    throw new InvalidOperationException(
                        "El script terminó sin generar " + archivo + ".\n" + diagnostico);
            }

            string carpetaGraficos = Directory.CreateDirectory(CarpetaGraficos).FullName;
            string[] rutas = archivosGraficos.Select(archivo => Path.Combine(carpetaGraficos, archivo)).ToArray();
            for (int i = 0; i < archivosGraficos.Length; i++)
                File.Copy(Path.Combine(temporal, archivosGraficos[i]), rutas[i], overwrite: true);
            return rutas;
        }
        finally
        {
            try { Directory.Delete(temporal, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static string? BuscarRScript()
    {
        var carpetas = new List<string>();
        string? rHome = Environment.GetEnvironmentVariable("R_HOME");
        if (!string.IsNullOrWhiteSpace(rHome)) carpetas.Add(rHome);
        foreach (string raiz in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")
        })
        {
            string carpetaR = Path.Combine(raiz, "R");
            if (Directory.Exists(carpetaR))
                carpetas.AddRange(Directory.GetDirectories(carpetaR, "R-*")
                    .OrderByDescending(ruta => Version.TryParse(Path.GetFileName(ruta)[2..], out var version)
                        ? version : new Version(0, 0)));
        }
        foreach (string carpeta in carpetas)
        {
            foreach (string bin in new[] { "bin", Path.Combine("bin", "x64") })
            {
                string ruta = Path.Combine(carpeta, bin, "Rscript.exe");
                if (File.Exists(ruta)) return ruta;
            }
        }
        foreach (string carpeta in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(carpeta)) continue;
            string ruta = Path.Combine(carpeta.Trim().Trim('"'), "Rscript.exe");
            if (File.Exists(ruta)) return ruta;
        }
        return null;
    }

    internal static void Abrir()
    {
        if (!File.Exists(archivoProyecto))
            throw new FileNotFoundException("No se encontró el proyecto de R en la ruta:\n" + archivoProyecto);

        string? rstudio = BuscarRStudio();
        var inicio = new ProcessStartInfo
        {
            FileName = rstudio ?? archivoProyecto,
            WorkingDirectory = Path.GetDirectoryName(archivoProyecto)!,
            UseShellExecute = rstudio is null
        };
        if (rstudio is not null) inicio.ArgumentList.Add(archivoProyecto);

        try
        {
            using var proceso = Process.Start(inicio);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1155)
        {
            throw new InvalidOperationException(
                "Instala RStudio o asocia los archivos .Rproj con RStudio en Windows.", ex);
        }
    }

    private static string? BuscarRStudio()
    {
        string[] carpetas =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")
        ];
        foreach (string carpeta in carpetas)
        {
            foreach (string ejecutable in new[] { "rstudio.exe", Path.Combine("bin", "rstudio.exe") })
            {
                string ruta = Path.Combine(carpeta, "RStudio", ejecutable);
                if (File.Exists(ruta)) return ruta;
            }
        }
        return null;
    }
}
