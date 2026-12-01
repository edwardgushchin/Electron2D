package org.electron2d.hostplatform;

import android.app.Application;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.os.Process;
import java.io.File;

public final class ProbeApplication extends Application {
    @Override
    public void onCreate() {
        super.onCreate();

        if (usesIsolatedUid()) {
            // The isolated process skips content providers, including the packaged runtime initializer.
            try {
                Class.forName("mono.MonoPackageManager")
                    .getMethod("LoadApplication", Context.class)
                    .invoke(null, this);
            } catch (ReflectiveOperationException error) {
                throw new IllegalStateException("Could not initialize the isolated probe's runtime.", error);
            }
        }
    }

    @Override
    public Intent registerReceiver(BroadcastReceiver receiver, IntentFilter filter) {
        if (usesIsolatedUid() && filter.hasAction(Intent.ACTION_TIMEZONE_CHANGED)) {
            // Runtime startup registers this listener, which Android forbids for isolated UIDs.
            return null;
        }
        return super.registerReceiver(receiver, filter);
    }

    @Override
    public File getFilesDir() {
        if (usesIsolatedUid()) {
            return new File(getApplicationInfo().dataDir, "files");
        }
        return super.getFilesDir();
    }

    @Override
    public File getCacheDir() {
        if (usesIsolatedUid()) {
            return new File(getApplicationInfo().dataDir, "cache");
        }
        return super.getCacheDir();
    }

    private boolean usesIsolatedUid() {
        return Process.myUid() != getApplicationInfo().uid;
    }
}
