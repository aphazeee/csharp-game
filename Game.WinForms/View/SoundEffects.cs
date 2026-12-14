using System.Media;
using Game.Model;

namespace Game.WinForms.View;

/// <summary>Загружает и воспроизводит WAV-эффекты из каталога игры.</summary>
public sealed class SoundEffects : IDisposable
{
    private readonly Dictionary<SoundCue, SoundPlayer> _players = new();
    private readonly string _soundsDir;

    /// <summary>Отключает воспроизведение всех звуков при значении true.</summary>
    public bool IsMuted { get; set; }

    /// <summary>Загружает звуковые файлы из каталога Assets/Sounds рядом с приложением.</summary>
    public SoundEffects()
    {
        _soundsDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds");
        Load(SoundCue.Step, "step.wav");
        Load(SoundCue.Pickup, "pickup.wav");
        Load(SoundCue.Drop, "drop.wav");
        Load(SoundCue.Success, "success.wav");
        Load(SoundCue.Alert, "alert.wav");
        Load(SoundCue.LevelClear, "level_clear.wav");
    }

    /// <summary>Воспроизводит указанный звуковой сигнал, если звук не выключен.</summary>
    public void Play(SoundCue cue)
    {
        if (IsMuted || !_players.TryGetValue(cue, out SoundPlayer? player))
            return;

        try
        {
            player.Play();
        }
        catch
        {
            // игра не останавливается
        }
    }

    private void Load(SoundCue cue, string fileName)
    {
        string path = Path.Combine(_soundsDir, fileName);
        if (!File.Exists(path))
            return;

        try
        {
            _players[cue] = new SoundPlayer(path);
        }
        catch
        {
            // игра не останавливается
        }
    }

    /// <summary>Освобождает загруженные проигрыватели звуковых эффектов.</summary>
    public void Dispose()
    {
        foreach (SoundPlayer player in _players.Values)
            player.Dispose();

        _players.Clear();
    }
}
