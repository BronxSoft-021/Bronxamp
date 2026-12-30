using System.Net;
using System.Net.Sockets;
using System.Text;
using Bronxamp.Zvuk;
using static Bronxamp.Testovi.Spisak;

namespace Bronxamp.Testovi;

public static class KasnjenjeTestovi
{
    /// <summary>A loudness that wanders like music does, one value for every 20 ms.</summary>
    private static float[] Krivudanje(int tacaka, int seme)
    {
        var r = new Random(seme);
        var t = new float[tacaka];
        float nivo = -20;
        for (int i = 0; i < tacaka; i++)
        {
            if (i % 10 == 0) nivo = -40 + 35 * r.NextSingle();
            t[i] = nivo;
        }
        return t;
    }

    public static Task Poklapanje()
    {
        var poslato = Krivudanje(4500, 1);
        // Heard from second 45 on, and every sound 13.4 s after it left.
        var primljeno = poslato.Skip((int)((45 - 13.4) / Kasnjenje.Korak)).Take(1800).Select(v => v - 3).ToArray();
        var k = Kasnjenje.Uporedi(poslato, 0, primljeno, 45);
        Tvrdi(k is { } s && Math.Abs(s - 13.4) < 0.05, $"kašnjenje {k}, očekivano 13,4");
        Tvrdi(Kasnjenje.Uporedi(poslato, 0, Krivudanje(1800, 2), 45) == null, "tuđ zvuk ne sme da se poklopi");
        var jednolicno = Enumerable.Repeat(-12f, 4500).ToArray();
        Tvrdi(Kasnjenje.Uporedi(jednolicno, 0, jednolicno.Take(1800).ToArray(), 45) == null, "ravan ton ne kaže ništa");
        return Task.CompletedTask;
    }

    /// <summary>The player plays a file in real time, and a station sends the same file 6 s later.</summary>
    public static async Task Uzivo()
    {
        const int frekvencija = 44100;
        const double kasni = 6;
        var f = NoviFolder();
        var fajl = Path.Combine(f, "sum.wav");
        var nivoi = Krivudanje(90 * 50, 3);
        var r = new Random(4);
        using (var w = new BinaryWriter(File.Create(fajl)))
        {
            int sempala = nivoi.Length * (frekvencija / 50);
            w.Write("RIFF"u8.ToArray()); w.Write(36 + sempala * 4); w.Write("WAVE"u8.ToArray());
            w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)2);
            w.Write(frekvencija); w.Write(frekvencija * 4); w.Write((short)4); w.Write((short)16);
            w.Write("data"u8.ToArray()); w.Write(sempala * 4);
            for (int i = 0; i < sempala; i++)
            {
                var v = (short)((r.NextDouble() * 2 - 1) * Math.Pow(10, nivoi[i / (frekvencija / 50)] / 20) * short.MaxValue);
                w.Write(v); w.Write(v);
            }
        }
        var bajtovi = await File.ReadAllBytesAsync(fajl);

        using var zvuk = new ZvukPlejer();
        Tvrdi(zvuk.Pokreni(0), "BASS nije pokrenut");
        var svira = System.Diagnostics.Stopwatch.StartNew();
        Tvrdi(await zvuk.PustiAsync(new ZvukStavka(fajl)), "pesma ne kreće");

        var stanica = new TcpListener(IPAddress.Loopback, 0);
        stanica.Start();
        var server = Task.Run(async () =>
        {
            using var klijent = await stanica.AcceptTcpClientAsync();
            var tok = klijent.GetStream();
            await tok.ReadAsync(new byte[4096]);
            await tok.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: audio/wav\r\nConnection: close\r\n\r\n"));
            await tok.WriteAsync(bajtovi.AsMemory(0, 44));
            long mesto = Math.Max(0, (long)((svira.Elapsed.TotalSeconds - kasni) * frekvencija)) * 4;
            try
            {
                while (true)
                {
                    long dokle = (long)((svira.Elapsed.TotalSeconds - kasni) * frekvencija) * 4;
                    if (dokle > mesto)
                    {
                        await tok.WriteAsync(bajtovi.AsMemory(44 + (int)mesto, (int)(dokle - mesto)));
                        mesto = dokle;
                    }
                    await Task.Delay(50);
                }
            }
            catch (IOException) { }
        });
        var port = ((IPEndPoint)stanica.LocalEndpoint).Port;
        var izmereno = await Kasnjenje.Izmeri(() => zvuk.Mikser, zvuk.Frekvencija, new Uri($"http://127.0.0.1:{port}/"),
            _ => { }, CancellationToken.None, priprema: 12, slusanje: 20);
        stanica.Stop();
        Console.WriteLine($"    izmereno {izmereno:0.00} s, zadato {kasni} s");
        // What the mixer prepares ahead of the speakers has already left for the encoder, so a little is added.
        Tvrdi(izmereno is { } s && Math.Abs(s - kasni) < 1, $"izmereno {izmereno}, zadato {kasni}");
    }
}
