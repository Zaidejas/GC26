package com.gc26.soaringplane;

import android.os.Build;
import android.os.Bundle;
import android.view.KeyEvent;

/**
 * The app's main activity (swapped in for Unity's by SoaringAndroidManifest.cs). Every way Android can
 * deliver "back" — the Back key on older phones, onBackPressed, and the gesture/predictive back used by
 * Android 13+ — is caught here and sent to the game once, which shows "Are you sure you want to quit?".
 */
public class SoaringActivity extends com.unity3d.player.UnityPlayerGameActivity {
    @Override protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        if (Build.VERSION.SDK_INT >= 33) {
            getOnBackInvokedDispatcher().registerOnBackInvokedCallback(
                android.window.OnBackInvokedDispatcher.PRIORITY_OVERLAY,
                new android.window.OnBackInvokedCallback() { @Override public void onBackInvoked() { SoaringWebView.back(); } });
        }
    }

    @Override public boolean dispatchKeyEvent(KeyEvent event) {
        if (event.getKeyCode() == KeyEvent.KEYCODE_BACK || event.getKeyCode() == KeyEvent.KEYCODE_ESCAPE) {
            if (event.getAction() == KeyEvent.ACTION_UP) SoaringWebView.back();
            return true;
        }
        return super.dispatchKeyEvent(event);
    }

    @SuppressWarnings("deprecation")
    @Override public void onBackPressed() { SoaringWebView.back(); }
}
