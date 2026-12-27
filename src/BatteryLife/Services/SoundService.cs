using System.Media;
using BatteryLife.Core;

namespace BatteryLife.Services;

/// <summary>
/// Plays alert WAV files asynchronously with a single reusable/disposable SoundPlayer instance.
/// Falls back to embedded default WAV resources if the physical default file is not present on disk.
/// </summary>
internal sealed class SoundService : IDisposable
{
    private SoundPlayer? _player;
    private Stream? _playerStream;
    private bool _disposed;

    public bool TryPlay(string filePath, AlertKind alertKind, out string? errorMessage)
    {
        errorMessage = null;

        if (_disposed)
        {
            return false;
        }

        try
        {
            Stop();

            if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
            {
                _player = new SoundPlayer(filePath);
                _player.Play();
                return true;
            }

            if (TryGetEmbeddedDefaultFileName(filePath, alertKind, out var defaultFileName))
            {
                var stream = AssetLoader.OpenSoundStream(defaultFileName);
                if (stream is not null)
                {
                    _playerStream = stream;
                    _player = new SoundPlayer(stream);
                    _player.Play();
                    return true;
                }
            }

            errorMessage = $"Could not find sound file '{filePath}'.";
            return false;
        }
        catch (Exception ex)
        {
            Stop();
            errorMessage = ex.Message;
            return false;
        }
    }

    private static bool TryGetEmbeddedDefaultFileName(string filePath, AlertKind alertKind, out string fileName)
    {
        var expected = alertKind == AlertKind.BatteryFull
            ? Constants.FullSoundFileName
            : Constants.LowSoundFileName;

        if (string.IsNullOrWhiteSpace(filePath) ||
            string.Equals(Path.GetFileName(filePath), expected, StringComparison.OrdinalIgnoreCase))
        {
            fileName = expected;
            return true;
        }

        fileName = string.Empty;
        return false;
    }

    public void Stop()
    {
        if (_player is not null)
        {
            try
            {
                _player.Stop();
            }
            catch
            {
                // Safe to ignore during teardown.
            }
            finally
            {
                _player.Dispose();
                _player = null;
            }
        }

        if (_playerStream is not null)
        {
            _playerStream.Dispose();
            _playerStream = null;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Stop();
    }
}
