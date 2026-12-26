package rs.bronxsoft.bronxamp;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.RectF;
import android.graphics.Shader;
import android.graphics.Typeface;
import android.os.SystemClock;
import android.view.View;

/** The two drawings of the main screen. */
final class Crtezi {
    static final int ZELENA = 0xff22c55e, CRVENA = 0xffef4444, ZUTA = 0xfff5a524, SIVA = 0xff8b93a7;

    /**
     * The single on its player, the same drawing as in the Windows window: a ring that fills with the song, the
     * record with its large light label and the time on it, and the arm that moves in as the song goes on.
     */
    static final class Ploca extends View {
        private static final float KRAK = 110;

        private final Paint boja = new Paint(Paint.ANTI_ALIAS_FLAG), slova = new Paint(Paint.ANTI_ALIAS_FLAG);
        private float deo, okret, igla;
        private long prosli;
        private int lice = SIVA;
        private boolean svira, spava;
        private String veliko = "", malo = "";

        Ploca(Context c) {
            super(c);
            slova.setTextAlign(Paint.Align.CENTER);
        }

        /** svira: the record turns and the needle is on it; spava: nothing is on, and little z letters rise. */
        void postavi(float deo, int lice, String veliko, String malo, boolean svira, boolean spava) {
            this.deo = Math.max(0, Math.min(1, deo));
            this.lice = lice;
            this.veliko = veliko;
            this.malo = malo;
            this.svira = svira;
            this.spava = spava;
            invalidate();
        }

        /** The turn of the arm that puts the needle on the groove: pivot (208, 24), middle (110, 110), radius 82 to 58. */
        private static float ugaoIgle(float deo) {
            double r = 82 - 24 * deo, dx = 98, dy = 86, d = Math.sqrt(dx * dx + dy * dy);
            return (float) Math.toDegrees(Math.atan2(dx, dy) - Math.acos((KRAK * KRAK + d * d - r * r) / (2 * KRAK * d)));
        }

        @Override
        protected void onDraw(Canvas c) {
            long sada = SystemClock.uptimeMillis();
            long proteklo = Math.min(100, sada - prosli);
            prosli = sada;
            if (svira) okret = (okret + proteklo * 0.09f) % 360;
            float cilj = svira ? ugaoIgle(deo) : 0;
            igla += (cilj - igla) * Math.min(1, proteklo / 200f);

            float mera = Math.min(getWidth(), getHeight()) / 220f;
            c.save();
            c.translate((getWidth() - 220 * mera) / 2, (getHeight() - 220 * mera) / 2);
            c.scale(mera, mera);

            RectF krug = new RectF(8, 8, 212, 212);
            crta(8, 0x18ffffff);
            c.drawOval(krug, boja);
            crta(8, lice);
            c.drawArc(krug, -90, 360 * deo, false, boja);

            puno(0xff0b0d12);
            c.drawCircle(110, 110, 88, boja);
            crta(1, 0x16ffffff);
            for (int r : new int[]{81, 70, 59}) c.drawCircle(110, 110, r, boja);
            // Two reflections, so that the turning can be seen.
            crta(12, 0x46ffffff);
            boja.setStrokeCap(Paint.Cap.BUTT);
            RectF odsjaj = new RectF(38, 38, 182, 182);
            c.drawArc(odsjaj, okret, 50, false, boja);
            c.drawArc(odsjaj, okret + 180, 50, false, boja);

            puno(0xff343b4e);
            c.drawCircle(110, 110, 50, boja);
            crta(2, 0x28ffffff);
            c.drawCircle(110, 110, 49, boja);

            slova.setColor(0xfff2f4f8);
            // One or two digits are the last seconds of a countdown, and fill the label.
            boolean krupno = veliko.length() <= 2;
            slova.setTextSize(krupno ? 56 : veliko.length() > 5 ? 25 : 30);
            slova.setTypeface(Typeface.create("sans-serif-light", Typeface.NORMAL));
            c.drawText(veliko, 110, krupno ? 123 : 115, slova);
            slova.setColor(0xffb8c0d0);
            slova.setTextSize(11);
            c.drawText(malo, 110, krupno ? 141 : 133, slova);

            // Notes while it plays, z while it sleeps: they rise on both sides and fade.
            if (svira || spava)
                for (int i = 0; i < 3; i++) {
                    float put = (sada + i * 800) % 2400 / 2400f;
                    slova.setColor(spava ? SIVA : ZELENA);
                    slova.setAlpha((int) (255 * (1 - put)));
                    slova.setTextSize(spava ? 16 : 19);
                    c.drawText(spava ? "z" : i % 2 == 0 ? "\u266a" : "\u266b", i % 2 == 0 ? 22 : 200, 170 - 120 * put, slova);
                }
            slova.setAlpha(255);

            c.save();
            c.translate(208, 24);
            c.rotate(igla);
            crta(4, 0xffc9ced9);
            boja.setStrokeCap(Paint.Cap.ROUND);
            c.drawLine(0, 0, 0, KRAK - 6, boja);
            puno(0xffe8ebf2);
            c.drawRoundRect(-6, KRAK - 10, 6, KRAK + 10, 3, 3, boja);
            puno(SIVA);
            c.drawCircle(0, 0, 10, boja);
            c.restore();
            c.restore();

            if (svira || spava || Math.abs(cilj - igla) > 0.1f) postInvalidateDelayed(40);
        }

        private void puno(int b) {
            boja.setStyle(Paint.Style.FILL);
            boja.setColor(b);
        }

        private void crta(float debljina, int b) {
            boja.setStyle(Paint.Style.STROKE);
            boja.setStrokeWidth(debljina);
            boja.setColor(b);
        }
    }

    /** Bars that move while the radio is on air. Decoration: the phone gets no sound. */
    static final class Spektar extends View {
        private final Paint boja = new Paint(Paint.ANTI_ALIAS_FLAG);
        boolean radi;

        Spektar(Context c) {
            super(c);
        }

        @Override
        protected void onDraw(Canvas c) {
            float d = getResources().getDisplayMetrics().density, sirina = 6 * d, razmak = 3 * d, h = getHeight();
            int broj = 17;
            float x = (getWidth() - broj * sirina - (broj - 1) * razmak) / 2;
            boja.setShader(new LinearGradient(0, 0, 0, h, 0xffa7f3d0, ZELENA, Shader.TileMode.CLAMP));
            double t = SystemClock.uptimeMillis() / 260.0;
            for (int i = 0; i < broj; i++) {
                double v = radi ? 0.55 + 0.45 * Math.sin(t * (1 + i % 3 * 0.35) + i * 1.7) : 0.12;
                float visina = (float) Math.max(4 * d, h * v);
                c.drawRoundRect(x, h - visina, x + sirina, h, 3 * d, 3 * d, boja);
                x += sirina + razmak;
            }
            if (radi) postInvalidateDelayed(80);
        }
    }
}
