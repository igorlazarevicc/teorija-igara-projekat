using C4.Core;
using Godot;

namespace C4.Game.Ui;

// Dizajn tokeni: SVE boje, fontovi i veličine na jednom mestu.
// Ako želiš drugačiji izgled igre, menjaš samo ovaj fajl.
public static class Palette
{
    // Pozadine, od najtamnije ka najsvetlijoj
    public static readonly Color Bg0 = new("0d1222");    // pozadina aplikacije
    public static readonly Color Bg1 = new("141a2e");    // paneli
    public static readonly Color Bg2 = new("1c2440");    // kartice, redovi
    public static readonly Color Bg3 = new("26305a");    // hover
    public static readonly Color Line = new("2c3657");   // tanke ivice

    public static readonly Color TextHi = new("eef1f8");
    public static readonly Color TextLo = new("8a93ad");
    public static readonly Color Accent = new("5b8cff");
    public static readonly Color Good = new("3ddc97");
    public static readonly Color Bad = new("ff5c7a");
    public static readonly Color Warn = new("ffb547");
    public static readonly Color Pruned = new("4a5568");

    public static readonly Color Red = new("e5383b");
    public static readonly Color RedGlow = new("ff6b6e");
    public static readonly Color Yellow = new("f7c531");
    public static readonly Color YellowGlow = new("ffe07a");
    public static readonly Color BoardTop = new("2156d9");
    public static readonly Color BoardBottom = new("173fa8");

    public static Color Of(Player p) => p == Player.Red ? Red : Yellow;
    public static Color GlowOf(Player p) => p == Player.Red ? RedGlow : YellowGlow;

    // Veličine teksta
    public const int FontSmall = 13, FontBody = 16, FontLarge = 20, FontTitle = 28, FontHero = 44;

    // Fontovi: ako su .ttf fajlovi u Fonts/ (Inter, JetBrains Mono), koristimo njih.
    // Ako nisu, koristimo fontove sistema (Segoe UI / Consolas na Windowsu).
    public static readonly Font UiFont = LoadFont("res://Fonts/Inter-Regular.ttf", "Segoe UI", "Inter", "Arial");
    public static readonly Font UiBold = LoadFont("res://Fonts/Inter-SemiBold.ttf", "Segoe UI Semibold", "Segoe UI", "Arial", weight: 600);
    public static readonly Font Mono = LoadFont("res://Fonts/JetBrainsMono-Regular.ttf", "JetBrains Mono", "Cascadia Mono", "Consolas");

    static Font LoadFont(string path, string sys1, string sys2, string sys3, int weight = 400)
    {
        Font font = ResourceLoader.Exists(path)
            ? GD.Load<Font>(path)
            : new SystemFont { FontNames = [sys1, sys2, sys3], FontWeight = weight };
        // Ako fontu fali neki znak (npr. strelica), uzmi ga iz simbola sistema.
        font.Fallbacks = new Godot.Collections.Array<Font> { new SystemFont { FontNames = ["Segoe UI Symbol", "Segoe UI", "Arial"] } };
        return font;
    }

    // Zaobljen pravougaonik (osnova svih dugmadi i panela).
    public static StyleBoxFlat Box(Color bg, int radius = 10, int padH = 14, int padV = 10,
                                   Color? border = null, int borderWidth = 0)
    {
        var s = new StyleBoxFlat { BgColor = bg, AntiAliasing = true };
        s.SetCornerRadiusAll(radius);
        s.ContentMarginLeft = s.ContentMarginRight = padH;
        s.ContentMarginTop = s.ContentMarginBottom = padV;
        if (border is Color b && borderWidth > 0)
        {
            s.BorderColor = b;
            s.SetBorderWidthAll(borderWidth);
        }
        return s;
    }

    // Tema: kaže SVIM kontrolama u igri kako da izgledaju.
    // "Varijacije" (npr. PrimaryButton) su imenovani stilovi koje kontrola bira sa ThemeTypeVariation.
    public static Theme BuildTheme()
    {
        var t = new Theme { DefaultFont = UiFont, DefaultFontSize = FontBody };

        // Obično dugme
        SetButton(t, "Button", Bg2, Bg3, Accent.Darkened(0.2f), TextHi);
        // Glavno dugme (akcenat)
        t.SetTypeVariation("PrimaryButton", "Button");
        SetButton(t, "PrimaryButton", Accent, Accent.Lightened(0.12f), Accent.Darkened(0.15f), new Color("0b1020"));
        t.SetFont("font", "PrimaryButton", UiBold);
        // Providno dugme (za trake sa alatima)
        t.SetTypeVariation("GhostButton", "Button");
        SetButton(t, "GhostButton", new Color(0, 0, 0, 0), Bg2, Bg3, TextLo);
        t.SetColor("font_hover_color", "GhostButton", TextHi);

        // Tekst
        t.SetColor("font_color", "Label", TextHi);
        t.SetTypeVariation("MutedLabel", "Label");
        t.SetColor("font_color", "MutedLabel", TextLo);
        t.SetFontSize("font_size", "MutedLabel", FontSmall);
        t.SetTypeVariation("TitleLabel", "Label");
        t.SetFont("font", "TitleLabel", UiBold);
        t.SetFontSize("font_size", "TitleLabel", FontTitle);
        t.SetTypeVariation("MonoLabel", "Label");
        t.SetFont("font", "MonoLabel", Mono);
        t.SetFontSize("font_size", "MonoLabel", 14);

        // Paneli
        t.SetStylebox("panel", "PanelContainer", Box(Bg1, 14, 16, 14, Line, 1));
        t.SetTypeVariation("CardPanel", "PanelContainer");
        t.SetStylebox("panel", "CardPanel", Box(Bg2, 12, 14, 12));

        // Klizač, traka napretka, prekidač
        var track = Box(Bg3, 4, 0, 3);
        t.SetStylebox("slider", "HSlider", track);
        t.SetStylebox("grabber_area", "HSlider", Box(Accent, 4, 0, 3));
        t.SetStylebox("grabber_area_highlight", "HSlider", Box(Accent.Lightened(0.1f), 4, 0, 3));
        t.SetStylebox("background", "ProgressBar", Box(Bg3, 4, 0, 0));
        t.SetStylebox("fill", "ProgressBar", Box(Accent, 4, 0, 0));
        t.SetColor("font_color", "CheckButton", TextHi);
        t.SetColor("font_hover_color", "CheckButton", TextHi);
        t.SetColor("font_pressed_color", "CheckButton", TextHi);

        // Razmaci u kontejnerima
        t.SetConstant("separation", "VBoxContainer", 10);
        t.SetConstant("separation", "HBoxContainer", 10);
        return t;
    }

    static void SetButton(Theme t, string type, Color normal, Color hover, Color pressed, Color text)
    {
        t.SetStylebox("normal", type, Box(normal));
        t.SetStylebox("hover", type, Box(hover));
        t.SetStylebox("pressed", type, Box(pressed));
        t.SetStylebox("hover_pressed", type, Box(pressed));
        t.SetStylebox("disabled", type, Box(normal.A > 0 ? normal.Darkened(0.35f) : normal));
        t.SetStylebox("focus", type, new StyleBoxEmpty());
        t.SetColor("font_color", type, text);
        t.SetColor("font_hover_color", type, text);
        t.SetColor("font_pressed_color", type, text);
        t.SetColor("font_hover_pressed_color", type, text);
        t.SetColor("font_disabled_color", type, TextLo.Darkened(0.3f));
    }
}
