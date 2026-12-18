using System;
using System.Collections.Generic;
using Godot;

namespace C4.Game.Screens;

// Upravlja ekranima. Dve vrste prelaza:
//   Replace(ekran) — novi ekran zamenjuje stari (meni -> nova partija -> igra)
//   Push(ekran)    — novi ekran ide PREKO starog (igra -> stablo); Pop() ga skida i vraća stari
// Ekran ispod Push-a se "zamrzava" (ProcessMode.Disabled): ne prima ulaz i ne izvršava _Process.
public partial class ScreenRouter : Control
{
    readonly Stack<(Control Screen, Action? OnClosed)> _stack = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public void Replace(Control screen)
    {
        while (_stack.Count > 0) _stack.Pop().Screen.QueueFree();
        Add(screen, null);
    }

    public void Push(Control screen, Action? onClosed = null)
    {
        if (_stack.TryPeek(out var top))
        {
            top.Screen.ProcessMode = ProcessModeEnum.Disabled;
            top.Screen.Visible = false;
        }
        Add(screen, onClosed);
    }

    public void Pop()
    {
        if (_stack.Count <= 1) return;
        var (screen, onClosed) = _stack.Pop();
        screen.QueueFree();
        var below = _stack.Peek().Screen;
        below.ProcessMode = ProcessModeEnum.Inherit;
        below.Visible = true;
        FadeIn(below);
        onClosed?.Invoke();
    }

    void Add(Control screen, Action? onClosed)
    {
        _stack.Push((screen, onClosed));
        AddChild(screen);
        FadeIn(screen);
    }

    static void FadeIn(Control screen)
    {
        if (Settings.Current.ReducedMotion) return;
        screen.Modulate = new Color(1, 1, 1, 0);
        screen.CreateTween().TweenProperty(screen, "modulate:a", 1f, 0.22)
              .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
    }
}
