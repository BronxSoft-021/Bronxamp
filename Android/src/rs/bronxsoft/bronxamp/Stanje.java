package rs.bronxsoft.bronxamp;

import android.content.Context;
import android.content.SharedPreferences;
import android.content.res.Configuration;
import android.net.Uri;
import android.os.SystemClock;

import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.util.Locale;

/** Settings, and signing in to the server. Only the tokens are kept, never the password. */
final class Stanje {
    static SharedPreferences podesavanja(Context c) {
        return c.getSharedPreferences("bronxamp", Context.MODE_PRIVATE);
    }

    /** The app speaks the language chosen in the program, not the phone's: Serbian until it says otherwise. */
    static Context preveden(Context c) {
        Configuration k = new Configuration(c.getResources().getConfiguration());
        k.setLocale(new Locale(podesavanja(c).getString("jezik", "sr")));
        return c.createConfigurationContext(k);
    }

    /** True when the program's language differs from the one in use; it is remembered. */
    static boolean noviJezik(Context c, JSONObject s) {
        String jezik = "en".equals(tekst(s, "jezik")) ? "en" : "sr";
        if (jezik.equals(podesavanja(c).getString("jezik", "sr"))) return false;
        podesavanja(c).edit().putString("jezik", jezik).apply();
        return true;
    }

    /** The server turned the token down: the account or this phone was removed. */
    static final class Odjavljen extends IOException {
    }

    /** "bronxamp.example.com" turned into the server's address; null when it is not one. */
    static String server(String upisano) {
        String s = upisano.trim();
        while (s.endsWith("/")) s = s.substring(0, s.length() - 1);
        if (!s.contains("://")) s = "https://" + s;
        Uri u = Uri.parse(s);
        String host = u.getHost();
        if (host == null || host.isEmpty() || u.getUserInfo() != null) return null;
        boolean proba = host.equals("10.0.2.2") || host.equals("127.0.0.1") || host.equals("localhost");
        return "https".equals(u.getScheme()) || "http".equals(u.getScheme()) && proba ? s : null;
    }

    static boolean prijavljen(Context c) {
        return !podesavanja(c).getString("obnova", "").isEmpty();
    }

    /** Returns the HTTP code, 200 when signed in. */
    static synchronized int prijavi(Context c, String server, String email, String lozinka, String uredjaj) throws Exception {
        HttpURLConnection veza = posalji(server + "/api/v1/auth/login",
                new JSONObject().put("email", email).put("password", lozinka).put("device", uredjaj), null);
        try {
            int kod = veza.getResponseCode();
            if (kod == 200) {
                podesavanja(c).edit().putString("server", server).putString("email", email).apply();
                zapamti(c, json(veza));
            }
            return kod;
        } finally {
            veza.disconnect();
        }
    }

    private static void zapamti(Context c, JSONObject z) throws Exception {
        podesavanja(c).edit()
                .putString("pristup", z.getString("accessToken"))
                .putString("obnova", z.getString("refreshToken"))
                .putString("uloga", z.getString("role"))
                // Elapsed time, so that a changed clock on the phone does not matter; a restart just renews.
                .putLong("istice", SystemClock.elapsedRealtime() + z.getLong("expiresIn") * 1000)
                .commit();
    }

    /** A valid access token, renewed when it is about to run out. One at a time: the server changes both tokens. */
    static synchronized String pristup(Context c, boolean obnovi) throws Exception {
        SharedPreferences p = podesavanja(c);
        long jos = p.getLong("istice", 0) - SystemClock.elapsedRealtime();
        if (!obnovi && jos > 60_000 && jos < 3_600_000) return p.getString("pristup", "");
        String obnova = p.getString("obnova", "");
        if (obnova.isEmpty()) throw new Odjavljen();
        HttpURLConnection veza = posalji(p.getString("server", "") + "/api/v1/auth/refresh", new JSONObject().put("refreshToken", obnova), null);
        try {
            int kod = veza.getResponseCode();
            if (kod == 401) throw new Odjavljen();
            if (kod != 200) throw new IOException("HTTP " + kod);
            zapamti(c, json(veza));
            return p.getString("pristup", "");
        } finally {
            veza.disconnect();
        }
    }

    /** Forgets the tokens here; telling the server is a courtesy, done off the main thread. */
    static void odjavi(Context c) {
        String server = podesavanja(c).getString("server", ""), pristup = podesavanja(c).getString("pristup", "");
        podesavanja(c).edit().remove("pristup").remove("obnova").remove("istice").putBoolean("obavestenja", false).apply();
        if (pristup.isEmpty()) return;
        new Thread(() -> {
            try {
                HttpURLConnection veza = posalji(server + "/api/v1/auth/logout", new JSONObject(), pristup);
                veza.getResponseCode();
                veza.disconnect();
            } catch (Exception ignored) {
            }
        }).start();
    }

    private static HttpURLConnection posalji(String url, JSONObject telo, String zeton) throws Exception {
        HttpURLConnection veza = (HttpURLConnection) new URL(url).openConnection();
        veza.setConnectTimeout(5000);
        veza.setReadTimeout(8000);
        veza.setInstanceFollowRedirects(false);
        veza.setRequestMethod("POST");
        veza.setDoOutput(true);
        veza.setRequestProperty("Content-Type", "application/json");
        if (zeton != null) veza.setRequestProperty("Authorization", "Bearer " + zeton);
        try (OutputStream tok = veza.getOutputStream()) {
            tok.write(telo.toString().getBytes("UTF-8"));
        }
        return veza;
    }

    private static JSONObject json(HttpURLConnection veza) throws Exception {
        try (InputStream tok = veza.getInputStream()) {
            ByteArrayOutputStream sve = new ByteArrayOutputStream();
            byte[] deo = new byte[2048];
            for (int n; (n = tok.read(deo)) > 0; ) {
                sve.write(deo, 0, n);
                if (sve.size() > 65536) throw new IOException("too long");
            }
            return new JSONObject(sve.toString("UTF-8"));
        }
    }

    static String tekst(JSONObject s, String ime) {
        return s == null || s.isNull(ime) ? "" : s.optString(ime, "");
    }
}
