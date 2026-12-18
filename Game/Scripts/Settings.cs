using Godot;

namespace C4.Game;

// Podešavanja koja se pamte između pokretanja igre (u fajlu user://settings.cfg).
// "user://" je folder koji Godot daje igri za čuvanje podataka (na Windowsu u %APPDATA%\Godot\...).
public sealed class Settings
{
    const string FilePath = "user://settings.cfg";

    // Jedna instanca za celu igru; učitava se pri prvom pristupu.
    public static Settings Current { get; } = Load();

    public float Volume = 0.8f;
    public bool ReducedMotion;
    public bool ShowThreats = true;
    public bool ColorBlindMarks;
    public bool Fullscreen;

    // Poslednji izbor na ekranu "Nova partija"
    public int LastMode;                 // 0 protiv AI, 1 dva igrača, 2 AI protiv AI
    public string LastOpponent = "lukavi";
    public string LastRedAi = "jurisnik";
    public string LastYellowAi = "bedem";
    public int LastColor;                // 0 crveni, 1 žuti, 2 nasumično
    public int LastTimeMs = 1000;
    public bool LastShowThinking = true;

    static Settings Load()
    {
        var s = new Settings();
        var cf = new ConfigFile();
        if (cf.Load(FilePath) != Error.Ok) return s;   // prvi put: podrazumevane vrednosti

        s.Volume = cf.GetValue("audio", "volume", s.Volume).AsSingle();
        s.ReducedMotion = cf.GetValue("view", "reduced_motion", s.ReducedMotion).AsBool();
        s.ShowThreats = cf.GetValue("view", "show_threats", s.ShowThreats).AsBool();
        s.ColorBlindMarks = cf.GetValue("view", "color_blind", s.ColorBlindMarks).AsBool();
        s.Fullscreen = cf.GetValue("view", "fullscreen", s.Fullscreen).AsBool();
        s.LastMode = cf.GetValue("game", "mode", s.LastMode).AsInt32();
        s.LastOpponent = cf.GetValue("game", "opponent", s.LastOpponent).AsString();
        s.LastRedAi = cf.GetValue("game", "red_ai", s.LastRedAi).AsString();
        s.LastYellowAi = cf.GetValue("game", "yellow_ai", s.LastYellowAi).AsString();
        s.LastColor = cf.GetValue("game", "color", s.LastColor).AsInt32();
        s.LastTimeMs = cf.GetValue("game", "time_ms", s.LastTimeMs).AsInt32();
        s.LastShowThinking = cf.GetValue("game", "show_thinking", s.LastShowThinking).AsBool();
        return s;
    }

    public void Save()
    {
        var cf = new ConfigFile();
        cf.SetValue("audio", "volume", Volume);
        cf.SetValue("view", "reduced_motion", ReducedMotion);
        cf.SetValue("view", "show_threats", ShowThreats);
        cf.SetValue("view", "color_blind", ColorBlindMarks);
        cf.SetValue("view", "fullscreen", Fullscreen);
        cf.SetValue("game", "mode", LastMode);
        cf.SetValue("game", "opponent", LastOpponent);
        cf.SetValue("game", "red_ai", LastRedAi);
        cf.SetValue("game", "yellow_ai", LastYellowAi);
        cf.SetValue("game", "color", LastColor);
        cf.SetValue("game", "time_ms", LastTimeMs);
        cf.SetValue("game", "show_thinking", LastShowThinking);
        cf.Save(FilePath);
    }

    public void ApplyWindowMode() =>
        DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
}
