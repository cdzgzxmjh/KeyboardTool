using System.Media;
using System.Text;

namespace KeyboardTool;

public static class SoundService
{
    private static readonly SemaphoreSlim _lock = new(1, 1);

    public static void PlayToggleOn() => PlayCompound(1000, 150, 80, 1300, 130);
    public static void PlayToggleOff() => PlayCompound(600, 150, 80, 350, 170);
    public static void PlayLoopStart() => PlayTone(800, 130);
    public static void PlayLoopStop() => PlayTone(280, 200);
    public static void PlayLoopSwitch() => PlayTone(1200, 120);

    private static void PlayTone(int frequency, int durationMs)
    {
        Task.Run(async () =>
        {
            try
            {
                await _lock.WaitAsync();
                try
                {
                    using var ms = GenerateTone(frequency, durationMs);
                    using var player = new SoundPlayer(ms);
                    player.PlaySync();
                }
                finally { _lock.Release(); }
            }
            catch { }
        });
    }

    private static void PlayCompound(int freq1, int dur1, int gapMs, int freq2, int dur2)
    {
        Task.Run(async () =>
        {
            try
            {
                await _lock.WaitAsync();
                try
                {
                    using var ms1 = GenerateTone(freq1, dur1);
                    using var player1 = new SoundPlayer(ms1);
                    player1.PlaySync();
                    Thread.Sleep(gapMs);
                    using var ms2 = GenerateTone(freq2, dur2);
                    using var player2 = new SoundPlayer(ms2);
                    player2.PlaySync();
                }
                finally { _lock.Release(); }
            }
            catch { }
        });
    }

    private static MemoryStream GenerateTone(int frequency, int durationMs)
    {
        int sampleRate = 8000;
        int sampleCount = Math.Max(1, sampleRate * durationMs / 1000);
        int dataSize = sampleCount * 2;
        double amplitude = 0.80;

        var ms = new MemoryStream();
        var w = new BinaryWriter(ms, Encoding.UTF8);

        // RIFF header
        w.Write(Encoding.ASCII.GetBytes("RIFF"));
        w.Write(36 + dataSize);
        w.Write(Encoding.ASCII.GetBytes("WAVE"));

        // fmt chunk (PCM, mono, 8kHz, 16-bit)
        w.Write(Encoding.ASCII.GetBytes("fmt "));
        w.Write(16);             // chunk size
        w.Write((short)1);       // PCM
        w.Write((short)1);       // mono
        w.Write(sampleRate);
        w.Write(sampleRate * 2); // byte rate
        w.Write((short)2);       // block align
        w.Write((short)16);      // bits per sample

        // data chunk
        w.Write(Encoding.ASCII.GetBytes("data"));
        w.Write(dataSize);

        // sine wave samples
        for (int i = 0; i < sampleCount; i++)
        {
            double t = (double)i / sampleRate;
            short sample = (short)(Math.Sin(2 * Math.PI * frequency * t) * 32767 * amplitude);
            w.Write(sample);
        }

        w.Flush();
        ms.Position = 0;
        return ms;
    }
}
