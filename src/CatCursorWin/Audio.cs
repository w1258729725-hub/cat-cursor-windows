using System.Media;
using System.Text;

namespace CatCursorWin;

/// <summary>
/// Tiny procedural sound set. The WAV payloads are generated locally, so the
/// app has no audio files to ship and no dependency on the original website.
/// </summary>
public sealed class SynthAudio : IDisposable
{
    private readonly Dictionary<Cue, byte[]> _wavs = new();
    private SoundPlayer? _current;
    private MemoryStream? _stream;

    public SynthAudio()
    {
        _wavs[Cue.Meow] = BuildMeow();
        _wavs[Cue.Purr] = BuildPurr();
        _wavs[Cue.Pat] = BuildPat();
        _wavs[Cue.Fall] = BuildFall();
        _wavs[Cue.Roll] = BuildRoll();
    }

    public void Play(Cue cue)
    {
        if (!_wavs.TryGetValue(cue, out var wav))
            return;
        try
        {
            _current?.Stop();
            _stream?.Dispose();
            _stream = new MemoryStream(wav, writable: false);
            _current = new SoundPlayer(_stream);
            _current.Play();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or TimeoutException)
        {
            // Audio is optional; a missing or busy sound device must not affect the overlay.
        }
    }

    public void Dispose()
    {
        try
        {
            _current?.Stop();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
        {
            // Nothing to release when the player was never initialised.
        }
        _current?.Dispose();
        _stream?.Dispose();
    }

    private const int Rate = 22050;

    private static byte[] BuildWav(Func<double, double> sample, double seconds, double gain = 0.55)
    {
        int count = (int)(seconds * Rate);
        using var ms = new MemoryStream(44 + count * 2);
        using var writer = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + count * 2);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(Rate);
        writer.Write(Rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(count * 2);
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / Rate;
            double v = Math.Clamp(sample(t) * gain, -1, 1);
            writer.Write((short)(v * short.MaxValue));
        }
        writer.Flush();
        return ms.ToArray();
    }

    private static byte[] BuildMeow()
    {
        const double dur = 0.5;
        double phase = 0;
        return BuildWav(t =>
        {
            double u = t / dur;
            double f = u < 0.28
                ? 520 + (u / 0.28) * 430
                : 950 - ((u - 0.28) / 0.72) * 470;
            f += Math.Sin(t * 2 * Math.PI * 23) * 16 * Math.Min(1, u * 3);
            phase += 2 * Math.PI * f / Rate;
            double env = Math.Min(1, t / 0.035) * Math.Pow(Math.Max(0, 1 - u), 0.72);
            double mouth = 0.72 + 0.28 * Math.Sin(t * 2 * Math.PI * 11 + 0.8);
            double s = Math.Sin(phase) * 0.6
                     + Math.Sin(phase * 2 + 0.25) * 0.3 * mouth
                     + Math.Sin(phase * 3 + 0.5) * 0.16 * (1 - u * 0.5)
                     + Math.Sin(phase * 4.02) * 0.06;
            return s * env;
        }, dur);
    }

    private static byte[] BuildPurr()
    {
        const double dur = 1.5;
        return BuildWav(t =>
        {
            double env = Math.Min(1, t / 0.14) * Math.Min(1, (dur - t) / 0.3);
            double pulse = 0.56 + 0.44 * Math.Sin(t * 2 * Math.PI * 24);
            double breathe = 0.72 + 0.28 * Math.Sin(t * 2 * Math.PI * 1.8);
            double s = Math.Sin(t * 2 * Math.PI * 76) * 0.5
                     + Math.Sin(t * 2 * Math.PI * 114 + 0.4) * 0.24
                     + Math.Sin(t * 2 * Math.PI * 152 + 0.8) * 0.14
                     + Math.Sin(t * 2 * Math.PI * 38) * 0.16;
            return s * env * pulse * breathe;
        }, dur, 0.5);
    }

    private static byte[] BuildPat()
    {
        const double dur = 0.1;
        return BuildWav(t =>
        {
            double env = Math.Exp(-t * 42);
            return (Math.Sin(t * 2 * Math.PI * 170) * 0.7 + Math.Sin(t * 2 * Math.PI * 510) * 0.22) * env;
        }, dur, 0.7);
    }

    private static byte[] BuildRoll()
    {
        const double dur = 0.3;
        double phase = 0;
        uint noise = 0x1234567;
        return BuildWav(t =>
        {
            noise = noise * 1664525 + 1013904223;
            double white = ((noise >> 9) & 0x7FFF) / 16384.0 - 1;
            double u = t / dur;
            double f = 180 + Math.Sin(Math.PI * u) * 150;
            phase += 2 * Math.PI * f / Rate;
            double env = Math.Sin(Math.PI * u);
            return (Math.Sin(phase) * 0.35 + white * 0.22) * env;
        }, dur, 0.6);
    }

    private static byte[] BuildFall()
    {
        const double dur = 0.55;
        double phase = 0;
        return BuildWav(t =>
        {
            double u = Math.Min(1, t / 0.42);
            double f = 680 - 560 * u * u;
            phase += 2 * Math.PI * f / Rate;
            double chirp = t < 0.42 ? Math.Sin(phase) * (1 - t / 0.5) * 0.6 : 0;
            double thudT = Math.Max(0, t - 0.42);
            double thud = t >= 0.42 ? Math.Sin(thudT * 2 * Math.PI * 82) * Math.Exp(-thudT * 22) * 0.9 : 0;
            return chirp + thud;
        }, dur, 0.65);
    }
}
