// Writes every machine voice as a WAV file and measures it, since the tools cannot hear.
using System;
using System.Diagnostics;
using System.IO;
using DarkMarsh;

static class Listen
{
    static readonly (string name, bool loop, Func<float[]> make)[] All =
    {
        ("warden-step", false, Voices.WardenStep), ("warden-scrape", true, Voices.WardenScrape), ("warden-toll", false, Voices.WardenToll),
        ("crawler-ticks", true, Voices.CrawlerTicks), ("crawler-unfold", false, Voices.CrawlerUnfold), ("crawler-chitter", false, Voices.CrawlerChitter),
        ("giant-step", false, Voices.GiantStep), ("giant-breath", true, Voices.GiantBreath), ("giant-whisper", true, Voices.GiantWhisper),
        ("statue-drag", true, Voices.StatueDrag), ("statue-breath", true, Voices.StatueBreath), ("statue-sting", false, Voices.StatueSting), ("statue-lunge", false, Voices.StatueLunge),
        ("dread-drone", true, Voices.DreadDrone), ("heartbeat", false, Voices.Heartbeat),
        ("step-ankle", false, () => WaterWaves.ShallowStep(0)), ("step-wading", false, () => WaterWaves.WadeStep(0)), ("step-deep", false, () => WaterWaves.DeepStep(0)),
        ("water-splash", false, () => WaterWaves.Splash(0)), ("water-plop", false, () => WaterWaves.Plop(0)), ("water-lap", false, () => WaterWaves.Lap(0)),
        ("water-stroke", false, () => WaterWaves.Stroke(0)), ("water-plunge", false, WaterWaves.Plunge), ("water-undertow", true, WaterWaves.Undertow),
        ("croc-bellow", false, WaterWaves.Bellow), ("croc-hiss", false, () => WaterWaves.Hiss(Crocodile.CoilTime)), ("croc-jaws", false, WaterWaves.Snap),
    };

    public static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        Console.WriteLine($"{"voice",-16} {"loop",4} {"length",7} {"peak",6} {"rms",6} {"offset",8} {"seam",6} {"usual",6} {"made in",8}");
        double total = 0.0;
        foreach ((string name, bool loop, Func<float[]> make) in All)
        {
            var clock = Stopwatch.StartNew();
            float[] samples = make();
            double spent = clock.Elapsed.TotalMilliseconds;
            total += spent;
            double peak = 0.0, square = 0.0, sum = 0.0, step = 0.0;
            for (int i = 0; i < samples.Length; i++)
            {
                double x = samples[i];
                if (double.IsNaN(x) || double.IsInfinity(x)) throw new InvalidOperationException($"{name} is not a number at sample {i}");
                peak = Math.Max(peak, Math.Abs(x));
                square += x * x;
                sum += x;
                if (i > 0) step = Math.Max(step, Math.Abs(x - samples[i - 1]));
            }
            // A seam no bigger than the largest ordinary step cannot be heard as a click. A single sound must start and end at rest.
            double seam = loop ? Math.Abs(samples[0] - samples[samples.Length - 1]) : Math.Max(Math.Abs(samples[0]), Math.Abs(samples[samples.Length - 1]));
            Console.WriteLine($"{name,-16} {(loop ? "yes" : ""),4} {samples.Length / (double)Voices.Rate,6:0.00}s {peak,6:0.000} {Math.Sqrt(square / samples.Length),6:0.000} {sum / samples.Length,8:0.00000} {seam,6:0.000} {step,6:0.000} {spent,6:0} ms");
            Write(Path.Combine(folder, name + ".wav"), samples);
        }
        Console.WriteLine($"{All.Length} voices in {total:0} ms");
    }

    static void Write(string path, float[] samples)
    {
        using var file = new BinaryWriter(File.Create(path));
        int bytes = samples.Length * 2;
        file.Write("RIFF".ToCharArray()); file.Write(36 + bytes); file.Write("WAVEfmt ".ToCharArray());
        file.Write(16); file.Write((short)1); file.Write((short)1); file.Write(Voices.Rate); file.Write(Voices.Rate * 2); file.Write((short)2); file.Write((short)16);
        file.Write("data".ToCharArray()); file.Write(bytes);
        foreach (float x in samples) file.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, x)) * 32767f));
    }
}
