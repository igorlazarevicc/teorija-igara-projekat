using System;
using Godot;

namespace C4.Game.Ui;

// Male fabrike kontrola, da kod ekrana bude kraći i čitljiviji.
public static class UiKit
{
    public static Label Label(string text, int size = Palette.FontBody, Color? color = null)
    {
        var l = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        if (size != Palette.FontBody) l.AddThemeFontSizeOverride("font_size", size);
        if (color is Color c) l.AddThemeColorOverride("font_color", c);
        return l;
    }

    public static Label Muted(string text) => new() { Text = text, ThemeTypeVariation = "MutedLabel", VerticalAlignment = VerticalAlignment.Center };

    public static Label Title(string text) => new() { Text = text, ThemeTypeVariation = "TitleLabel" };

    public static Label Mono(string text, Color? color = null)
    {
        var l = new Label { Text = text, ThemeTypeVariation = "MonoLabel", VerticalAlignment = VerticalAlignment.Center };
        if (color is Color c) l.AddThemeColorOverride("font_color", c);
        return l;
    }

    // variation: "" (obično), "PrimaryButton" ili "GhostButton"
    public static Button Button(string text, Action onPressed, string variation = "")
    {
        // FocusMode.None: dugme ne "pamti" fokus tastature, pa Space/Enter ne okidaju slučajno dugme.
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.None, ThemeTypeVariation = variation };
        b.Pressed += onPressed;
        return b;
    }

    public static VBoxContainer VBox(int separation = 10)
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", separation);
        return v;
    }

    public static HBoxContainer HBox(int separation = 10)
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", separation);
        return h;
    }

    public static MarginContainer Margin(int h, int v)
    {
        var m = new MarginContainer();
        m.AddThemeConstantOverride("margin_left", h);
        m.AddThemeConstantOverride("margin_right", h);
        m.AddThemeConstantOverride("margin_top", v);
        m.AddThemeConstantOverride("margin_bottom", v);
        return m;
    }

    // Prazna kontrola koja se širi i gura susede na krajeve reda.
    public static Control Spacer() => new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };

    public static T FullRect<T>(T c) where T : Control
    {
        c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return c;
    }

    public static ColorRect Background(Color color) =>
        FullRect(new ColorRect { Color = color, MouseFilter = Control.MouseFilterEnum.Ignore });

    // Sva deca (i deca dece) ignorišu miš: koristi se kad stavljamo sadržaj UNUTAR dugmeta.
    public static void IgnoreMouse(Control root)
    {
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
        foreach (var child in root.GetChildren())
            if (child is Control c) IgnoreMouse(c);
    }
}
