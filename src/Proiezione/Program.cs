using System.Reflection;
using System.Runtime.InteropServices;
using LibVLCSharp.Shared;

namespace Proiezione;

internal static class Program
{
    public static string LogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Proiezione", "errori.log");

    [STAThread]
    private static void Main(string[] args)
    {
        bool selfTest = args.Length == 3 && args[0] == "--selftest";

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Report(e.Exception, !selfTest);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Report(e.ExceptionObject as Exception, false);

        try
        {
            // Percorso esplicito: nell'exe a file singolo la posizione dell'assembly è vuota.
            var vlcDir = Path.Combine(AppContext.BaseDirectory, "libvlc", "win-x64");
            if (Directory.Exists(vlcDir))
            {
                // Indica a .NET dove si trovano le DLL di VLC (necessario con l'exe a file singolo).
                NativeLibrary.SetDllImportResolver(typeof(LibVLC).Assembly, (name, _, _) =>
                {
                    var file = Path.Combine(vlcDir, Path.GetFileNameWithoutExtension(name) + ".dll");
                    return File.Exists(file) ? NativeLibrary.Load(file) : IntPtr.Zero;
                });
                Core.Initialize(vlcDir);
            }
            else Core.Initialize();

            ApplicationConfiguration.Initialize();
            var form = new RegiaForm();
            // Autotest usato dalla build automatica: Proiezione.exe --selftest video.mp4 risultato.txt
            if (selfTest)
                form.Shown += (_, _) => form.RunSelfTest(args[1], args[2]);
            Application.Run(form);
        }
        catch (Exception ex)
        {
            Report(ex, !selfTest);
            if (selfTest) File.WriteAllText(args[2], "FAIL " + ex);
        }
    }

    private static void Report(Exception? ex, bool showMessage)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\r\n\r\n");
        }
        catch { }
        if (showMessage)
            MessageBox.Show("Si è verificato un errore:\n\n" + ex?.Message + "\n\nDettagli in:\n" + LogPath,
                "Proiezione", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
