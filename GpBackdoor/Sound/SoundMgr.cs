using System.Reflection;
using NAudio.Wave;

namespace GpBackdoor.Sound;

public sealed class SoundMgr : IDisposable
{
    private readonly Dictionary<string, Mp3FileReader> _readers = [];
    
    private bool _disposed;
    
    public void LoadSound(string key, string path)
    {
        _readers[key] = new Mp3FileReader(
            Assembly.GetExecutingAssembly().GetManifestResourceStream("GpBackdoor." + path.Replace("/", "."))!
            );
    }

    public void PlaySound(string key)
    {
        using var waveEvent = new WaveOutEvent();
        waveEvent.Init(_readers[key]);
        waveEvent.Play();
    }

    public void Dispose()
    {
        if (_disposed) return;
        
        foreach (var reader in _readers.Values)
        {
            reader.Dispose();
        }
        
        _readers.Clear();
        _disposed = true;
    }
}