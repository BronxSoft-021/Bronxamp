package rs.bronxsoft.bronxamp;

import java.util.ArrayList;
import java.util.List;

/** Decides what is worth a notification. No Android in here, so it is tested on the computer. */
final class Dogadjaji {
    enum Vrsta { NE_JAVLJA, JAVLJA_SE, PUKLA, VRATILA, KRENUO, MINUT, NIJE_KRENUO }

    boolean prekidStrima() { return javljenPrekid && !javljenoCutanje; }

    // A simultaneous recovery or programme start must not mask a failure.
    Vrsta izaberi(List<Vrsta> nove) {
        if (nove.contains(Vrsta.PUKLA)) return Vrsta.PUKLA;
        if (nove.contains(Vrsta.NE_JAVLJA)) return Vrsta.NE_JAVLJA;
        if (nove.contains(Vrsta.NIJE_KRENUO)) return Vrsta.NIJE_KRENUO;
        if (prekidStrima() || nove.isEmpty()) return null;
        return nove.get(nove.size() - 1);
    }

    static final class LokalnaProba {
        private final Dogadjaji alarm = new Dogadjaji();
        final long start;
        LokalnaProba(long sada) {
            start = sada;
            alarm.odgovor(sada, false, true, "connected");
        }
        boolean prekid(long sada) { return sada - start >= 15000 && sada - start < 75000; }
        boolean zavrsena(long sada, boolean problem) { return problem || sada - start >= 120000; }
        Vrsta korak(long sada) {
            boolean radi = !prekid(sada);
            return alarm.izaberi(alarm.odgovor(sada, false, radi, radi ? "connected" : "lost"));
        }
    }

    static final long NEMA_TERMINA = Long.MAX_VALUE;

    static long doPocetka(long start, long poslato, long starost) {
        if (start <= 0 || poslato <= 0 || starost < 0) return NEMA_TERMINA;
        return start - poslato - starost;
    }

    private long termin;
    private boolean najavljeno, kasni;

    /** A scheduled PC can be intentionally offline up to one minute before the start. */
    List<Vrsta> ceka(long start, long ostalo, boolean naVezi) {
        if (termin != start) {
            kraj();
            termin = start;
        }
        biloOdgovora = true;
        List<Vrsta> nove = new ArrayList<>();
        if (!najavljeno && ostalo <= 60_000) {
            najavljeno = true;
            // A late joiner should not hear "one minute" with seconds to go.
            if (ostalo > 58_000) nove.add(Vrsta.MINUT);
        }
        if (naVezi && javljenoCutanje) {
            javljenoCutanje = false;
            nove.add(Vrsta.JAVLJA_SE);
        }
        if (!kasni && ostalo <= -5_000) {
            kasni = true;
            nove.add(Vrsta.NIJE_KRENUO);
        } else if (!kasni && !naVezi && !javljenoCutanje && ostalo <= 35_000) {
            javljenoCutanje = true;
            nove.add(Vrsta.NE_JAVLJA);
        }
        return nove;
    }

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

    /** The computer said it is done; its silence until the next programme is expected. */
    List<Vrsta> kraj() {
        termin = 0;
        najavljeno = kasni = false;
        dan = etar = javljenoCutanje = javljenPrekid = false;
        cutiOd = bezVezeOd = -1;
        return new ArrayList<>();
    }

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
        return odgovor(sada, noviDan, noviEtar, "");
    }

    List<Vrsta> odgovor(long sada, boolean noviDan, boolean noviEtar, String stream) {
        termin = 0;
        List<Vrsta> nove = new ArrayList<>();
        cutiOd = -1;
        if (javljenoCutanje) {
            javljenoCutanje = false;
            nove.add(Vrsta.JAVLJA_SE);
        }
        if (biloOdgovora && noviDan && !dan) nove.add(Vrsta.KRENUO);
        if ("off".equals(stream)) {
            etar = javljenPrekid = false;
            bezVezeOd = -1;
        } else if (noviEtar) {
            if (javljenPrekid) nove.add(Vrsta.VRATILA);
            javljenPrekid = false;
            etar = true;
            bezVezeOd = -1;
        } else if (!noviDan && stream.isEmpty()) {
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
