using System.Diagnostics;
using Bronxamp.Podaci;
using Bronxamp.Prikaz;
using Microsoft.Win32.SafeHandles;

namespace Bronxamp.Sistem;

/// <summary>
/// Brings the program back when it dies in the middle of a day. While a day runs, a second copy of the program waits
/// without a window or sound. It starts the program again only after a crash: closing it, or stopping the day, sends
/// the guard away too. The restarted program then carries on by the clock (see DanStrana.NastaviAkoTreba).
/// </summary>
public static class Cuvar
{
    public const string Argument = "--cuvar";

    private static readonly int[] Pauze = [1, 5, 15, 30, 60];
    private static readonly TimeSpan Mirno = TimeSpan.FromMinutes(10);

    private static EventWaitHandle? _kraj;

    private static string Ime(int pid) => $"BronxSoftBronxampCuvar-{pid}";
    private static EventWaitHandle Kraj(int pid) => new(false, EventResetMode.ManualReset, Ime(pid) + "-kraj");

    /// <summary>How long to wait before a restart. Crashes one after another slow down, but it never gives up during a day.</summary>
    public static TimeSpan Pauza(int uzastopnih) => TimeSpan.FromSeconds(Pauze[Math.Min(uzastopnih, Pauze.Length - 1)]);

    /// <summary>Called by the program when a day starts or ends.</summary>
    public static void Prati(bool danTraje)
    {
        try
        {
            if (!danTraje)
            {
                _kraj?.Set();
                return;
            }
            _kraj ??= Kraj(Environment.ProcessId);
            _kraj.Reset();
            var start = Start($"{Argument} {Environment.ProcessId}");
            // Through the shell, so the guard does not hold on to the pipe of the encoder.
            start.UseShellExecute = true;
            using var _ = Process.Start(start);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException
                                       or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Čuvar programa", ex);
        }
    }

    private static ProcessStartInfo Start(string argumenti) => new(Environment.ProcessPath!,
        Environment.GetCommandLineArgs().Contains("--bez-zvuka") ? (argumenti + " --bez-zvuka").Trim() : argumenti)
    {
        WorkingDirectory = AppContext.BaseDirectory,
    };

    /// <summary>The guard itself. Returns when there is nothing left to guard.</summary>
    public static void Cuvaj(int pid, Func<bool> sistemSeGasi)
    {
        int uzastopnih = 0;
        Process? proces = null;
        try
        {
            proces = Process.GetProcessById(pid);
        }
        catch (ArgumentException)
        {
            // It died before the guard was up.
        }

        while (true)
        {
            using var jedini = new Mutex(false, Ime(pid));
            try
            {
                if (!jedini.WaitOne(TimeSpan.FromSeconds(5))) return;   // the guard that restarted it is still here
            }
            catch (AbandonedMutexException) { }

            try
            {
                using var kraj = Kraj(pid);
                var od = Stopwatch.StartNew();
                int kod = -1;
                if (proces != null)
                {
                    using (proces)
                    using (var gotov = new ManualResetEvent(false) { SafeWaitHandle = new SafeWaitHandle(proces.Handle, false) })
                    {
                        if (WaitHandle.WaitAny([kraj, gotov]) == 0) return;
                        kod = proces.ExitCode;
                    }
                }
                if (kod == 0 || kraj.WaitOne(0)) return;
                if (od.Elapsed >= Mirno) uzastopnih = 0;

                while (true)
                {
                    Thread.Sleep(Pauza(uzastopnih++));
                    // Somebody opened it by hand, the day is over, or Windows is closing everything.
                    if (sistemSeGasi() || JedanPrimerak.Radi || SlozenDan.UToku(Putanje.Dani, DateTime.Now) == null) return;
                    Rec.Jezik = Podesavanja.Ucitaj().Jezik;
                    DnevnikRada.Upisi(VrstaZapisaRada.Greska, Rec.T("Bronxamp se neočekivano ugasio usred dana. Pokreće se ponovo."));
                    try
                    {
                        proces = Process.Start(Start(""));
                    }
                    catch (System.ComponentModel.Win32Exception ex)
                    {
                        Dnevnik.Greska("Ponovno pokretanje", ex);
                        continue;
                    }
                    if (proces == null) continue;
                    pid = proces.Id;
                    break;
                }
            }
            finally
            {
                jedini.ReleaseMutex();
            }
        }
    }
}
