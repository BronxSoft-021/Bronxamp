package rs.bronxsoft.bronxamp;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.app.AlertDialog;
import android.app.NotificationManager;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.media.AudioManager;
import android.media.ToneGenerator;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.PowerManager;
import android.os.SystemClock;
import android.provider.Settings;
import android.text.InputType;
import android.text.TextUtils;
import android.view.Gravity;
import android.view.View;
import android.view.WindowInsets;
import android.widget.Button;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.Switch;
import android.widget.TextView;
import android.widget.Toast;

import org.json.JSONArray;
import org.json.JSONObject;

import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/** Signing in, and the screen: green while all is well on air, red and blinking when something is wrong. */
public final class MainActivity extends Activity {
    private static final int BELO = 0xfff2f4f8, TAMNO = 0xff0e1017;

    private final Handler ekran = new Handler(Looper.getMainLooper());
    private final ExecutorService mreza = Executors.newSingleThreadExecutor();
    private ScrollView okvir;
    private LinearLayout unos, prikaz, kartica, dugmad;
    private EditText server, email, lozinka;
    private Button prijavi, lokalnaProba;
    private TextView stanje, naslov, izvodjac, opisKomandi;
    private final TextView[][] redovi = new TextView[3][2];
    private final LinearLayout[] redKutije = new LinearLayout[3];
    private Crtezi.Ploca ploca;
    private Crtezi.Spektar spektar;
    private Button pusti, pauza, stop;
    private Switch obavestenja;
    private Switch zvuci, muzika;
    private ToneGenerator ton;
    private long poslednjiBip;
    private View rub;
    private boolean vidljiv, problem, trep, ceka;
    private long problemOd;
    private String poslednjaVeza = "";

    private final Runnable krug = new Runnable() {
        @Override
        public void run() {
            trep = SystemClock.elapsedRealtime() / 500 % 2 == 0;
            osvezi();
            // Often enough that the last ten seconds do not skip a number.
            ekran.postDelayed(this, 200);
        }
    };

    private final Runnable bezOdgovora = () -> ishod("unknown", "");

    // Before the activity exists its own preferences cannot be read, so the wrapped context comes from the base one.
    @Override
    protected void attachBaseContext(Context osnova) {
        super.attachBaseContext(Stanje.preveden(osnova));
    }

    @Override
    protected void onCreate(Bundle sacuvano) {
        super.onCreate(sacuvano);
        LinearLayout sve = kolona();
        sve.setPadding(dp(22), dp(20), dp(22), dp(20));

        unos = kolona();
        Crtezi.Spektar znak = new Crtezi.Spektar(this);
        unos.addView(znak, mere(-1, dp(34), dp(36)));
        znak.radi = true;
        TextView ime = tekst(30, BELO, "Bronxamp");
        ime.setTypeface(Typeface.DEFAULT_BOLD);
        unos.addView(ime, mere(-1, -2, dp(10)));
        unos.addView(tekst(13, Crtezi.SIVA, "UnderGRAND radio"), mere(-1, -2, 0));
        unos.addView(server = polje(R.string.server, InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_URI), mere(-1, -2, dp(28)));
        unos.addView(email = polje(R.string.email, InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_EMAIL_ADDRESS), mere(-1, -2, dp(12)));
        unos.addView(lozinka = polje(R.string.lozinka, InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_PASSWORD), mere(-1, -2, dp(12)));
        prijavi = dugme(getString(R.string.prijavi), Crtezi.ZELENA, 0xff04230f, v -> prijaviSe());
        unos.addView(prijavi, mere(-1, dp(52), dp(16)));

        prikaz = kolona();
        stanje = tekst(16, BELO, "");
        stanje.setTypeface(Typeface.DEFAULT_BOLD);
        stanje.setPadding(0, dp(12), 0, dp(12));
        prikaz.addView(stanje, mere(-1, -2, 0));
        prikaz.addView(ploca = new Crtezi.Ploca(this), mere(-1, dp(260), dp(10)));
        naslov = tekst(21, BELO, "");
        naslov.setTypeface(Typeface.DEFAULT_BOLD);
        naslov.setMaxLines(2);
        naslov.setEllipsize(TextUtils.TruncateAt.END);
        prikaz.addView(naslov, mere(-1, -2, dp(12)));
        prikaz.addView(izvodjac = tekst(14, Crtezi.SIVA, ""), mere(-1, -2, dp(2)));
        prikaz.addView(spektar = new Crtezi.Spektar(this), mere(-1, dp(34), dp(12)));
        kartica = kolona();
        kartica.setPadding(dp(16), dp(6), dp(16), dp(6));
        kartica.setBackground(oblik(0x0dffffff, 18, 0x14ffffff));
        for (int i = 0; i < 3; i++) {
            LinearLayout red = redKutije[i] = new LinearLayout(this);
            red.setPadding(0, dp(8), 0, dp(8));
            redovi[i][0] = tekst(13, Crtezi.SIVA, "");
            redovi[i][1] = tekst(15, BELO, "");
            redovi[i][1].setGravity(Gravity.END);
            redovi[i][1].setSingleLine(true);
            redovi[i][1].setEllipsize(TextUtils.TruncateAt.END);
            red.addView(redovi[i][0], new LinearLayout.LayoutParams(-2, -2));
            LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(0, -2, 1);
            p.leftMargin = dp(12);
            red.addView(redovi[i][1], p);
            kartica.addView(red, mere(-1, -2, 0));
        }
        prikaz.addView(kartica, mere(-1, -2, dp(14)));
        dugmad = new LinearLayout(this);
        dugmad.setGravity(Gravity.CENTER);
        dugmad.addView(pusti = okruglo("▶", R.string.pusti, v -> posalji("PLAY")));
        dugmad.addView(pauza = okruglo("❚❚", R.string.pauziraj, v -> potvrdi("PAUSE", R.string.potvrda_pauza)));
        dugmad.addView(stop = okruglo("■", R.string.zaustavi, v -> potvrdi("STOP",
                Uzivo.stanje != null && Uzivo.stanje.optBoolean("dan") ? R.string.potvrda_stop_dan : R.string.potvrda_stop)));
        prikaz.addView(dugmad, mere(-1, -2, dp(14)));
        prikaz.addView(opisKomandi = tekst(12, Crtezi.SIVA, ""), mere(-1, -2, dp(6)));
        obavestenja = new Switch(this);
        obavestenja.setText(R.string.obavestenja);
        obavestenja.setTextColor(BELO);
        obavestenja.setTextSize(16);
        obavestenja.setPadding(0, dp(18), 0, dp(10));
        obavestenja.setChecked(Stanje.podesavanja(this).getBoolean("upozori", true));
        obavestenja.setOnCheckedChangeListener((v, ukljuceno) -> postaviObavestenja(ukljuceno));
        prikaz.addView(obavestenja, mere(-1, -2, 0));
        zvuci = new Switch(this);
        zvuci.setText(R.string.bip);
        zvuci.setTextColor(BELO);
        zvuci.setChecked(Stanje.podesavanja(this).getBoolean("bip", false));
        zvuci.setOnCheckedChangeListener((v, da) -> Stanje.podesavanja(this).edit().putBoolean("bip", da).apply());
        prikaz.addView(zvuci, mere(-1, -2, 0));
        muzika = new Switch(this);
        muzika.setText(R.string.muzika);
        muzika.setTextColor(BELO);
        muzika.setChecked(Stanje.podesavanja(this).getBoolean("muzika", true));
        muzika.setOnCheckedChangeListener((v, da) -> {
            Stanje.podesavanja(this).edit().putBoolean("muzika", da).apply();
            if (!da) Muzika.stani();
        });
        prikaz.addView(muzika, mere(-1, -2, 0));
        lokalnaProba = dugme(getString(R.string.lokalna_proba), 0x22ffffff, BELO, v -> {
            if (!getSystemService(NotificationManager.class).areNotificationsEnabled()) {
                poruka(R.string.nema_dozvole);
                return;
            }
            startForegroundService(new Intent(this, Nadzor.class).setAction(Nadzor.LOKALNO));
        });
        prikaz.addView(lokalnaProba, mere(-1, -2, 8));
        TextView odjava = tekst(14, Crtezi.SIVA, getString(R.string.odjavi));
        odjava.setPadding(0, dp(12), 0, dp(12));
        odjava.setOnClickListener(v -> {
            stopService(new Intent(this, Nadzor.class));
            Muzika.stani();
            Uzivo.iskljuci("nadzor");
            Stanje.odjavi(this);
            pokaziUnos(true);
            Uzivo.iskljuci("ekran");
        });
        prikaz.addView(odjava, mere(-1, -2, 0));

        sve.addView(unos, mere(-1, -2, 0));
        sve.addView(prikaz, mere(-1, -2, 0));
        TextView verzija = tekst(12, Crtezi.SIVA, getString(R.string.verzija, verzija()));
        verzija.setPadding(0, dp(16), 0, dp(8));
        verzija.setOnClickListener(v -> new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert).setTitle(R.string.sta_je_novo)
                .setMessage(R.string.novosti).setPositiveButton(android.R.string.ok, null).show());
        sve.addView(verzija, mere(-1, -2, 0));
        okvir = new ScrollView(this);
        okvir.setFitsSystemWindows(true);
        okvir.addView(sve);
        FrameLayout koren = new FrameLayout(this);
        koren.addView(okvir);
        koren.addView(rub = new View(this));
        // Without this the frame's lower edge hides behind the phone's navigation bar.
        koren.setOnApplyWindowInsetsListener((v, rubovi) -> {
            FrameLayout.LayoutParams p = (FrameLayout.LayoutParams) rub.getLayoutParams();
            if (Build.VERSION.SDK_INT >= 30) {
                android.graphics.Insets i = rubovi.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout());
                p.setMargins(i.left, i.top, i.right, i.bottom);
            } else {
                stariRubovi(p, rubovi);
            }
            rub.setLayoutParams(p);
            return v.onApplyWindowInsets(rubovi);
        });
        setContentView(koren);
        pokaziUnos(!Stanje.prijavljen(this));
        if (obavestenja.isChecked() && Stanje.prijavljen(this)) postaviObavestenja(true);
    }

    @SuppressWarnings("deprecation") // Android 8–10 have no getInsets(type).
    private static void stariRubovi(FrameLayout.LayoutParams p, WindowInsets i) {
        p.setMargins(i.getSystemWindowInsetLeft(), 0, i.getSystemWindowInsetRight(), i.getSystemWindowInsetBottom());
    }

    private String verzija() {
        try {
            return getPackageManager().getPackageInfo(getPackageName(), 0).versionName;
        } catch (PackageManager.NameNotFoundException e) {
            return "?";
        }
    }

    @Override
    protected void onResume() {
        super.onResume();
        vidljiv = true;
        Uzivo.naPromenu = this::osvezi;
        Uzivo.naIshod = this::ishod;
        // Signed out by the monitor while this screen was away.
        if (!Stanje.prijavljen(this) && prikaz.getVisibility() == View.VISIBLE) pokaziUnos(true);
        if (Stanje.prijavljen(this)) Uzivo.ukljuci(this, "ekran");
        ekran.post(krug);
    }

    @Override
    protected void onPause() {
        if (ton != null) {
            ton.release();
            ton = null;
        }
        vidljiv = false;
        Uzivo.naPromenu = null;
        Uzivo.naIshod = null;
        Uzivo.iskljuci("ekran");
        ekran.removeCallbacks(krug);
        ekran.removeCallbacks(bezOdgovora);
        ceka = false;
        // With notifications on, the monitor keeps watching the countdown and the music plays on.
        if (!obavestenja.isChecked()) Muzika.stani();
        super.onPause();
    }

    @Override
    protected void onDestroy() {
        mreza.shutdownNow();
        super.onDestroy();
    }

    private void pokaziUnos(boolean da) {
        unos.setVisibility(da ? View.VISIBLE : View.GONE);
        prikaz.setVisibility(da ? View.GONE : View.VISIBLE);
        if (!da) return;
        pozadina(0xff171b26);
        rub.setBackground(null);
        server.setText(Stanje.podesavanja(this).getString("server", ""));
        email.setText(Stanje.podesavanja(this).getString("email", ""));
        lozinka.setText("");
    }

    private void prijaviSe() {
        String adresa = Stanje.server(server.getText().toString());
        String kor = email.getText().toString().trim().toLowerCase(Locale.ROOT), loz = lozinka.getText().toString();
        if (adresa == null || kor.isEmpty() || loz.isEmpty()) {
            poruka(R.string.popuni);
            return;
        }
        prijavi.setEnabled(false);
        mreza.execute(() -> {
            int kod = 0;
            try {
                kod = Stanje.prijavi(this, adresa, kor, loz, Build.MANUFACTURER + " " + Build.MODEL);
            } catch (Exception ignored) {
            }
            int odgovor = kod;
            ekran.post(() -> {
                prijavi.setEnabled(true);
                if (odgovor == 200) {
                    problemOd = 0;
                    pokaziUnos(false);
                    Uzivo.odjavljen = false;
                    Uzivo.ukljuci(this, "ekran");
                    if (obavestenja.isChecked()) postaviObavestenja(true);
                } else {
                    poruka(odgovor == 401 ? R.string.pogresna : odgovor == 429 ? R.string.previse : R.string.server_cuti);
                }
            });
        });
    }

    private void osvezi() {
        if (!vidljiv || prikaz.getVisibility() != View.VISIBLE) return;
        if (Uzivo.odjavljen) {
            stopService(new Intent(this, Nadzor.class));
            Uzivo.iskljuci("ekran");
            Stanje.odjavi(this);
            pokaziUnos(true);
            poruka(R.string.odjavljen);
            return;
        }
        JSONObject s = Uzivo.stanje;
        if (s != null && s.has("jezik") && Stanje.noviJezik(this, s)) {
            recreate();
            return;
        }
        JSONObject player = s == null ? null : s.optJSONObject("player");
        boolean aktivna = Nadzor.lokalna != null;
        lokalnaProba.setVisibility(aktivna || (obavestenja.isChecked() && s != null && Uzivo.svez()
                && s.optBoolean("etar") && !s.optBoolean("test") && s.optLong("startAt") <= 0) ? View.VISIBLE : View.GONE);
        lokalnaProba.setText(aktivna ? R.string.prekini_probu : R.string.lokalna_proba);
        boolean svez = s != null && Uzivo.svez(), etar = svez && s.optBoolean("etar"), puklo = svez && "lost".equals(s.optString("stream"));
        // The first moments of a new connection are not a problem yet.
        long sada = SystemClock.elapsedRealtime();
        long rok = Uzivo.doPocetka(s);
        boolean zakazan = rok != Dogadjaji.NEMA_TERMINA;
        boolean kasni = zakazan && rok <= -5_000;
        boolean zavrsen = !zakazan && Uzivo.zavrsen();
        boolean lose = zakazan ? kasni || (!svez && rok <= 35_000) : !zavrsen && (!svez || puklo);
        if (!lose) problemOd = 0;
        else if (problemOd == 0) problemOd = sada;
        problem = lose && (zakazan || puklo || sada - problemOd > 3000);
        boolean cekam = lose && !problem;

        // A day that waits for its start: nothing plays yet, and the program says in how long it will.
        String zadato = svez || zakazan ? Stanje.tekst(s, "zadato") : "";
        long doPocetka = zakazan ? Math.max(0, rok) : -1;
        if (!zakazan && svez && !problem && !s.has("sentAtMs") && s.optBoolean("dan") && "stopped".equals(Stanje.tekst(player, "status"))) {
            doPocetka = Dogadjaji.doZadatog(zadato);
            if (doPocetka >= 0) doPocetka = Math.max(0, doPocetka - Uzivo.starost());
        }
        long sekundi = (doPocetka + 999) / 1000;
        boolean odbrojava = doPocetka >= 0, uskoro = odbrojava && sekundi <= 60;

        int lice = problem || uskoro && sekundi <= 3 ? Crtezi.CRVENA : uskoro && sekundi <= 5 ? 0xffff7d28
                : odbrojava ? Crtezi.ZUTA : etar ? Crtezi.ZELENA : Crtezi.SIVA;
        Muzika.tikni(this, zakazan ? s.optLong("startAt") : 0, rok);
        if (!problem && uskoro && sekundi > 0 && sekundi <= 5 && zvuci.isChecked() && !Muzika.cuje()) {
            if (sekundi != poslednjiBip) {
                poslednjiBip = sekundi;
                try {
                    if (ton == null) ton = new ToneGenerator(AudioManager.STREAM_NOTIFICATION, 65);
                    ton.startTone(ToneGenerator.TONE_PROP_BEEP, 100);
                } catch (RuntimeException ignored) { /* A busy audio device must not stop the countdown. */ }
            }
        } else poslednjiBip = 0;
        stanje.setText(problem ? R.string.problem : zavrsen ? R.string.ne_emituje : cekam ? R.string.povezujem : odbrojava ? R.string.ceka_pocetak
                : etar ? R.string.u_etru : R.string.nije_u_etru);
        if (svez && s.optBoolean("test") && s.has("testStream")) stanje.setText(R.string.proba_nadzora);
        stanje.setTextColor(uskoro && trep || etar && !odbrojava && !problem ? TAMNO : BELO);
        stanje.setBackground(oblik(problem ? trep ? Crtezi.CRVENA : 0xff5c1a1a : odbrojava ? uskoro && trep ? lice : 0xff5c4310
                : etar ? Crtezi.ZELENA : 0xff333846, 30, 0));
        pozadina(problem ? 0xff461317 : odbrojava ? 0xff33270f : etar ? 0xff0f3326 : 0xff171b26);
        GradientDrawable ivica = null;
        if ((problem || uskoro) && trep) {
            ivica = new GradientDrawable();
            ivica.setStroke(dp(5), lice);
        }
        rub.setBackground(ivica);

        spektar.radi = etar && !problem && !odbrojava;
        spektar.setVisibility(problem || odbrojava ? View.GONE : View.VISIBLE);
        spektar.invalidate();

        if (svez) poslednjaVeza = new SimpleDateFormat("HH:mm:ss", Locale.ROOT).format(new Date());
        long trajanje = player == null ? 0 : player.optLong("durationMs"), mesto = player == null ? 0 : player.optLong("positionMs");
        if (svez && player != null && "playing".equals(player.optString("status"))) mesto = Math.min(trajanje, mesto + Uzivo.starost());
        if (problem) {
            ploca.postavi(1, Crtezi.CRVENA, sat((sada - problemOd) / 1000), getString(R.string.traje_problem), false, false);
            naslov.setText(kasni ? R.string.nije_krenuo : puklo ? R.string.pukla_kratko : Uzivo.spojen ? R.string.ne_javlja : R.string.nema_servera);
            izvodjac.setText(puklo ? R.string.vraca_se : Uzivo.spojen ? R.string.proveri_studio : R.string.proveri_internet);
            red(0, puklo ? R.string.svira_u_studiju : R.string.poslednja_pesma, Stanje.tekst(player, "title"));
            red(1, R.string.poslednja_veza, poslednjaVeza);
            red(2, 0, "");
        } else if (odbrojava) {
            ploca.postavi(uskoro ? sekundi / 60f : 1, lice, sekundi <= 10 && sekundi > 0 ? String.valueOf(sekundi) : sat(sekundi),
                    getString(R.string.do_pocetka), false, false);
            naslov.setText(Dogadjaji.bezVremena(zadato));
            izvodjac.setText(Stanje.tekst(s, "sledeceU"));
            JSONObject prva = s.optJSONObject("next");
            red(0, R.string.segment, "");
            red(1, R.string.sledi, Stanje.tekst(prva, "title"));
            red(2, R.string.zadato, "");
        } else {
            ploca.postavi(trajanje > 0 && svez ? (float) mesto / trajanje : 0, lice,
                    zavrsen ? "z z z" : svez && trajanje > 0 ? sat((trajanje - mesto) / 1000) : "--:--",
                    zavrsen ? "" : getString(R.string.do_kraja), spektar.radi && player != null && "playing".equals(player.optString("status")), zavrsen);
            naslov.setText(svez ? Stanje.tekst(player, "title") : zavrsen ? getString(R.string.radio_odmara) : "");
            izvodjac.setText(svez ? Stanje.tekst(player, "artist") : zavrsen ? getString(R.string.stize_s_programom) : "");
            red(0, R.string.segment, svez ? Stanje.tekst(s, "segment") : "");
            JSONObject sledeca = svez ? s.optJSONObject("next") : null;
            red(1, R.string.sledi, Stanje.tekst(sledeca, "title"));
            red(2, R.string.zadato, svez ? Stanje.tekst(s, "zadato") : "");
        }
        kartica.setVisibility(redKutije[0].getVisibility() + redKutije[1].getVisibility() + redKutije[2].getVisibility() == 3 * View.GONE ? View.GONE : View.VISIBLE);

        String uloga = Stanje.podesavanja(this).getString("uloga", "");
        boolean smeKomande = (uloga.equals("admin") || uloga.equals("editor")) && s != null && s.optBoolean("remoteEnabled");
        dugmad.setVisibility(smeKomande ? View.VISIBLE : View.GONE);
        JSONArray dozvoljene = s == null ? null : s.optJSONArray("allowedActions");
        omoguci(pusti, svez && !ceka && sadrzi(dozvoljene, "PLAY"));
        omoguci(pauza, svez && !ceka && sadrzi(dozvoljene, "PAUSE"));
        omoguci(stop, svez && !ceka && sadrzi(dozvoljene, "STOP"));
        opisKomandi.setText(ceka ? getString(R.string.saljem) : smeKomande ? "" : getString(R.string.samo_gledanje));
    }

    private void red(int i, int natpis, String vrednost) {
        redKutije[i].setVisibility(vrednost.isEmpty() ? View.GONE : View.VISIBLE);
        if (natpis != 0) redovi[i][0].setText(natpis);
        redovi[i][1].setText(vrednost);
    }

    private static boolean sadrzi(JSONArray a, String s) {
        if (a != null)
            for (int i = 0; i < a.length(); i++) if (s.equals(a.optString(i))) return true;
        return false;
    }

    private static void omoguci(View v, boolean da) {
        v.setEnabled(da);
        v.setAlpha(da ? 1 : 0.35f);
    }

    private void potvrdi(String akcija, int pitanje) {
        new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                .setMessage(pitanje)
                .setNegativeButton(R.string.ne, null)
                .setPositiveButton(R.string.da, (d, k) -> posalji(akcija))
                .show();
    }

    private void posalji(String akcija) {
        if (!Uzivo.svez()) return;
        ceka = true;
        Uzivo.komanda(akcija);
        ekran.postDelayed(bezOdgovora, 12_000);
        osvezi();
    }

    private void ishod(String status, String razlog) {
        if (!ceka) return;
        ceka = false;
        ekran.removeCallbacks(bezOdgovora);
        if (!status.equals("succeeded"))
            poruka(status.equals("unknown") ? R.string.nepotvrdjen : razlog.equals("STALE_STATE") ? R.string.promenilo_se
                    : status.equals("expired") || razlog.equals("EXPIRED") ? R.string.zakasnela : R.string.odbijena);
        osvezi();
    }

    private static String sat(long s) {
        s = Math.max(0, s);
        return s >= 3600 ? String.format(Locale.ROOT, "%d:%02d:%02d", s / 3600, s / 60 % 60, s % 60)
                : String.format(Locale.ROOT, "%02d:%02d", s / 60, s % 60);
    }

    private void poruka(int tekst) {
        Toast.makeText(this, tekst, Toast.LENGTH_LONG).show();
    }

    private void pozadina(int gore) {
        okvir.setBackground(new GradientDrawable(GradientDrawable.Orientation.TOP_BOTTOM, new int[]{gore, TAMNO, TAMNO}));
    }

    private GradientDrawable oblik(int boja, int zaobljenje, int ivica) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(boja);
        g.setCornerRadius(dp(zaobljenje));
        if (ivica != 0) g.setStroke(dp(1), ivica);
        return g;
    }

    private LinearLayout.LayoutParams mere(int sirina, int visina, int gore) {
        LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(sirina, visina);
        p.topMargin = gore;
        return p;
    }

    private EditText polje(int natpis, int vrsta) {
        EditText p = new EditText(this);
        p.setHint(natpis);
        p.setInputType(vrsta);
        p.setTextColor(BELO);
        p.setHintTextColor(Crtezi.SIVA);
        p.setPadding(dp(16), dp(14), dp(16), dp(14));
        p.setBackground(oblik(0x0dffffff, 16, 0x1affffff));
        return p;
    }

    private Button dugme(String tekst, int boja, int slova, View.OnClickListener klik) {
        Button d = new Button(this);
        d.setText(tekst);
        d.setAllCaps(false);
        d.setTextSize(16);
        d.setTextColor(slova);
        d.setBackground(oblik(boja, 26, 0));
        d.setOnClickListener(klik);
        return d;
    }

    private Button okruglo(String znak, int opis, View.OnClickListener klik) {
        Button d = dugme(znak, 0x12ffffff, BELO, klik);
        d.setBackground(oblik(0x12ffffff, 30, 0x1fffffff));
        d.setContentDescription(getString(opis));
        d.setPadding(0, 0, 0, 0);
        LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(dp(58), dp(58));
        p.setMargins(dp(10), 0, dp(10), 0);
        d.setLayoutParams(p);
        return d;
    }

    // The exemption from battery saving is what keeps the connection open with the screen off.
    @SuppressLint("BatteryLife")
    private void postaviObavestenja(boolean ukljuceno) {
        Stanje.podesavanja(this).edit().putBoolean("upozori", ukljuceno).apply();
        if (!ukljuceno) {
            stopService(new Intent(this, Nadzor.class));
            return;
        }
        if (Build.VERSION.SDK_INT >= 33 && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED)
            requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS}, 1);
        else
            pokreniNadzor();
    }

    @Override
    public void onRequestPermissionsResult(int zahtev, String[] dozvole, int[] odgovori) {
        if (getSystemService(NotificationManager.class).areNotificationsEnabled()) pokreniNadzor();
        else {
            obavestenja.setChecked(false);
            poruka(R.string.nema_dozvole);
        }
    }

    @SuppressLint("BatteryLife")
    private void pokreniNadzor() {
        startForegroundService(new Intent(this, Nadzor.class));
        if (!getSystemService(PowerManager.class).isIgnoringBatteryOptimizations(getPackageName()))
            startActivity(new Intent(Settings.ACTION_REQUEST_IGNORE_BATTERY_OPTIMIZATIONS, Uri.parse("package:" + getPackageName())));
    }

    private LinearLayout kolona() {
        LinearLayout k = new LinearLayout(this);
        k.setOrientation(LinearLayout.VERTICAL);
        k.setGravity(Gravity.CENTER_HORIZONTAL);
        return k;
    }

    private TextView tekst(int velicina, int boja, String sadrzaj) {
        TextView t = new TextView(this);
        t.setTextSize(velicina);
        t.setTextColor(boja);
        t.setText(sadrzaj);
        t.setGravity(Gravity.CENTER);
        return t;
    }

    private int dp(int v) {
        return Math.round(v * getResources().getDisplayMetrics().density);
    }
}
