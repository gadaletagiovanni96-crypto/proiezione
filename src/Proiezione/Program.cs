using LibVLCSharp.Shared;

namespace Proiezione;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Percorso esplicito: nell'exe a file singolo la posizione dell'assembly è vuota.
        var vlcDir = Path.Combine(AppContext.BaseDirectory, "libvlc", "win-x64");
        if (Directory.Exists(vlcDir)) Core.Initialize(vlcDir);
        else Core.Initialize();
        ApplicationConfiguration.Initialize();
        var form = new RegiaForm();
        // Autotest usato dalla build automatica: Proiezione.exe --selftest video.mp4 risultato.txt
        if (args.Length == 3 && args[0] == "--selftest")
            form.Shown += (_, _) => form.RunSelfTest(args[1], args[2]);
        Application.Run(form);
    }
}
