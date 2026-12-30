package rs.bronxsoft.bronxamp;

import java.util.List;

/** Run by napravi.sh before the APK is built. */
public final class DogadjajiTest {
    public static void main(String[] args) {
        Dogadjaji r = new Dogadjaji();
        ocekuj(r.odgovor(0, false, true, "connected"), "[]");
        ocekuj(r.odgovor(1000, false, false, "lost"), "[]");
        ocekuj(r.odgovor(25000, false, false, "connecting"), "[]");
        ocekuj(r.odgovor(26000, false, false, "connecting"), "[PUKLA]");
        ocekuj(r.prekidStrima(), "prekid ostaje prikazan");
        ocekuj(r.izaberi(r.odgovor(31000, false, false, "lost")) == null, "bez ponavljanja glasa");
        ocekuj(r.izaberi(java.util.Arrays.asList(Dogadjaji.Vrsta.PUKLA, Dogadjaji.Vrsta.KRENUO)) == Dogadjaji.Vrsta.PUKLA, "prekid ima prednost");
        ocekuj(r.odgovor(32000, false, true, "connected"), "[VRATILA]");
        ocekuj(!r.prekidStrima(), "oporavak uklanja prekid");
        ocekuj(r.odgovor(33000, true, true, "connected"), "[KRENUO]");
        ocekuj(r.odgovor(34000, true, false, "off"), "[]");
        ocekuj(r.odgovor(64000, true, false, "off"), "[]");
        ocekuj(r.odgovor(65000, true, true, "connected"), "[]");
        Dogadjaji d = new Dogadjaji();
        ocekuj(d.cutanje(0), "");
        ocekuj(d.cutanje(60_000), "");                       // never answered: nothing to report
        ocekuj(d.odgovor(90_000, false, false), "");
        ocekuj(d.odgovor(120_000, true, false), "[KRENUO]");
        ocekuj(d.odgovor(150_000, true, false), "[]");       // never on air: not "lost"
        ocekuj(d.odgovor(180_000, true, true), "[]");
        ocekuj(d.odgovor(210_000, true, false), "[]");       // one bad reading
        ocekuj(d.odgovor(220_000, true, true), "[]");        // a short drop stays quiet
        ocekuj(d.odgovor(250_000, true, false), "[]");
        ocekuj(d.odgovor(280_000, true, false), "[PUKLA]");
        ocekuj(d.odgovor(310_000, true, false), "[]");
        ocekuj(d.odgovor(340_000, true, true), "[VRATILA]");
        ocekuj(d.cutanje(370_000), "[]");
        ocekuj(d.cutanje(400_000), "[NE_JAVLJA]");
        ocekuj(d.cutanje(430_000), "[]");
        ocekuj(d.odgovor(460_000, true, true), "[JAVLJA_SE]");
        ocekuj(d.odgovor(490_000, false, false), "[]");      // midnight
        ocekuj(d.odgovor(520_000, false, false), "[]");
        ocekuj(Dogadjaji.doZadatog("Početak programa za 8:31:11") == 30_671_000, "sati");
        ocekuj(Dogadjaji.doZadatog("News in 04:05") == 245_000, "minuti");
        ocekuj(Dogadjaji.doZadatog("Vesti čeka kraj trenutne stavke.") == -1, "bez vremena");
        ocekuj("Početak programa".equals(Dogadjaji.bezVremena("Početak programa za 8:31:11")), "naziv");
        // A goodbye is no fault, however long the silence, and the next programme is announced again.
        Dogadjaji g = new Dogadjaji();
        g.odgovor(0, true, true);
        ocekuj(g.kraj().isEmpty(), "kraj javlja nešto");
        ocekuj(g.odgovor(1_000_000, true, true).toString().equals("[KRENUO]"), "posle kraja novi program nije javljen");

        long start = 1_800_000_000_000L;
        long poslato = start - 32_385_000;
        ocekuj(Dogadjaji.doPocetka(start, poslato, 0) == 32_385_000, "ponoć");
        ocekuj(Dogadjaji.doPocetka(start, poslato, 32_375_000) == 10_000, "kasno povezivanje");
        ocekuj(Dogadjaji.doPocetka(0, poslato, 0) == Dogadjaji.NEMA_TERMINA, "otkazano");
        ocekuj(g.ceka(start, 32_385_000, false), "");
        ocekuj(g.ceka(start, 60_001, false), "");
        ocekuj(g.ceka(start, 60_000, false), "[MINUT]");
        ocekuj(g.ceka(start, 59_900, true), "");
        ocekuj(g.ceka(start, 35_000, true), "");
        ocekuj(g.ceka(start, 0, true), "");
        ocekuj(g.odgovor(2_000_000, true, false), "[KRENUO]");
        ocekuj(g.odgovor(2_010_000, true, true), "");
        ocekuj(g.ceka(start + 1, 59_750, false), "[MINUT]");
        ocekuj(g.ceka(start + 1, 35_001, false), "");
        ocekuj(g.ceka(start + 1, 35_000, false), "[NE_JAVLJA]");
        ocekuj(g.ceka(start + 1, 10_000, false), "");
        ocekuj(g.ceka(start + 1, 5_000, true), "[JAVLJA_SE]");
        ocekuj(g.ceka(start + 1, -4_999, true), "");
        ocekuj(g.ceka(start + 1, -5_000, true), "[NIJE_KRENUO]");
        ocekuj(g.ceka(start + 1, -6_000, true), "");
        ocekuj(g.odgovor(3_000_000, true, true), "[KRENUO]");
        ocekuj(g.ceka(start + 2, 10_000, true), "");
        ocekuj(g.kraj(), "");
        ocekuj(g.ceka(start + 3, 60_000, true), "[MINUT]");
        Dogadjaji simulacija = new Dogadjaji();
        for (int sec = 0; sec < 120; sec++) {
            boolean online = sec < 15 || sec >= 75;
            Dogadjaji.Vrsta prikaz = simulacija.izaberi(simulacija.odgovor(sec * 1000L, false, online,
                    online ? "connected" : "lost"));
            ocekuj(prikaz == (sec == 40 ? Dogadjaji.Vrsta.PUKLA : sec == 75 ? Dogadjaji.Vrsta.VRATILA : null),
                    "simulacija strima " + sec);
        }
        simulacija.kraj();
        ocekuj(simulacija.odgovor(120000, false, false, "off"), "[]");
        Dogadjaji.LokalnaProba lokalna = new Dogadjaji.LokalnaProba(0);
        for (int s = 0; s < 120; ++s) {
            ocekuj(lokalna.korak(s * 1000L) == (s == 40 ? Dogadjaji.Vrsta.PUKLA :
                    s == 75 ? Dogadjaji.Vrsta.VRATILA : null), "lokalna proba " + s);
        }
        ocekuj(lokalna.zavrsena(120000, false) && lokalna.zavrsena(30000, true), "kraj lokalne probe");
        System.out.println("Dogadjaji: OK");
    }

    private static void ocekuj(boolean tacno, String sta) {
        if (!tacno) throw new AssertionError(sta);
    }

    private static int korak;

    private static void ocekuj(List<Dogadjaji.Vrsta> dobijeno, String ocekivano) {
        korak++;
        String d = dobijeno.toString(), o = ocekivano.isEmpty() ? "[]" : ocekivano;
        if (!d.equals(o)) throw new AssertionError("korak " + korak + ": " + d + " umesto " + o);
    }
}
