using LibVLCSharp.Shared;

namespace Proiezione;

/// <summary>Pannello di regia: scelta logo/video/schermo/audio e comandi di riproduzione.</summary>
public sealed class RegiaForm : Form
{
    private readonly Settings _settings = Settings.Load();
    private readonly LibVLC _vlc;
    private readonly MediaPlayer _player;
    private Media? _media;
    private ProiettoreForm? _proiettore;
    private bool _seeking;
    private bool _ended;
    private bool _wantPlay;          // PLAY premuto mentre il video si stava ancora aprendo
    private DateTime _statusHoldUntil;

    // Controlli
    private readonly TextBox _txtLogo = new() { ReadOnly = true, Dock = DockStyle.Fill };
    private readonly TextBox _txtVideo = new() { ReadOnly = true, Dock = DockStyle.Fill };
    private readonly PictureBox _thumb = new() { SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Size = new Size(120, 68), BorderStyle = BorderStyle.FixedSingle };
    private readonly ComboBox _cmbScreen = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _cmbAudio = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly Button _btnProietta = new() { Text = "PROIETTA", Dock = DockStyle.Fill, Height = 56 };
    private readonly Button _btnPlay = new() { Text = "▶  PLAY", Width = 130, Height = 48 };
    private readonly Button _btnPause = new() { Text = "❚❚  PAUSA", Width = 130, Height = 48 };
    private readonly Button _btnStop = new() { Text = "■  STOP / LOGO", Width = 160, Height = 48 };
    private readonly Button _btnLogo = new() { Text = "MOSTRA LOGO", Width = 140, Height = 48 };
    private readonly TrackBar _seek = new() { Minimum = 0, Maximum = 10000, TickStyle = TickStyle.None, Dock = DockStyle.Fill, Enabled = false };
    private readonly Label _lblTime = new() { Text = "00:00:00 / 00:00:00", AutoSize = true, Font = new Font("Consolas", 14f, FontStyle.Bold), Anchor = AnchorStyles.Left };
    private readonly TrackBar _volume = new() { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None, Width = 160 };
    private readonly Label _lblVol = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly CheckBox _chkEnd = new() { Text = "A fine video torna al logo", AutoSize = true };
    private readonly CheckBox _chkPauseLogo = new() { Text = "In pausa mostra il logo", AutoSize = true };
    private readonly Label _lblStatus = new() { Text = "Pronto", AutoSize = true, Font = new Font("Segoe UI", 11f, FontStyle.Bold) };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 200 };

    public RegiaForm()
    {
        Text = "Proiezione - Regia";
        Font = new Font("Segoe UI", 10f);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(820, 470);
        MinimumSize = new Size(760, 500);
        KeyPreview = true;

        _vlc = new LibVLC(
            "--no-video-title-show",   // niente nome file sopra al video
            "--no-osd",
            "--no-snapshot-preview",
            "--no-stats",
            "--file-caching=300",      // lettura diretta da disco, buffer minimo
            "--avcodec-hw=any");       // decodifica hardware (GPU) quando disponibile
        _player = new MediaPlayer(_vlc) { EnableMouseInput = false, EnableKeyInput = false };

        BuildLayout();
        WireEvents();
        LoadSettingsIntoUi();
        _timer.Start();
        UpdateUi();
    }

    // ------------------------------------------------------------------ layout

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, AutoSize = false };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        // --- Sorgenti
        var src = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4 };
        src.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        src.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        src.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        src.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var btnLogoBrowse = new Button { Text = "Sfoglia…", AutoSize = true };
        var btnVideoBrowse = new Button { Text = "Sfoglia…", AutoSize = true };
        var btnAudioRefresh = new Button { Text = "Aggiorna", AutoSize = true };
        var btnScreenRefresh = new Button { Text = "Aggiorna", AutoSize = true };
        btnLogoBrowse.Click += (_, _) => BrowseLogo();
        btnVideoBrowse.Click += (_, _) => BrowseVideo();
        btnAudioRefresh.Click += (_, _) => FillAudioDevices();
        btnScreenRefresh.Click += (_, _) => FillScreens();

        AddRow(src, 0, "Logo (immagine):", _txtLogo, btnLogoBrowse);
        AddRow(src, 1, "Video:", _txtVideo, btnVideoBrowse);
        AddRow(src, 2, "Schermo proiettore:", _cmbScreen, btnScreenRefresh);
        AddRow(src, 3, "Uscita audio:", _cmbAudio, btnAudioRefresh);
        src.Controls.Add(_thumb, 3, 0);
        src.SetRowSpan(_thumb, 4);
        root.Controls.Add(src);

        // --- Proietta
        _btnProietta.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
        _btnProietta.Margin = new Padding(3, 10, 3, 6);
        root.Controls.Add(_btnProietta);

        // --- Trasporto
        var transport = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
        foreach (var b in new[] { _btnPlay, _btnPause, _btnStop, _btnLogo })
        {
            b.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            transport.Controls.Add(b);
        }
        _btnPlay.BackColor = Color.FromArgb(46, 160, 67); _btnPlay.ForeColor = Color.White;
        _btnPause.BackColor = Color.FromArgb(230, 162, 60); _btnPause.ForeColor = Color.Black;
        _btnStop.BackColor = Color.FromArgb(200, 55, 55); _btnStop.ForeColor = Color.White;
        foreach (var b in new[] { _btnPlay, _btnPause, _btnStop }) { b.FlatStyle = FlatStyle.Flat; b.UseVisualStyleBackColor = false; }
        root.Controls.Add(transport);

        // --- Barra posizione + volume + opzioni
        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottom.Controls.Add(_seek, 0, 0);
        bottom.Controls.Add(_lblTime, 1, 0);

        var vol = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
        vol.Controls.Add(new Label { Text = "Volume:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) });
        vol.Controls.Add(_volume);
        _lblVol.Margin = new Padding(3, 8, 20, 3);
        vol.Controls.Add(_lblVol);
        _chkEnd.Margin = new Padding(3, 8, 20, 3);
        _chkPauseLogo.Margin = new Padding(3, 8, 3, 3);
        vol.Controls.Add(_chkEnd);
        vol.Controls.Add(_chkPauseLogo);
        bottom.Controls.Add(vol, 0, 1);
        bottom.SetColumnSpan(vol, 2);
        root.Controls.Add(bottom);

        var help = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Text = "Tasti rapidi: SPAZIO = play/pausa   ESC = stop e logo   L = mostra logo   F5 = proietta/chiudi"
        };
        var statusPanel = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown };
        statusPanel.Controls.Add(_lblStatus);
        statusPanel.Controls.Add(help);
        root.Controls.Add(statusPanel);
    }

    private static void AddRow(TableLayoutPanel t, int row, string label, Control main, Control button)
    {
        t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        t.Controls.Add(main, 1, row);
        t.Controls.Add(button, 2, row);
    }

    // ------------------------------------------------------------------ eventi

    private void WireEvents()
    {
        _btnProietta.Click += (_, _) => ToggleProiezione();
        _btnPlay.Click += (_, _) => Play();
        _btnPause.Click += (_, _) => Pause();
        _btnStop.Click += (_, _) => StopToLogo();
        _btnLogo.Click += (_, _) => ToggleLogo();

        _cmbAudio.SelectedIndexChanged += (_, _) => ApplyAudioDevice();
        _cmbScreen.SelectedIndexChanged += (_, _) =>
        {
            if (_cmbScreen.SelectedItem is ScreenItem s) _settings.ScreenDeviceName = s.Screen.DeviceName;
        };

        _volume.ValueChanged += (_, _) =>
        {
            _player.Volume = _volume.Value;
            _lblVol.Text = _volume.Value + "%";
            _settings.Volume = _volume.Value;
        };
        _chkEnd.CheckedChanged += (_, _) => _settings.BackToLogoAtEnd = _chkEnd.Checked;
        _chkPauseLogo.CheckedChanged += (_, _) => _settings.LogoOnPause = _chkPauseLogo.Checked;

        _seek.MouseDown += (_, _) => _seeking = true;
        _seek.MouseUp += (_, _) => { SeekTo(_seek.Value); _seeking = false; };
        _seek.KeyUp += (_, _) => SeekTo(_seek.Value);

        // Gli eventi VLC arrivano su un altro thread: si rimbalzano sul thread della UI.
        _player.EndReached += (_, _) => BeginInvoke(OnEndReached);
        _player.Playing += (_, _) => BeginInvoke(() => _wantPlay = false);
        _player.Paused += (_, _) => BeginInvoke(() =>
        {
            // Se l'utente ha premuto PLAY prima che il file fosse pronto, parte appena è pronto.
            if (_wantPlay) { _wantPlay = false; _player.SetPause(false); }
        });
        _player.EncounteredError += (_, _) => BeginInvoke(() => ShowError("Errore nella riproduzione del video"));

        _timer.Tick += (_, _) => UpdateUi();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Le scorciatoie non valgono mentre si scrive in un campo di testo o si usa una tendina.
        if (ActiveControl is ComboBox { DroppedDown: true }) return base.ProcessCmdKey(ref msg, keyData);
        switch (keyData)
        {
            case Keys.Space:
                if (_player.IsPlaying) Pause(); else Play();
                return true;
            case Keys.Escape:
                StopToLogo();
                return true;
            case Keys.L:
                ToggleLogo();
                return true;
            case Keys.F5:
                ToggleProiezione();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ------------------------------------------------------------------ impostazioni

    private void LoadSettingsIntoUi()
    {
        _txtLogo.Text = _settings.LogoPath ?? "";
        _txtVideo.Text = _settings.VideoPath ?? "";
        LoadThumb();
        FillScreens();
        FillAudioDevices();
        _volume.Value = Math.Clamp(_settings.Volume, 0, 100);
        _player.Volume = _volume.Value;
        _lblVol.Text = _volume.Value + "%";
        _chkEnd.Checked = _settings.BackToLogoAtEnd;
        _chkPauseLogo.Checked = _settings.LogoOnPause;
    }

    private sealed record ScreenItem(Screen Screen, int Index)
    {
        public override string ToString() =>
            $"Schermo {Index + 1}{(Screen.Primary ? " (principale)" : "")} - {Screen.Bounds.Width}x{Screen.Bounds.Height}";
    }

    private void FillScreens()
    {
        _cmbScreen.Items.Clear();
        var screens = Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++) _cmbScreen.Items.Add(new ScreenItem(screens[i], i));

        int sel = Array.FindIndex(screens, s => s.DeviceName == _settings.ScreenDeviceName);
        if (sel < 0) sel = Array.FindIndex(screens, s => !s.Primary);   // di default il secondo schermo
        if (sel < 0) sel = 0;
        _cmbScreen.SelectedIndex = sel;
    }

    private sealed record AudioItem(string Id, string Name)
    {
        public override string ToString() => Name;
    }

    private void FillAudioDevices()
    {
        var current = (_cmbAudio.SelectedItem as AudioItem)?.Id ?? _settings.AudioDeviceId;
        _cmbAudio.Items.Clear();
        _cmbAudio.Items.Add(new AudioItem("", "Predefinita di Windows"));

        LibVLCSharp.Shared.Structures.AudioOutputDevice[] devices = [];
        try { devices = _player.AudioOutputDeviceEnum; } catch { }
        if (devices.Length == 0)
        {
            try { devices = _vlc.AudioOutputDevices("mmdevice"); } catch { }
        }
        foreach (var d in devices)
        {
            if (string.IsNullOrEmpty(d.DeviceIdentifier)) continue;
            _cmbAudio.Items.Add(new AudioItem(d.DeviceIdentifier, d.Description ?? d.DeviceIdentifier));
        }

        int sel = 0;
        for (int i = 0; i < _cmbAudio.Items.Count; i++)
            if (((AudioItem)_cmbAudio.Items[i]!).Id == current) sel = i;
        _cmbAudio.SelectedIndex = sel;
    }

    private void ApplyAudioDevice()
    {
        if (_cmbAudio.SelectedItem is not AudioItem a) return;
        _settings.AudioDeviceId = a.Id;
        if (!string.IsNullOrEmpty(a.Id))
        {
            try { _player.SetOutputDevice(a.Id); } catch { }
        }
    }

    private void BrowseLogo()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Scegli il logo",
            Filter = "Immagini|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Tutti i file|*.*"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _settings.LogoPath = dlg.FileName;
        _txtLogo.Text = dlg.FileName;
        LoadThumb();
        _proiettore?.SetLogo(dlg.FileName);
        _settings.Save();
    }

    private void BrowseVideo()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Scegli il video",
            Filter = "Video|*.mp4;*.mov;*.mkv;*.avi;*.wmv;*.m4v;*.mpg;*.mpeg;*.ts;*.mts;*.m2ts;*.webm;*.flv|Tutti i file|*.*"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _settings.VideoPath = dlg.FileName;
        _txtVideo.Text = dlg.FileName;
        _settings.Save();

        if (_proiettore != null)
        {
            _proiettore.ShowLogo();
            PrepareVideo();
        }
    }

    private void LoadThumb()
    {
        var old = _thumb.Image;
        _thumb.Image = null;
        old?.Dispose();
        var p = _settings.LogoPath;
        if (string.IsNullOrWhiteSpace(p) || !File.Exists(p)) return;
        try
        {
            using var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var img = Image.FromStream(fs);
            _thumb.Image = new Bitmap(img, FitSize(img.Size, new Size(240, 136)));
        }
        catch { }
    }

    private static Size FitSize(Size src, Size max)
    {
        double r = Math.Min((double)max.Width / src.Width, (double)max.Height / src.Height);
        r = Math.Min(r, 1.0);
        return new Size(Math.Max(1, (int)(src.Width * r)), Math.Max(1, (int)(src.Height * r)));
    }

    // ------------------------------------------------------------------ proiezione

    private void ToggleProiezione()
    {
        if (_proiettore != null) { CloseProiezione(); return; }

        if (_cmbScreen.SelectedItem is not ScreenItem s)
        {
            ShowError("Seleziona uno schermo");
            return;
        }
        if (s.Screen.Primary && Screen.AllScreens.Length > 1 &&
            MessageBox.Show(this, "Hai scelto lo schermo principale (quello della regia).\nVuoi proiettare comunque lì?",
                "Proiezione", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        _settings.Save();
        _proiettore = new ProiettoreForm(s.Screen, _player);
        _proiettore.SetLogo(_settings.LogoPath);
        _proiettore.FormClosed += (_, _) =>
        {
            _player.Stop();
            _proiettore = null;
            _btnProietta.Text = "PROIETTA";
            UpdateUi();
        };
        _proiettore.Show();
        _proiettore.ShowLogo();
        _btnProietta.Text = "CHIUDI PROIEZIONE";
        Activate(); // la regia resta in primo piano per i comandi da tastiera

        PrepareVideo();
    }

    private void CloseProiezione()
    {
        _player.Stop();
        _proiettore?.Close();
    }

    /// <summary>
    /// Apre il video e lo ferma sul primo fotogramma, nascosto dietro al logo.
    /// Così quando si preme PLAY parte all'istante, senza attese.
    /// Il file viene letto in streaming dal disco: non viene mai caricato tutto in memoria.
    /// </summary>
    private void PrepareVideo()
    {
        _ended = false;
        _wantPlay = false;
        var path = _settings.VideoPath;
        _player.Stop();
        var old = _media;
        _media = null;
        old?.Dispose();

        if (string.IsNullOrWhiteSpace(path)) { UpdateUi(); return; }
        if (!File.Exists(path))
        {
            ShowError("File video non trovato: " + path);
            return;
        }

        _media = new Media(_vlc, path, FromType.FromPath);
        _media.AddOption(":start-paused");
        _media.AddOption(":no-video-title-show");
        _player.Play(_media);
        ApplyAudioDevice();
        _player.Volume = _volume.Value;
        UpdateUi();
    }

    private void Play()
    {
        if (_proiettore == null)
        {
            ShowError("Premi prima PROIETTA");
            return;
        }
        if (_media == null || _ended || _player.State is VLCState.Stopped or VLCState.Ended or VLCState.Error or VLCState.NothingSpecial)
        {
            PrepareVideo();
            if (_media == null) { ShowError("Nessun video selezionato"); return; }
        }
        _proiettore.ShowVideo();
        if (_player.State != VLCState.Paused && _player.State != VLCState.Playing) _wantPlay = true;
        _player.SetPause(false);
        UpdateUi();
    }

    private void Pause()
    {
        if (_media == null) return;
        _wantPlay = false;
        _player.SetPause(true);
        if (_settings.LogoOnPause) _proiettore?.ShowLogo();
        UpdateUi();
    }

    private void StopToLogo()
    {
        _proiettore?.ShowLogo();
        if (_proiettore != null) PrepareVideo(); // riavvolge e ri-arma il video per il prossimo PLAY
        else _player.Stop();
        UpdateUi();
    }

    private void ToggleLogo()
    {
        if (_proiettore == null) return;
        if (_proiettore.LogoVisible) _proiettore.ShowVideo();
        else _proiettore.ShowLogo();
        UpdateUi();
    }

    private void OnEndReached()
    {
        _ended = true;
        if (_settings.BackToLogoAtEnd && _proiettore != null)
        {
            _proiettore.ShowLogo();
            PrepareVideo();
        }
        UpdateUi();
    }

    private void SeekTo(int value)
    {
        if (_media == null || !_player.IsSeekable) return;
        _player.Position = value / (float)_seek.Maximum;
    }

    // ------------------------------------------------------------------ stato

    private void ShowError(string text)
    {
        SetStatus(text, Color.Red);
        _statusHoldUntil = DateTime.Now.AddSeconds(6);
    }

    private void SetStatus(string text, Color color)
    {
        _lblStatus.Text = text;
        _lblStatus.ForeColor = color;
    }

    private void UpdateUi()
    {
        bool on = _proiettore != null;
        _btnPlay.Enabled = on;
        _btnPause.Enabled = on;
        _btnStop.Enabled = on;
        _btnLogo.Enabled = on;
        _btnLogo.Text = on && !_proiettore!.LogoVisible ? "MOSTRA LOGO" : "MOSTRA VIDEO";
        _btnProietta.BackColor = on ? Color.FromArgb(200, 55, 55) : SystemColors.Control;
        _btnProietta.ForeColor = on ? Color.White : SystemColors.ControlText;
        _btnProietta.UseVisualStyleBackColor = !on;

        long len = _media != null ? _player.Length : 0;
        long time = _media != null ? Math.Max(0, _player.Time) : 0;
        _lblTime.Text = $"{Fmt(time)} / {Fmt(len)}   -{Fmt(Math.Max(0, len - time))}";
        _seek.Enabled = on && len > 0;
        if (!_seeking && len > 0)
            _seek.Value = Math.Clamp((int)(_player.Position * _seek.Maximum), 0, _seek.Maximum);

        if (DateTime.Now < _statusHoldUntil) return; // lascia visibile l'ultimo errore per qualche secondo
        if (!on) SetStatus("Proiezione chiusa", Color.DimGray);
        else if (_player.IsPlaying) SetStatus("● IN ONDA - video in riproduzione", Color.FromArgb(200, 30, 30));
        else if (_proiettore!.LogoVisible) SetStatus(_media != null ? "Logo a schermo - video pronto, premi PLAY" : "Logo a schermo - nessun video", Color.FromArgb(30, 120, 200));
        else SetStatus("In pausa", Color.FromArgb(200, 120, 0));
    }

    /// <summary>Autotest: proietta, riproduce per qualche secondo e scrive l'esito su file.</summary>
    public async void RunSelfTest(string video, string resultFile)
    {
        string result;
        try
        {
            _settings.VideoPath = Path.GetFullPath(video);
            _txtVideo.Text = _settings.VideoPath;
            ToggleProiezione();
            await Task.Delay(1500);
            bool preparedPaused = _player.State == VLCState.Paused && _proiettore!.LogoVisible;
            Play();
            await Task.Delay(3000);
            long t = _player.Time;
            bool playing = _player.IsPlaying;
            Pause();
            await Task.Delay(500);
            bool paused = _player.State == VLCState.Paused;
            StopToLogo();
            await Task.Delay(1000);
            bool rearmed = _player.State == VLCState.Paused && _proiettore!.LogoVisible;
            int audioDevices = _cmbAudio.Items.Count - 1;
            bool ok = preparedPaused && playing && t > 1000 && paused && rearmed;
            result = $"{(ok ? "OK" : "FAIL")} preparedPaused={preparedPaused} playing={playing} timeMs={t} paused={paused} rearmed={rearmed} audioDevices={audioDevices}";
        }
        catch (Exception ex)
        {
            result = "FAIL " + ex;
        }
        File.WriteAllText(resultFile, result);
        _player.Stop();
        Close();
    }

    private static string Fmt(long ms) => TimeSpan.FromMilliseconds(Math.Max(0, ms)).ToString(@"hh\:mm\:ss");

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_player.IsPlaying &&
            MessageBox.Show(this, "Il video è in onda. Chiudere comunque?", "Proiezione",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            e.Cancel = true;
            return;
        }
        _settings.Save();
        _timer.Stop();
        CloseProiezione();
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _player.Dispose();
        _media?.Dispose();
        _vlc.Dispose();
        base.OnFormClosed(e);
    }
}
