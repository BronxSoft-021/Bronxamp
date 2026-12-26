package rs.bronxsoft.bronxamp;

import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;

/** After the phone restarts, monitoring goes on if it was on. */
public final class Paljenje extends BroadcastReceiver {
    @Override
    public void onReceive(Context c, Intent namera) {
        if (Intent.ACTION_BOOT_COMPLETED.equals(namera.getAction()) && Stanje.podesavanja(c).getBoolean("obavestenja", false) && Stanje.prijavljen(c))
            c.startForegroundService(new Intent(c, Nadzor.class));
    }
}
