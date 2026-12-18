using System.Collections.Generic;
using Godot;

namespace C4.Game;

// Zvučni efekti. Ako fajl ne postoji, igra jednostavno ćuti (zvuk je opcioni).
// Očekivani fajlovi u folderu Audio/: drop, click, win, lose, draw (.ogg ili .wav).
public static class Sfx
{
    static readonly Dictionary<string, AudioStream?> Cache = new();

    public static void Play(Node owner, string name, float pitch = 1f)
    {
        float volume = Settings.Current.Volume;
        if (volume <= 0.001f) return;
        var stream = Find(name);
        if (stream is null) return;

        var player = new AudioStreamPlayer
        {
            Stream = stream,
            PitchScale = pitch,
            VolumeDb = Mathf.LinearToDb(volume),
        };
        owner.AddChild(player);
        player.Finished += player.QueueFree;   // obriši se kad završiš
        player.Play();
    }

    static AudioStream? Find(string name)
    {
        if (Cache.TryGetValue(name, out var cached)) return cached;
        AudioStream? found = null;
        foreach (var ext in new[] { ".ogg", ".wav", ".mp3" })
        {
            string path = $"res://Audio/{name}{ext}";
            if (ResourceLoader.Exists(path)) { found = GD.Load<AudioStream>(path); break; }
        }
        Cache[name] = found;
        return found;
    }
}
