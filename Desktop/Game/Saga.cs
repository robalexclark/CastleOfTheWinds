using CastleOfTheWinds.Recovery;
using CastleOfTheWinds.Runtime;
using Godot;
using Northkeep;
using System;
using System.IO;
using System.Linq;
using File = System.IO.File;

public partial class Main
{
    readonly CanvasLayer hud = new();
    readonly Control overlay = new();
    readonly AudioStreamPlayer score = new();
    readonly ConfigFile prefs = new();
    readonly Label error = new();
    const string PrefsFile = "user://settings.cfg";
    EpisodeTwoStartSession second;
    bool demo;
    Action back;
    bool Outdoors => second == null ? state.Area <= 1 : state.Area == 0;
    string Chapter => demo ? "TRAINING" : second == null ? "ACT I" : "ACT II";
    string Location => Outdoors ? second != null ? "THE KEEP" : state.Area == 0 ? "THE VILLAGE" : "NORTHERN PASS" : $"DEPTH  {state.Area}";
    readonly NeImage[] episodes = new NeImage[2];
    NeImage ImageFor(int act) => episodes[act - 1] ??= new(GamePath(act));
    string Checkpoint => ProjectSettings.GlobalizePath(demo ? "user://encounter.sav" : "user://journey.sav");

    void InitMenu()
    {
        var theme = new Theme();
        foreach (var (name, fill, edge) in new[]
        {
            ("normal", "162b3b", "375366"), ("hover", "24485c", "d1b078"),
            ("pressed", "213949", "f4cc88"), ("disabled", "102131", "243644")
        })
        {
            var style = Trim(fill, edge);
            style.ShadowSize = 0;
            style.ContentMarginLeft = style.ContentMarginRight = 8;
            theme.SetStylebox(name, "Button", style);
        }
        theme.SetColor("font_color", "Button", Ink("e2ebee"));
        theme.SetColor("font_hover_color", "Button", Ink("ffdfa6"));
        theme.SetColor("font_disabled_color", "Button", Ink("8da3b1"));
        overlay.Theme = dismiss.Theme = theme;
        hud.AddChild(overlay);
        overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        overlay.Hide();
        hud.AddChild(error);
        var border = Trim("081421fc", "b68c53");
        border.SetContentMarginAll(9);
        hintBox.AddThemeStyleboxOverride("normal", border);
        hintBox.AddThemeFontSizeOverride("font_size", 15);
        hintBox.AddThemeColorOverride("font_color", Ink("ffe6bd"));
        hud.AddChild(hintBox);
        error.Position = new(36, 600);
        error.AddThemeConstantOverride("outline_size", 5);
        error.Modulate = Ink("ffaf86");
        error.MouseFilter = Control.MouseFilterEnum.Ignore;
        error.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        error.Size = new(1200, 48);
        prefs.Load(PrefsFile);
        if (!prefs.HasSectionKey("play", "music_volume"))
            prefs.SetValue("play", "music_volume", prefs.GetValue("play", "volume", .38f));
        score.Stream = GD.Load<AudioStreamOggVorbis>("res://Passage.ogg");
        ((AudioStreamOggVorbis)score.Stream).Loop = true;
        AddChild(score);
        ApplySettings();
        if (DisplayServer.GetName() != "headless") score.Play();
        AddChild(sound);
        if (OS.GetCmdlineUserArgs().Contains("--encounter")) StartDemo();
        else TitleScreen();
    }

    readonly AudioStreamPlayer sound = new();
    void Cue(bool strike)
    {
        if (DisplayServer.GetName() == "headless") return;
        sound.Stream = GD.Load<AudioStreamWav>(strike ? "res://Strike.wav" : "res://Step.wav");
        sound.VolumeDb = Mathf.LinearToDb((float)prefs.GetValue("play", "volume", .38f)) - (strike ? 6 : 0);
        sound.PitchScale = (float)GD.RandRange(.89, 1.1);
        sound.Play();
    }
    public override void _ExitTree()
    {
        score.Stop();
        sound.Stop();
    }

    int ReadingSize => (bool)prefs.GetValue("play", "large_print", false) ? 23 : 18;

    void ApplySettings()
    {
        float scale = Mathf.Clamp((int)prefs.GetValue("play", "hud_percent", 100), 85, 125) / 100f;
        var card = portrait.GetParent<Control>();
        var atlas = miniMap.GetParent<Control>();
        atlas.PivotOffset = new(atlas.Size.X, 0);
        card.Scale = atlas.Scale = Vector2.One * scale;
        effects.Position = new(19, card.Position.Y + card.Size.Y * scale + 6);
        transcript.AddThemeFontSizeOverride("normal_font_size", ReadingSize - 2);
        score.VolumeLinear = (float)prefs.GetValue("play", "music_volume");
        GetViewport().Msaa3D = (bool)prefs.GetValue("play", "edges", true) ? Viewport.Msaa.Msaa4X : Viewport.Msaa.Disabled;
        GetWindow().Mode = (bool)prefs.GetValue("play", "fullscreen", false) ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
    }

    static void ClearChildren(Node parent)
    {
        foreach (var child in parent.GetChildren()) { parent.RemoveChild(child); child.QueueFree(); }
    }

    void ClearOverlay()
    {
        ClearChildren(overlay);
        overlay.Hide();
        fullMap = null;
        error.Text = "";
        back = null;
    }

    static Label Caption(Container parent, string text, int size = 17, string color = "f6e4c0")
    {
        var label = new Label { Text = text.Replace("\r", ""), Modulate = Ink(color), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        parent.AddChild(label);
        return label;
    }

    static void MarkSelected(Button button)
    {
        button.AddThemeStyleboxOverride("normal", Trim("254256", "deb371"));
        button.AddThemeColorOverride("font_color", Ink("ffe2a2"));
    }
    Button Link(Container parent, string text, Action action, Texture2D icon = null)
    {
        var button = Row(text, icon);
        if (overlay.IsAncestorOf(parent)) button.FocusMode = Control.FocusModeEnum.All;
        button.AddThemeFontSizeOverride("font_size", 16);
        button.Pressed += () => Guard(action);
        parent.AddChild(button);
        return button;
    }
    void CloseButton(Container header)
    {
        var close = Link(header, "×", ClearOverlay);
        close.AccessibilityName = "Close";
        close.AccessibilityDescription = "Close   [Esc]";
        close.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        close.CustomMinimumSize = new(42, 40);
        close.AddThemeFontSizeOverride("font_size", 24);
        close.AddThemeColorOverride("font_color", Ink("ffda99"));
    }

    static HBoxContainer Line(Container parent)
    {
        var line = new HBoxContainer();
        parent.AddChild(line);
        return line;
    }

    static VBoxContainer Scroll(Container parent, int height)
    {
        var scroll = new ScrollContainer { FollowFocus = true, CustomMinimumSize = new(0, height), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(list); parent.AddChild(scroll);
        return list;
    }

    VBoxContainer Sheet(string title, Action cancel = null, bool landscape = false)
    {
        ClearOverlay();
        dismiss.Hide();
        overlay.Show();
        back = cancel;
        if (landscape)
        {
            overlay.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>("res://Fjord.png"),
                Size = new(1280, 800),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
            });
        }
        else overlay.AddChild(new ColorRect { Color = Ink("030913ad"), Size = new(1280, 800) });
        var center = new CenterContainer { Position = new(landscape ? 40 : 0, 0), Size = new(landscape ? 500 : 1280, 786) };
        overlay.AddChild(center);
        var panel = new PanelContainer { CustomMinimumSize = new(landscape ? 458 : 612, 0) };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = Ink(landscape ? "04101aa8" : "0c1b29fc"),
            BorderWidthTop = 2,
            BorderWidthBottom = 1,
            BorderColor = Ink("b68c53"),
            ContentMarginLeft = 28,
            ContentMarginRight = 28,
            ContentMarginTop = 23,
            ContentMarginBottom = 23
        });
        center.AddChild(panel);
        if (!Reduced)
        {
            panel.Modulate = new(1, 1, 1, .5f);
            panel.CreateTween().TweenProperty(panel, "modulate:a", 1f, .12);
        }
        panel.Draw += () =>
        {
            var middle = new Vector2(panel.Size.X / 2, 1);
            foreach (int offset in new[] { -13, 0, 13 })
                Diamond(panel, middle + Vector2.Right * offset, offset == 0 ? 6 : 3, Ink("edc787"));
        };
        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 8);
        panel.AddChild(list);
        if (title != null && cancel == ClearOverlay)
        {
            var header = Line(list);
            var label = Caption(header, title, 24, "ffda99");
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            label.VerticalAlignment = VerticalAlignment.Center;
            CloseButton(header);
        }
        else if (title != null) Caption(list, title, landscape ? 27 : 24, "ffda99");
        return list;
    }

    string GamePath(int act)
    {
        string directory = Path.GetDirectoryName(OS.GetExecutablePath());
        if (OS.HasFeature("macos")) directory = Path.GetFullPath(Path.Combine(directory, "../../.."));
        if (NeImage.PackPath(directory, act) is string pack) return pack;
        string local = Path.Combine(root, $"castwind/castle{act}/CASTLE{act}.EXE");
        return File.Exists(local) && NeImage.IsGameFile(local, act) ? local : prefs.GetValue("files", $"episode{act}", "").AsString();
    }

    void ChooseGameFile(int act)
    {
        var list = Sheet("Set up Northkeep", landscape: true);
        Caption(list, "Select your original English Windows game files. Both episodes are required. Only the locations are saved.");
        var notice = Caption(list, $"Choose CASTLE{act}.EXE");
        Link(list, $"Browse for CASTLE{act}.EXE", () =>
        {
            var dialog = new FileDialog { Access = FileDialog.AccessEnum.Filesystem, FileMode = FileDialog.FileModeEnum.OpenFile,
                Title = $"Select CASTLE{act}.EXE", CurrentDir = OS.GetSystemDir(OS.SystemDir.Downloads) };
            dialog.Canceled += dialog.QueueFree;
            dialog.FileSelected += path =>
            {
                dialog.QueueFree();
                if (!NeImage.IsGameFile(path, act)) { notice.Text = $"Missing or unsupported file. Choose CASTLE{act}.EXE."; return; }
                prefs.SetValue("files", $"episode{act}", path);
                prefs.Save(PrefsFile);
                TitleScreen();
            };
            overlay.AddChild(dialog);
            dialog.PopupCentered(new(780, 520));
        });
        Link(list, "Quit", () => GetTree().Quit());
    }

    void TitleScreen()
    {
        if (state == null)
            for (int act = 1; act <= 2; act++)
                if (!NeImage.IsGameFile(GamePath(act), act)) { ChooseGameFile(act); return; }
        var list = Sheet("N O R T H K E E P", landscape: true);
        Caption(list, "Castle of the Winds", 33);
        Caption(list, "THE TWO ACTS     /     A NORTHERN SAGA\n", 14, "84d5cd");
        if (state != null)
        {
            Link(list, "Resume", ClearOverlay);
            if (state.DeathReason == null && state.Terminal == null && state.Casting == null)
            {
                var checkpoints = Line(list);
                Link(checkpoints, "F5    Save checkpoint", () => { ClearOverlay(); Save(); });
                Link(checkpoints, "F9    Load checkpoint", Reload).Disabled = !File.Exists(Checkpoint);
            }
        }
        if (File.Exists(ProjectSettings.GlobalizePath("user://journey.sav")))
            Link(list, "Continue campaign", () => LoadFile(ProjectSettings.GlobalizePath("user://journey.sav")));
        Link(list, "New campaign", CreateHero);
        Link(list, "Load a save", () => Browse(false));
        Link(list, "Import a victorious hero", () => Browse(true));
        Link(list, "Settings", Settings);
        Link(list, "Quit", () => GetTree().Quit());
        if (state != null) back = ClearOverlay;
    }

    void Settings()
    {
        var list = Sheet("Settings", TitleScreen, true);
        void Volume(string key, string label, AudioStreamPlayer player)
        {
            Caption(list, label);
            var slider = new HSlider { MaxValue = 1, Step = .01, Value = (double)prefs.GetValue("play", key, .38) };
            slider.ValueChanged += v => { prefs.SetValue("play", key, v); player.VolumeLinear = (float)v; };
            list.AddChild(slider);
        }
        Volume("music_volume", "Music volume", score);
        Volume("volume", "Sound effects volume", sound);
        void Toggle(string key, string label, bool initial)
        {
            var b = new CheckButton { Text = label, ButtonPressed = (bool)prefs.GetValue("play", key, initial) };
            b.Toggled += enabled => { prefs.SetValue("play", key, enabled); ApplySettings(); };
            list.AddChild(b);
        }
        Toggle("edges", "Smooth edges", true);
        Toggle("fullscreen", "Fullscreen", false);
        Toggle("motion", "Reduce motion", false);
        Toggle("labels", "Show location labels", true);
        Toggle("large_print", "Larger story, journal and log text", false);
        var scale = new OptionButton { Name = "HudScale" };
        foreach (int percent in new[] { 85, 100, 110, 125 }) scale.AddItem($"Map and vitals     ·     {percent}%", percent);
        scale.Select(scale.GetItemIndex((int)prefs.GetValue("play", "hud_percent", 100)));
        scale.ItemSelected += _ => { prefs.SetValue("play", "hud_percent", scale.GetSelectedId()); ApplySettings(); };
        list.AddChild(scale);
        back = () => { prefs.Save(PrefsFile); lastScene = null; TitleScreen(); };
        Link(list, "Done", back);
    }

    void CreateHero()
    {
        var list = Sheet("Create your hero", TitleScreen, true);
        var name = new LineEdit { Text = "Eira", MaxLength = 79, PlaceholderText = "Name" };
        list.AddChild(name);
        var row = Line(list);
        var appearance = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        appearance.AddItem("Female"); appearance.AddItem("Male"); row.AddChild(appearance);
        var difficulty = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        for (int i = 0; i < 4; i++) difficulty.AddItem($"Difficulty   {i}");
        difficulty.Select(1);
        row.AddChild(difficulty);
        var points = Caption(list, "", 16, "83dec9");
        var stats = new SpinBox[4];
        string[] labels = ["Strength", "Intelligence", "Constitution", "Dexterity"];
        int[] defaults = [60, 50, 62, 58];
        for (int i = 0; i < 4; i++)
        {
            var line = Line(list);
            Caption(line, labels[i]).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            stats[i] = new SpinBox { MinValue = 20, MaxValue = 72, Value = defaults[i], CustomMinimumSize = new(116, 0) };
            line.AddChild(stats[i]);
        }
        Caption(list, "Starting spell");
        var spells = new OptionButton();
        var first = ImageFor(1);
        foreach (var choice in StartingSpellRecovery.ReadChoices(first))
            spells.AddIconItem(SpellIcon(choice.Index), choice.Name, choice.Index);
        list.AddChild(spells);
        var begin = Link(list, "Begin journey", () =>
        {
            var next = OpeningGameSession.NewCharacter(first, name.Text.Trim(), stats.Select(s => (byte)s.Value).ToArray(),
                appearance.Selected == 0, spells.GetSelectedId(), difficulty.Selected, GD.Randi());
            Enter(next, null, false, "The northern road leads out of the village. Look for the shop signs.");
            var intro = Sheet("The story begins");
            string text = StoryTextRecovery.Read(first, 1, state.Female);
            Remember("The story begins", text);
            Caption(Scroll(intro, 426), text, ReadingSize);
            Link(intro, "Enter the village", ClearOverlay);
        });
        void Budget()
        {
            int remaining = 230 - stats.Sum(s => (int)s.Value);
            points.Text = $"{remaining} points remaining   ·   Allocate 130 to 230";
            begin.Disabled = remaining is < 0 or > 100 || string.IsNullOrWhiteSpace(name.Text);
        }
        foreach (var spin in stats) spin.ValueChanged += _ => Budget();
        name.TextChanged += _ => Budget();
        Budget();
        Link(list, "Back", TitleScreen);
    }

    void Browse(bool winner)
    {
        var dialog = new FileDialog
        {
            FileMode = FileDialog.FileModeEnum.OpenFile,
            Access = FileDialog.AccessEnum.Filesystem,
            Title = winner ? "Choose a completed Act I save" : "Choose a save from either act",
            CurrentDir = OS.GetUserDataDir()
        };
        dialog.FileSelected += path => { dialog.QueueFree(); Guard(() => LoadFile(path, winner)); };
        dialog.Canceled += () => dialog.QueueFree();
        overlay.AddChild(dialog);
        dialog.PopupCentered(new(760, 510));
    }

    void Enter(OpeningGameSession first, EpisodeTwoStartSession next, bool training, string message)
    {
        var initial = first?.ResolveTurn() ?? next.ResolveTurn();
        game = first; second = next; demo = training;
        history.Clear();
        journal = new();
        levelGain = null;
        SetLog(false);
        yaw = targetYaw = .3f; turnSpeed = 0; lastScene = null; camera.Size = training ? 12.7f : 11.8f;
        ClearOverlay();
        dismiss.Hide();
        Refresh(message, initial);
    }
    public void StartDemo() => Enter(Encounter.Start(root, ImageFor(1)), null, true, "Right-click a kobold to choose an action or cast a spell.");
    void LoadFile(string path, bool winner = false, bool training = false)
    {
        if (!File.Exists(path)) throw new IOException("No checkpoint yet. Use F5 to save first.");
        if (new FileInfo(path).Length > 1024 * 1024) throw new InvalidDataException("Choose a Castle save under 1 MiB.");
        var bytes = File.ReadAllBytes(path);
        if (winner) Enter(null, CampaignContent.ContinueCampaign(ImageFor(1), ImageFor(2), bytes), false, "Act II");
        else if (bytes is [0x77, 0x77, 1, ..]) Enter(null, EpisodeTwoStartSession.Load(ImageFor(2), bytes), false, "Act II restored.");
        else Enter(OpeningGameSession.Load(ImageFor(1), bytes, 42), null, training, "Checkpoint restored.");
        RestoreNotes(path, bytes);
    }

    static void WriteSave(string path, byte[] data)
    {
        File.WriteAllBytes(path + ".tmp", data);
        File.Move(path + ".tmp", path, true);
    }

    void Handoff()
    {
        var winner = game.Save();
        SaveJourney(ProjectSettings.GlobalizePath("user://victory.sav"), winner);
        var next = CampaignContent.ContinueCampaign(ImageFor(1), ImageFor(2), winner);
        var initial = next.ResolveTurn();
        game.ResolvePartOneEnding(1);
        second = next; game = null; demo = false; lastScene = null;
        Refresh("Act II", initial);
    }
}
