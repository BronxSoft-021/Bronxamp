using System.Diagnostics;
using System.Text.Json.Nodes;
using Bronxamp.Vm;
using Bronxamp.Sistem;
using static Bronxamp.Testovi.Spisak;

namespace Bronxamp.Testovi;

// Two real desktop processes, two BASS encoders and a shared token. All connections are loopback.
internal static class DvaStudija
{
    public static async Task Proveri(GlavniVm vm, string folder, bool prvi)
    {
        using var prijem = new StreamTest.LazniIcecast();
        var ime = prvi ? "studio-a" : "studio-b";
        var moj = Directory.CreateDirectory(Path.Combine(folder, ime)).FullName;
        Console.WriteLine($"{ime} PID={Environment.ProcessId}");
        void Signal(string ime) => File.WriteAllText(Path.Combine(folder, ime), "");
        async Task Cekaj(Func<bool> uslov,string sta)
        {
            for (int i=0; i<300; i++) { if(uslov()) return; await Task.Delay(100); }
            throw new TimeoutException(ime + " " + sta);
        }
        Task SignalOd(string ime) => Cekaj(()=>File.Exists(Path.Combine(folder, ime)),ime);
        async Task Pripremi(string server, string token)
        {
            var p=vm.Podesavanja;
            p.Telefon=true;
            p.TelefonRacunar=ime;
            p.TelefonServer=server;
            p.TelefonKljuc=Zastita.Sifruj(token);
            p.ProfiliEmitovanja.Add(new("lokal",ime,"127.0.0.1",prijem.Port,"/test",Lozinka:Zastita.Sifruj("test")));
            p.AktivniProfilId="lokal";
            vm.OsveziTelefon();
            var fajl=ZvukTestovi.NapisiWav(moj,ime+".wav",440,0,44100*75);
            await vm.DodajMuzikuAsync([fajl]);
            await Task.Delay(900);
            if (vm.Plejer.StanjeZvuka != Zvuk.ZvukStanje.Svira) vm.Plejer.PustiPauza();
        }
        async Task Emituj(bool radi)
        {
            vm.Plejer.UkljuciEmitovanjeCommand.Execute(null);
            await Cekaj(()=>vm.Plejer.PovezanNaServer==radi && (!radi || prijem.BajtovaZvuka>0),"emitovanje "+radi);
            Console.WriteLine($"{ime} etar={radi} MP3={prijem.BajtovaZvuka}");
        }
        if(!prvi)
        {
            await Pripremi(Environment.GetEnvironmentVariable("LOCAL_STUDIO_URL")!,Environment.GetEnvironmentVariable("LOCAL_STUDIO_TOKEN")!);
            Signal("spreman");
            await SignalOd("ukljuci");
            await Emituj(true);
            Signal("b-uzivo");
            await SignalOd("iskljuci");
            await Emituj(false);
            Signal("b-kraj");
            await SignalOd("kraj");
            return;
        }
        using var baza=new Bronxamp.Server.Baza(Path.Combine(folder,"server"));
        var token=baza.NoviHost("studio");
        await using var server=Bronxamp.Server.Program.Napravi(baza,false,"--urls=http://127.0.0.1:0");
        await server.StartAsync();
        var url=server.Urls.First()+"/";
        await Pripremi(url,token);
        await Emituj(true);
        JsonNode? Snimak() => baza.Stanje() is { } s ? JsonNode.Parse(s.Json) : null;
        bool Vodi(string id) => Snimak() is { } s && (bool?)s["etar"]==true && s["player"]?["title"]?.ToString().Contains(id)==true;
        await Cekaj(()=>Vodi(ime),"nema A: "+Snimak()?["player"]);
        var sesija=Snimak()!["hostSessionId"]!.ToString();
        var psi=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
        foreach(var arg in new[]{"--ekran",folder,"studio-b","--bez-zvuka"}) psi.ArgumentList.Add(arg);
        psi.Environment["PLEJER_PODACI"]=Path.Combine(folder,"profil-b");
        psi.Environment["LOCAL_STUDIO_URL"]=url;
        psi.Environment["LOCAL_STUDIO_TOKEN"]=token;
        using var b=Process.Start(psi)!;
        await SignalOd("spreman");
        var pre=prijem.BajtovaZvuka;
        await Task.Delay(5100);
        Tvrdi(Vodi(ime) && Snimak()!["hostSessionId"]!.ToString()==sesija && prijem.BajtovaZvuka>pre,"priprema B prekida A");
        Console.WriteLine("OK idle B leaves A and its session intact");
        Signal("ukljuci");
        await SignalOd("b-uzivo");
        await Emituj(false);
        await Cekaj(()=>Vodi("studio-b"),"nema B");
        Console.WriteLine("OK A -> B");
        Signal("iskljuci");
        await SignalOd("b-kraj");
        await Emituj(true);
        await Cekaj(()=>Vodi(ime),"nije se vratio A");
        await Task.Delay(4500);
        Tvrdi(Vodi(ime),"nestabilan A");
        Signal("kraj");
        await b.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
        Tvrdi(b.ExitCode==0 && Vodi(ime),"izlazak B je poremetio A");
        await Emituj(false);
        Console.WriteLine("OK B -> A");
        vm.Podesavanja.Telefon = false;
        vm.OsveziTelefon();
        await Cekaj(() => Snimak()?["kraj"]?.GetValue<bool>() == true, "odjava A");
        foreach (var profil in new[] { Putanje.Podaci, Path.Combine(folder,"profil-b") })
        {
            var log = Path.Combine(profil,"greske.log");
            Tvrdi(!File.Exists(log) || !File.ReadLines(log).Any(red => red.Contains("IOException")),
                "Greška veze tokom promene studija");
        }
        await server.StopAsync();
    }
}
