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

    /** A ring that fills with the song, the remaining time inside. */
    static final class Prsten extends View {
        private final Paint boja = new Paint(Paint.ANTI_ALIAS_FLAG), slova = new Paint(Paint.ANTI_ALIAS_FLAG);
        private float deo;
        private int lice = SIVA;
        private String veliko = "", malo = "";

        Prsten(Context c) {
            super(c);
            slova.setTextAlign(Paint.Align.CENTER);
        }

        void postavi(float deo, int lice, String veliko, String malo) {
            this.deo = Math.max(0, Math.min(1, deo));
            this.lice = lice;
            this.veliko = veliko;
            this.malo = malo;
            invalidate();
        }

        @Override
        protected void onDraw(Canvas c) {
            float d = getResources().getDisplayMetrics().density, debljina = 10 * d;
            float r = Math.min(getWidth(), getHeight()) / 2f - debljina / 2, x = getWidth() / 2f, y = getHeight() / 2f;
            RectF krug = new RectF(x - r, y - r, x + r, y + r);
            boja.setStyle(Paint.Style.STROKE);
            boja.setStrokeWidth(debljina);
            boja.setColor(0x17ffffff);
            c.drawOval(krug, boja);
            boja.setColor(lice);
            c.drawArc(krug, -90, 360 * deo, false, boja);
            slova.setColor(0xfff2f4f8);
            // One or two digits are the last seconds of a countdown, and fill the ring.
            boolean krupno = veliko.length() <= 2;
            slova.setTextSize((krupno ? 84 : 40) * d);
            slova.setTypeface(Typeface.create("sans-serif-light", Typeface.NORMAL));
            c.drawText(veliko, x, y + (krupno ? 18 : 8) * d, slova);
            slova.setColor(SIVA);
            slova.setTextSize(13 * d);
            c.drawText(malo, x, y + (krupno ? 46 : 30) * d, slova);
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
