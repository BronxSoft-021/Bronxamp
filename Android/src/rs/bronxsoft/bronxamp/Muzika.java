package rs.bronxsoft.bronxamp;

import android.content.Context;
import android.content.res.AssetFileDescriptor;
import android.media.AudioAttributes;
import android.media.MediaPlayer;
import android.os.SystemClock;

/**
 * The music of the countdown. Its last big strike lands on the start, however late the music began, and the tail
 * rings on into the programme. The track is not in the repository; without res/raw/odbrojavanje.mp3 the app is simply quiet.
 */
final class Muzika {
    /** Where the last strike of the track begins; change it together with the track. */
    private static final long UDARAC_MS = 54_040;
    private static MediaPlayer svira;
    private static long pustenoZa, cilj;

    /** Called every time the screen or the monitor looks at the countdown. */
    static void tikni(Context c, long start, long ostalo) {
        if (!Stanje.podesavanja(c).getBoolean("muzika", true)) {
            stani();
            return;
        }
        if (ostalo == Dogadjaji.NEMA_TERMINA) {
            // Once the programme begins it names no start any more; a cancelled day does the same, but earlier.
            if (svira == null || SystemClock.elapsedRealtime() < cilj - 2_000) stani();
            return;
        }
        if (ostalo <= 0) return;
        if (ostalo > UDARAC_MS) {
            stani();
            return;
        }
        if (start == pustenoZa) return;
        stani();
        pustenoZa = start;
        cilj = SystemClock.elapsedRealtime() + ostalo;
        int pesma = c.getResources().getIdentifier("odbrojavanje", "raw", c.getPackageName());
        if (pesma == 0) return;
        MediaPlayer p = new MediaPlayer();
        try (AssetFileDescriptor f = c.getResources().openRawResourceFd(pesma)) {
            // A notification sound, so a phone on silent stays silent.
            p.setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_NOTIFICATION_EVENT)
                    .setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build());
            p.setDataSource(f.getFileDescriptor(), f.getStartOffset(), f.getLength());
            p.prepare();
            long preskoci = UDARAC_MS - ostalo;
            if (preskoci > 50) p.seekTo(preskoci, MediaPlayer.SEEK_CLOSEST);
            p.setOnCompletionListener(kraj -> {
                kraj.release();
                if (svira == kraj) svira = null;
            });
            p.start();
            svira = p;
        } catch (Exception e) {
            p.release();
        }
    }

    static boolean cuje() {
        return svira != null;
    }

    static void stani() {
        pustenoZa = 0;
        if (svira == null) return;
        svira.release();
        svira = null;
    }
}
