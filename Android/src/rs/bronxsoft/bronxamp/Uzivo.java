package rs.bronxsoft.bronxamp;

import android.content.Context;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;

import org.json.JSONObject;

import java.time.Instant;
import java.util.HashSet;
import java.util.Set;
import java.util.UUID;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/** The one open connection, shared by the screen and the monitor; open while either of them wants it. */
final class Uzivo {
    interface Ishod {
        void ishod(String status, String razlog);
    }

    private static final Handler GLAVNA = new Handler(Looper.getMainLooper());
    private static final ExecutorService SLANJE = Executors.newSingleThreadExecutor();
    private static final Set<String> KORISNICI = new HashSet<>();
    private static Thread nit;
    private static volatile Ws ws;

    /** The last snapshot; replaced whole, never changed. */
    static volatile JSONObject stanje;
    static volatile boolean spojen, hostNaVezi, odjavljen;
    private static volatile long stiglo, pomak;
    private static volatile String komanda = "";

    static Ishod naIshod;
    static Runnable naPromenu;

    static synchronized void ukljuci(Context c, String ko) {
        KORISNICI.add(ko);
        if (nit != null) return;
        Context app = c.getApplicationContext();
        odjavljen = false;
        nit = new Thread(() -> radi(app), "veza");
        nit.start();
    }

    static synchronized void iskljuci(String ko) {
        KORISNICI.remove(ko);
        if (!KORISNICI.isEmpty() || nit == null) return;
        nit.interrupt();
        nit = null;
        // Closing a TLS socket writes to the network, which Android forbids on the main thread.
        Ws stara = ws;
        if (stara != null) SLANJE.execute(stara::close);
        spojen = false;
        stanje = null;
    }

    /** Milliseconds since the computer spoke, or -1 when nothing is known. */
    static long starost() {
        JSONObject s = stanje;
        if (s == null || s.optLong("ageMs", -1) < 0) return -1;
        return s.optLong("ageMs") + SystemClock.elapsedRealtime() - stiglo;
    }

    /** Fresh state from a computer that is there; only then are the numbers true and commands allowed. */
    static boolean svez() {
        long s = starost();
        return spojen && hostNaVezi && s >= 0 && s <= 20_000;
    }

    /** The computer said goodbye: the programme is over or has not started, and its silence is no fault. */
    static boolean zavrsen() {
        JSONObject s = stanje;
        return spojen && !hostNaVezi && s != null && s.optBoolean("kraj");
    }

    static synchronized long doPocetka(JSONObject s) {
        if (s == null || s != stanje) return Dogadjaji.NEMA_TERMINA;
        return Dogadjaji.doPocetka(s.optLong("startAt"), s.optLong("sentAtMs"), starost());
    }

    private static void javi() {
        GLAVNA.post(() -> {
            if (naPromenu != null) naPromenu.run();
        });
    }

    private static void radi(Context c) {
        int cekanje = 1;
        boolean obnovi = false;
        while (!Thread.currentThread().isInterrupted()) {
            try (Ws veza = new Ws(Stanje.podesavanja(c).getString("server", ""), "/api/v1/ws")) {
                if (Thread.currentThread().isInterrupted()) return;
                ws = veza;
                veza.posalji(new JSONObject().put("v", 1).put("type", "auth").put("token", Stanje.pristup(c, obnovi)).toString());
                obnovi = false;
                for (String tekst; (tekst = veza.primi()) != null; ) {
                    cekanje = 1;
                    primljeno(new JSONObject(tekst));
                }
                // 4001: the token ran out or was taken away; renewing tells which of the two it was.
                if (veza.kodZatvaranja == 4001) obnovi = true;
            } catch (Stanje.Odjavljen e) {
                odjavljen = true;
                synchronized (Uzivo.class) {
                    if (nit == Thread.currentThread()) nit = null;
                }
                spojen = false;
                javi();
                return;
            } catch (Exception ignored) {
            }
            if (Thread.currentThread().isInterrupted()) return;
            spojen = false;
            javi();
            try {
                Thread.sleep(cekanje * 1000L + (long) (Math.random() * 500));
            } catch (InterruptedException e) {
                return;
            }
            cekanje = Math.min(cekanje * 2, 30);
        }
    }

    private static void primljeno(JSONObject p) throws Exception {
        switch (p.optString("type")) {
            case "auth.ok":
                pomak = Instant.parse(iso(p.getString("serverTime"))).toEpochMilli() - System.currentTimeMillis();
                hostNaVezi = p.optBoolean("hostOnline");
                spojen = true;
                break;
            case "state.snapshot":
                synchronized (Uzivo.class) {
                    stiglo = SystemClock.elapsedRealtime();
                    hostNaVezi = p.optBoolean("hostOnline");
                    // Apply only on this phone. The server sees no simulated encoder.
                    if (p.optBoolean("test") && !p.optBoolean("kraj") && p.has("testStream")) {
                        String stream = p.optString("testStream");
                        if ("connected".equals(stream) || "lost".equals(stream))
                            p.put("stream", stream).put("etar", "connected".equals(stream));
                    }
                    stanje = p;
                }
                break;
            case "host.status":
                hostNaVezi = p.optBoolean("online");
                break;
            case "command.result":
                if (p.optString("commandId").equals(komanda)) {
                    komanda = "";
                    String status = p.optString("status"), razlog = p.optString("reason");
                    GLAVNA.post(() -> {
                        if (naIshod != null) naIshod.ishod(status, razlog);
                    });
                }
                break;
            default:
                return;
        }
        javi();
    }

    // The server writes "+00:00"; Instant of older Androids reads only "Z".
    private static String iso(String t) {
        return t.endsWith("+00:00") ? t.substring(0, t.length() - 6) + "Z" : t;
    }

    /** Sends one command for what is on the screen now; it is never sent again by itself. */
    static void komanda(String akcija) {
        JSONObject s = stanje;
        Ws veza = ws;
        if (s == null || veza == null) return;
        komanda = UUID.randomUUID().toString();
        String id = komanda;
        SLANJE.execute(() -> {
            try {
                JSONObject player = s.getJSONObject("player");
                veza.posalji(new JSONObject().put("v", 1).put("type", "command.request").put("commandId", id).put("action", akcija)
                        .put("args", new JSONObject()).put("hostSessionId", s.optString("hostSessionId"))
                        .put("expectedControlRevision", s.optLong("controlRevision"))
                        .put("expectedPlaybackId", player.optString("playbackId"))
                        .put("issuedAt", Instant.ofEpochMilli(System.currentTimeMillis() + pomak).toString()).toString());
            } catch (Exception e) {
                veza.close();
            }
        });
    }
}
