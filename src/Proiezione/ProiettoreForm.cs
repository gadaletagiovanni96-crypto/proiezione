using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;

namespace Proiezione;

/// <summary>Finestra a schermo intero da mandare sul proiettore: logo fisso oppure video.</summary>
public sealed class ProiettoreForm : Form
{
    private readonly VideoView _video;
    private readonly PictureBox _logo;
    private readonly Screen _screen;
    private bool _cursorHidden;

    public ProiettoreForm(Screen screen, MediaPlayer player)
    {
        _screen = screen;
        Text = "Proiezione - Uscita";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = screen.Bounds;
        BackColor = Color.Black;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;

        _video = new VideoView { Dock = DockStyle.Fill, BackColor = Color.Black };
        _logo = new PictureBox { Dock = DockStyle.Fill, BackColor = Color.Black, SizeMode = PictureBoxSizeMode.Zoom };

        Controls.Add(_video);
        Controls.Add(_logo);
        _logo.BringToFront();

        _video.MediaPlayer = player;

        _logo.MouseEnter += (_, _) => HideCursor();
        _logo.MouseLeave += (_, _) => ShowCursor();
        MouseEnter += (_, _) => HideCursor();
        MouseLeave += (_, _) => ShowCursor();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // Riapplica i limiti dopo la creazione: evita che Windows lo sposti sul monitor principale.
        Bounds = _screen.Bounds;
    }

    public void SetLogo(string? path)
    {
        var old = _logo.Image;
        _logo.Image = null;
        old?.Dispose();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
        try
        {
            // Copia in memoria per non tenere bloccato il file su disco.
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var tmp = Image.FromStream(fs);
            _logo.Image = new Bitmap(tmp);
        }
        catch { /* immagine non valida: resta nero */ }
    }

    public bool LogoVisible { get; private set; } = true;

    public void ShowLogo()
    {
        _logo.BringToFront();
        LogoVisible = true;
    }

    public void ShowVideo()
    {
        _video.BringToFront();
        LogoVisible = false;
    }

    private void HideCursor()
    {
        if (_cursorHidden) return;
        Cursor.Hide();
        _cursorHidden = true;
    }

    private void ShowCursor()
    {
        if (!_cursorHidden) return;
        Cursor.Show();
        _cursorHidden = false;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ShowCursor();
        _video.MediaPlayer = null;
        _logo.Image?.Dispose();
        base.OnFormClosed(e);
    }
}
