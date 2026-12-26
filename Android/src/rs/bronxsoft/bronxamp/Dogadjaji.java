package rs.bronxsoft.bronxamp;

import java.util.ArrayList;
import java.util.List;

/** Decides what is worth a notification. No Android in here, so it is tested on the computer. */
final class Dogadjaji {
    enum Vrsta { NE_JAVLJA, JAVLJA_SE, PUKLA, VRATILA, KRENUO }

    /** A drop shorter than this is not worth waking anybody. */
    static final long STRPLJENJE_MS = 25_000;

    /**
     * The time at the end of the program's "what is scheduled" line, as in "Start za 8:31:11" or "News in 04:05",
     * in milliseconds; -1 when the line ends with no time.
     */
    static long doZadatog(String red) {
        java.util.regex.Matcher m = VREME.matcher(red);
        if (!m.find()) return -1;
        long s = 0;
        for (String deo : m.group(1).split(":")) s = s * 60 + Long.parseLong(deo);
        return s * 1000;
    }

    /** The same line without the time and the word before it. */
    static String bezVremena(String red) {
        return VREME.matcher(red).replaceFirst("");
    }

    private static final java.util.regex.Pattern VREME = java.util.regex.Pattern.compile(" (?:za|in) (\\d{1,3}(?::\\d{2}){1,2})$");

    private boolean biloOdgovora, dan, etar, javljenoCutanje, javljenPrekid;
    private long cutiOd = -1, bezVezeOd = -1;

    /** The computer did not answer. */
    List<Vrsta> cutanje(long sada) {
        List<Vrsta> nove = new ArrayList<>();
        if (cutiOd < 0) cutiOd = sada;
        if (biloOdgovora && !javljenoCutanje && sada - cutiOd >= STRPLJENJE_MS) {
            javljenoCutanje = true;
            nove.add(Vrsta.NE_JAVLJA);
        }
        return nove;
    }

    List<Vrsta> odgovor(long sada, boolean noviDan, boolean noviEtar) {
        List<Vrsta> nove = new ArrayList<>();
        cutiOd = -1;
        if (javljenoCutanje) {
            javljenoCutanje = false;
            nove.add(Vrsta.JAVLJA_SE);
        }
        if (biloOdgovora && noviDan && !dan) nove.add(Vrsta.KRENUO);
        if (noviEtar) {
            if (javljenPrekid) nove.add(Vrsta.VRATILA);
            javljenPrekid = false;
            etar = true;
            bezVezeOd = -1;
        } else if (!noviDan) {
            // The day ended, as at midnight: a closed connection is then expected.
            etar = javljenPrekid = false;
            bezVezeOd = -1;
        } else if (etar) {
            if (bezVezeOd < 0) bezVezeOd = sada;
            if (!javljenPrekid && sada - bezVezeOd >= STRPLJENJE_MS) {
                javljenPrekid = true;
                nove.add(Vrsta.PUKLA);
            }
        }
        dan = noviDan;
        biloOdgovora = true;
        return nove;
    }
}
