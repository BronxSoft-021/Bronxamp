package rs.bronxsoft.bronxamp;

import android.net.Uri;
import android.util.Base64;

import java.io.ByteArrayOutputStream;
import java.io.Closeable;
import java.io.DataInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.InetSocketAddress;
import java.net.Socket;
import java.security.MessageDigest;
import java.security.SecureRandom;

import javax.net.ssl.SSLParameters;
import javax.net.ssl.SSLSocket;
import javax.net.ssl.SSLSocketFactory;

/** A WebSocket client just big enough for this: text, ping and close. Android has none of its own. */
final class Ws implements Closeable {
    private static final int GRANICA = 64 * 1024;

    private final Socket uticnica;
    private final DataInputStream ulaz;
    private final OutputStream izlaz;
    private final SecureRandom slucaj = new SecureRandom();
    /** The code the server closed with, 0 if it did not say. */
    int kodZatvaranja;

    Ws(String server, String putanja) throws Exception {
        Uri u = Uri.parse(server);
        boolean tls = "https".equals(u.getScheme());
        int port = u.getPort() > 0 ? u.getPort() : tls ? 443 : 80;
        Socket s = new Socket();
        try {
            s.connect(new InetSocketAddress(u.getHost(), port), 6000);
            // The server pings every five seconds, so a longer silence means the connection is gone.
            s.setSoTimeout(20_000);
            if (tls) {
                SSLSocket ssl = (SSLSocket) ((SSLSocketFactory) SSLSocketFactory.getDefault()).createSocket(s, u.getHost(), port, true);
                SSLParameters p = ssl.getSSLParameters();
                // Without this the certificate is checked but not that it belongs to this server.
                p.setEndpointIdentificationAlgorithm("HTTPS");
                ssl.setSSLParameters(p);
                ssl.startHandshake();
                s = ssl;
            }
            ulaz = new DataInputStream(s.getInputStream());
            izlaz = s.getOutputStream();
            byte[] nasumicno = new byte[16];
            slucaj.nextBytes(nasumicno);
            String kljuc = Base64.encodeToString(nasumicno, Base64.NO_WRAP);
            String put = (u.getEncodedPath() == null ? "" : u.getEncodedPath()) + putanja;
            izlaz.write(("GET " + put + " HTTP/1.1\r\nHost: " + u.getEncodedAuthority() + "\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
                    + "Sec-WebSocket-Key: " + kljuc + "\r\nSec-WebSocket-Version: 13\r\n\r\n").getBytes("US-ASCII"));
            izlaz.flush();
            String zaglavlje = zaglavlje(ulaz);
            String ocekivano = Base64.encodeToString(MessageDigest.getInstance("SHA-1")
                    .digest((kljuc + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11").getBytes("US-ASCII")), Base64.NO_WRAP);
            if (!zaglavlje.startsWith("HTTP/1.1 101") || !zaglavlje.contains(ocekivano)) throw new IOException("no websocket");
        } catch (Exception e) {
            s.close();
            throw e;
        }
        uticnica = s;
    }

    private static String zaglavlje(InputStream tok) throws IOException {
        StringBuilder sve = new StringBuilder();
        while (sve.length() < 8192) {
            int b = tok.read();
            if (b < 0) break;
            sve.append((char) b);
            if (b == '\n' && sve.toString().endsWith("\r\n\r\n")) return sve.toString();
        }
        throw new IOException("bad answer");
    }

    void posalji(String tekst) throws IOException {
        okvir(1, tekst.getBytes("UTF-8"));
    }

    private synchronized void okvir(int vrsta, byte[] sadrzaj) throws IOException {
        ByteArrayOutputStream o = new ByteArrayOutputStream();
        o.write(0x80 | vrsta);
        if (sadrzaj.length < 126) o.write(0x80 | sadrzaj.length);
        else {
            o.write(0x80 | 126);
            o.write(sadrzaj.length >> 8);
            o.write(sadrzaj.length);
        }
        byte[] maska = new byte[4];
        slucaj.nextBytes(maska);
        o.write(maska);
        for (int i = 0; i < sadrzaj.length; i++) o.write(sadrzaj[i] ^ maska[i & 3]);
        izlaz.write(o.toByteArray());
        izlaz.flush();
    }

    /** The next text message; null once the server closes. */
    String primi() throws IOException {
        ByteArrayOutputStream poruka = new ByteArrayOutputStream();
        while (true) {
            int prvi = ulaz.readUnsignedByte(), drugi = ulaz.readUnsignedByte();
            long duzina = drugi & 0x7f;
            if (duzina == 126) duzina = ulaz.readUnsignedShort();
            else if (duzina == 127) duzina = ulaz.readLong();
            if ((drugi & 0x80) != 0 || duzina < 0 || duzina + poruka.size() > GRANICA) throw new IOException("bad frame");
            byte[] deo = new byte[(int) duzina];
            ulaz.readFully(deo);
            int vrsta = prvi & 0x0f;
            if (vrsta == 8) {
                kodZatvaranja = deo.length >= 2 ? (deo[0] & 0xff) << 8 | deo[1] & 0xff : 0;
                return null;
            }
            if (vrsta == 9) okvir(10, deo);
            if (vrsta > 2) continue;
            poruka.write(deo);
            if ((prvi & 0x80) != 0) return poruka.toString("UTF-8");
        }
    }

    @Override
    public void close() {
        try {
            uticnica.close();
        } catch (IOException ignored) {
        }
    }
}
