package rs.bronxsoft.bronxamp;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.Service;
import android.media.AudioAttributes;
import android.net.Uri;
import android.content.Intent;
import android.content.pm.ServiceInfo;
import android.os.Build;
import android.os.Handler;
import android.os.IBinder;
import android.os.Looper;
import android.os.PowerManager;
import android.os.SystemClock;

import org.json.JSONObject;

import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.List;
import java.util.Locale;

/** Keeps the connection open also with the screen off, and notifies. */
public final class Nadzor extends Service {
    private static final long RAZMAK_MS = 1_000;
    private static final int STALNO = 1;

    private final Dogadjaji dogadjaji = new Dogadjaji();
    private final Handler posao = new Handler(Looper.getMainLooper());
    private PowerManager.WakeLock budnost;
    private String poslednjiPut = "", poslednjaPesma = "", stalno = "";
    private long prikaziDo;
    // A quiet update of the same notification stops its sound: longer than the recorded voice (10.7 s).
    private static final long PRIKAZ = 12_000;
    private boolean probniStrim;
    static final String LOKALNO = "rs.bronxsoft.bronxamp.PROBA";
    static Dogadjaji.LokalnaProba lokalna;
    private boolean lokalniPrikaz;

    private final Runnable provera = new Runnable() {
        @Override
        public void run() {
            proveri();
            posao.postDelayed(this, RAZMAK_MS);
        }
    };

    private String t(int id, Object... p) {
        return Stanje.preveden(this).getString(id, p);
    }

    @Override
    public void onCreate() {
        NotificationManager m = getSystemService(NotificationManager.class);
        // Remove separate alerts left behind by earlier versions.
        for (int id = 2; id <= 4; id++) m.cancel(id);
        m.createNotificationChannel(new NotificationChannel("stanje", t(R.string.kanal_stanje), NotificationManager.IMPORTANCE_LOW));
        // A channel cannot be changed once it exists, so the louder one has a new name.
        m.deleteNotificationChannel("upozorenja");
        NotificationChannel upozorenja = new NotificationChannel("upozorenja2", t(R.string.kanal_upozorenja), NotificationManager.IMPORTANCE_HIGH);
        upozorenja.enableVibration(true);
        upozorenja.setVibrationPattern(new long[]{0, 400, 200, 400});
        m.createNotificationChannel(upozorenja);
        // A broken connection has its own recorded voice. A silenced phone stays silent: it is a notification sound.
        NotificationChannel prekid = new NotificationChannel("prekid", t(R.string.kanal_prekid), NotificationManager.IMPORTANCE_HIGH);
        prekid.enableVibration(true);
        prekid.setVibrationPattern(new long[]{0, 400, 200, 400});
        prekid.setSound(Uri.parse("android.resource://" + getPackageName() + "/raw/prekid"),
                new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_NOTIFICATION).build());
        m.createNotificationChannel(prekid);
        Notification n = obavestenje("stanje", t(R.string.pratim), "");
        if (Build.VERSION.SDK_INT >= 34) startForeground(STALNO, n, ServiceInfo.FOREGROUND_SERVICE_TYPE_SPECIAL_USE);
        else startForeground(STALNO, n);
        budnost = getSystemService(PowerManager.class).newWakeLock(PowerManager.PARTIAL_WAKE_LOCK, "bronxamp:nadzor");
        budnost.acquire();
    }

    @Override
    public int onStartCommand(Intent namera, int zastavice, int broj) {
        if (namera != null && LOKALNO.equals(namera.getAction())) {
            lokalna = lokalna == null ? new Dogadjaji.LokalnaProba(SystemClock.elapsedRealtime()) : null;
        }
        if (Stanje.prijavljen(this)) Uzivo.ukljuci(this, "nadzor");
        posao.removeCallbacks(provera);
        posao.post(provera);
        return START_STICKY;
    }

    private void proveri() {
        NotificationManager m = getSystemService(NotificationManager.class);
        if (Uzivo.odjavljen) {
            Stanje.odjavi(this);
            stopForeground(STOP_FOREGROUND_DETACH);
            m.notify(STALNO, gradi("upozorenja2", t(R.string.odjavljen), "").setAutoCancel(true).build());
            stopSelf();
            return;
        }
        if (!Stanje.prijavljen(this)) return;
        long sada = SystemClock.elapsedRealtime();
        List<Dogadjaji.Vrsta> nove;
        String naslov, opis = "";
        JSONObject s = Uzivo.stanje;
        long rok = Uzivo.doPocetka(s);
        if (s != Uzivo.stanje) return;
        boolean simulacija = s != null && s.optBoolean("test") && s.has("testStream") && !s.optBoolean("kraj");
        if (simulacija != probniStrim) {
            dogadjaji.kraj();
            prikaziDo = 0;
            probniStrim = simulacija;
        }
        Muzika.tikni(this, s == null ? 0 : s.optLong("startAt"), rok);
        if (rok != Dogadjaji.NEMA_TERMINA) {
            Stanje.noviJezik(this, s);
            boolean svez = Uzivo.svez();
            nove = dogadjaji.ceka(s.optLong("startAt"), rok, svez);
            naslov = t(rok <= -5_000 ? R.string.nije_krenuo : !svez && rok <= 35_000 ?
                    (Uzivo.spojen ? R.string.ne_javlja : R.string.nema_servera) : R.string.ceka_pocetak);
            opis = Stanje.tekst(s, "sledeceU");
        } else if (Uzivo.svez() && s != null) {
            JSONObject player = s.optJSONObject("player");
            poslednjiPut = new SimpleDateFormat("HH:mm", Locale.ROOT).format(new Date());
            poslednjaPesma = Stanje.tekst(player, "title");
            Stanje.noviJezik(this, s);
            boolean stariCeka = !s.has("sentAtMs") && "stopped".equals(Stanje.tekst(player, "status"))
                    && Dogadjaji.doZadatog(Stanje.tekst(s, "zadato")) >= 0;
            nove = dogadjaji.odgovor(sada, s.optBoolean("dan") && !stariCeka, s.optBoolean("etar"),
                    s.optBoolean("bezMuzike") ? "off" : s.optString("stream", ""));
            naslov = poslednjaPesma.isEmpty() ? t(R.string.pratim) : poslednjaPesma;
            opis = Stanje.tekst(player, "artist");
            if (simulacija) {
                naslov = t(s.optBoolean("etar") ? R.string.u_etru : R.string.pukla_kratko);
                opis = "";
            }
        } else if (Uzivo.zavrsen()) {
            nove = dogadjaji.kraj();
            naslov = t(R.string.ne_emituje_kratko);
            opis = t(R.string.stize_s_programom);
        } else {
            nove = dogadjaji.cutanje(sada);
            naslov = t(Uzivo.spojen ? R.string.ne_javlja : R.string.nema_servera);
        }
        Dogadjaji.Vrsta dogadjaj = dogadjaji.izaberi(nove);
        boolean proba = s != null && s.optBoolean("test");
        boolean stvarniProblem = dogadjaj != null || proba || !Uzivo.svez() || rok != Dogadjaji.NEMA_TERMINA
                || s == null || !s.optBoolean("etar") || dogadjaji.prekidStrima();
        if (lokalna != null && lokalna.zavrsena(sada, stvarniProblem)) lokalna = null;
        if (lokalna == null && lokalniPrikaz) {
            prikaziDo = 0;
            lokalniPrikaz = false;
        }
        if (lokalna != null) {
            lokalniPrikaz = true;
            proba = true;
            dogadjaj = lokalna.korak(sada);
            naslov = t(lokalna.prekid(sada) ? R.string.pukla_kratko : R.string.u_etru);
            opis = t(R.string.samo_telefon);
        }
        if (dogadjaj != null) {
            // One update per tick. Keep the spoken alert audible before returning to quiet status.
            javi(m, dogadjaj, proba);
            prikaziDo = sada + PRIKAZ;
            stalno = "";
            return;
        }
        if (sada < prikaziDo) return;
        if (dogadjaji.prekidStrima()) {
            naslov = t(R.string.pukla);
            opis = t(R.string.uzrok_pukla);
        }
        if (proba) naslov = t(R.string.proba_nadzora) + " · " + naslov;
        String kljuc = naslov + "\n" + opis;
        if (!kljuc.equals(stalno)) {
            stalno = kljuc;
            m.notify(STALNO, obavestenje("stanje", naslov, opis));
        }
    }

    private void javi(NotificationManager m, Dogadjaji.Vrsta v, boolean proba) {
        String naslov, opis = "";
        String sad = new SimpleDateFormat("HH:mm", Locale.ROOT).format(new Date());
        boolean dobro = false;
        switch (v) {
            case NE_JAVLJA:
                naslov = t(Uzivo.spojen ? R.string.ne_javlja : R.string.nema_servera);
                if (!Uzivo.spojen) opis = t(R.string.uzrok_server);
                else {
                    opis = t(R.string.proveri_studio);
                    if (!poslednjiPut.isEmpty()) opis += " " + t(R.string.poslednji_put, poslednjiPut, poslednjaPesma);
                }
                break;
            case JAVLJA_SE: dobro = true; naslov = t(R.string.javlja_se); opis = t(R.string.uzrok_javlja, sad); break;
            case PUKLA: naslov = t(R.string.pukla); opis = t(R.string.uzrok_pukla); break;
            case VRATILA: dobro = true; naslov = t(R.string.vratila); opis = t(R.string.uzrok_vratila, sad); break;
            case MINUT: dobro = true; naslov = t(R.string.minut); opis = t(R.string.priprema); break;
            case NIJE_KRENUO: naslov = t(R.string.nije_krenuo); opis = t(Uzivo.spojen ? R.string.uzrok_nije_krenuo : R.string.uzrok_server); break;
            default:
                dobro = true;
                naslov = t(R.string.krenuo);
                if (!poslednjaPesma.isEmpty()) opis = t(R.string.uzrok_svira, poslednjaPesma);
                break;
        }
        if (proba) naslov = t(R.string.proba_nadzora) + " · " + naslov;
        if (lokalniPrikaz) opis = t(R.string.samo_telefon);
        // The whole cause shows when the notification is pulled open.
        // Not when it is this phone that lost the server: then nobody knows whether the radio is silent.
        boolean prekid = v == Dogadjaji.Vrsta.PUKLA || v == Dogadjaji.Vrsta.NE_JAVLJA && Uzivo.spojen;
        m.notify(STALNO, gradi(prekid ? "prekid" : "upozorenja2", naslov, opis)
                .setStyle(new Notification.BigTextStyle().bigText(opis))
                .setColor(dobro ? Crtezi.ZELENA : Crtezi.CRVENA)
                .build());
    }

    private Notification obavestenje(String kanal, String naslov, String opis) {
        return gradi(kanal, naslov, opis).build();
    }

    private Notification.Builder gradi(String kanal, String naslov, String opis) {
        PendingIntent otvori = PendingIntent.getActivity(this, 0, new Intent(this, MainActivity.class)
                .addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_SINGLE_TOP), PendingIntent.FLAG_IMMUTABLE);
        return new Notification.Builder(this, kanal)
                .setSmallIcon(R.drawable.znak)
                .setContentTitle(naslov)
                .setContentText(opis)
                .setContentIntent(otvori)
                .setOnlyAlertOnce(kanal.equals("stanje"));
    }

    @Override
    public void onDestroy() {
        lokalna = null;
        posao.removeCallbacks(provera);
        Muzika.stani();
        Uzivo.iskljuci("nadzor");
        if (budnost.isHeld()) budnost.release();
    }

    @Override
    public IBinder onBind(Intent namera) {
        return null;
    }
}
