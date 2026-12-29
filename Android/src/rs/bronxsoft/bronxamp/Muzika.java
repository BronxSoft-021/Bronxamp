package rs.bronxsoft.bronxamp;

import android.content.Context;
import android.content.res.AssetFileDescriptor;
import android.media.AudioAttributes;
import android.media.MediaPlayer;

/**
 * The music of the last minute before the programme. It is placed so that it ends at the start, however late it began.
 * The track is not in the repository; without res/raw/odbrojavanje.mp3 the app is simply quiet.
 */
final class Muzika {
    private static MediaPlayer svira;
    private static long pustenoZa;

    /** Called every time the screen or the monitor looks at the countdown. */
    static void tikni(Context c, long start, long ostalo) {
        if (ostalo == Dogadjaji.NEMA_TERMINA || ostalo <= 0 || ostalo > 60_000
                || !Stanje.podesavanja(c).getBoolean("muzika", true)) {
            // At the very start the last note may still be ringing.
            if (ostalo > 0 || ostalo <= -2_000) stani();
            return;
        }
        if (start == pustenoZa) return;
        stani();
        pustenoZa = start;
        int pesma = c.getResources().getIdentifier("odbrojavanje", "raw", c.getPackageName());
        if (pesma == 0) return;
        MediaPlayer p = new MediaPlayer();
        try (AssetFileDescriptor f = c.getResources().openRawResourceFd(pesma)) {
            // A notification sound, so a phone on silent stays silent.
            p.setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_NOTIFICATION_EVENT)
                    .setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build());
            p.setDataSource(f.getFileDescriptor(), f.getStartOffset(), f.getLength());
            p.prepare();
            int preskoci = (int) (p.getDuration() - ostalo);
            if (preskoci > 500) p.seekTo(preskoci);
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
