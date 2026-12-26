package rs.bronxsoft.bronxamp;

import java.util.List;

/** Run by napravi.sh before the APK is built. */
public final class DogadjajiTest {
    public static void main(String[] args) {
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
