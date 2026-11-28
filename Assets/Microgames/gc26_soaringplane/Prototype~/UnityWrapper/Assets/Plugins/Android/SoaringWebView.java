package com.gc26.soaringplane;

import android.app.Activity;
import android.graphics.Color;
import android.os.Build;
import android.view.KeyEvent;
import android.view.View;
import android.view.WindowManager;
import android.content.Context;
import android.content.SharedPreferences;
import android.view.ViewGroup;
import android.webkit.JavascriptInterface;
import android.webkit.WebChromeClient;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;

/**
 * Shows the HTML5 game (StreamingAssets/soaring-plane.html) full screen in an Android WebView
 * on top of the Unity player. The system Back button is passed to the game, which shows its own
 * "Are you sure you want to quit?" dialog; the game calls SoaringNative.quit() when the player
 * answers Yes.
 */
public final class SoaringWebView {
    private static WebView web;

    private SoaringWebView() { }

    public static void open(final Activity activity, final String url) {
        activity.runOnUiThread(new Runnable() {
            @Override public void run() {
                if (web != null) return;
                // Unity marks its activity as not hardware accelerated; the game canvas needs the GPU.
                activity.getWindow().setFlags(WindowManager.LayoutParams.FLAG_HARDWARE_ACCELERATED, WindowManager.LayoutParams.FLAG_HARDWARE_ACCELERATED);
                web = new WebView(activity);
                web.setLayerType(View.LAYER_TYPE_HARDWARE, null);
                web.setBackgroundColor(Color.rgb(28, 31, 34));
                WebSettings s = web.getSettings();
                s.setJavaScriptEnabled(true);
                s.setDomStorageEnabled(true);           // localStorage keeps the save between sessions
                s.setMediaPlaybackRequiresUserGesture(false);
                s.setAllowFileAccess(true);
                s.setTextZoom(100);
                web.setWebViewClient(new WebViewClient());
                web.setWebChromeClient(new WebChromeClient());
                web.addJavascriptInterface(new Bridge(activity), "SoaringNative");
                web.setFocusable(true);
                web.setFocusableInTouchMode(true);
                web.setOnKeyListener(new View.OnKeyListener() {
                    @Override public boolean onKey(View v, int keyCode, KeyEvent event) {
                        if (keyCode != KeyEvent.KEYCODE_BACK) return false;
                        if (event.getAction() == KeyEvent.ACTION_UP) back();
                        return true;
                    }
                });
                activity.addContentView(web, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
                if (Build.VERSION.SDK_INT >= 33) {
                    // Android 13+ predictive back (only used if the app opts in); harmless otherwise.
                    activity.getOnBackInvokedDispatcher().registerOnBackInvokedCallback(
                        android.window.OnBackInvokedDispatcher.PRIORITY_OVERLAY,
                        new android.window.OnBackInvokedCallback() { @Override public void onBackInvoked() { back(); } });
                }
                web.loadUrl(url);
                web.requestFocus();
            }
        });
    }

    /** Called by the Back button, or from Unity when it sees the Escape key. */
    public static void back() {
        final WebView w = web;
        if (w == null) return;
        w.post(new Runnable() {
            @Override public void run() { w.evaluateJavascript("window.soaringBack && window.soaringBack()", null); }
        });
    }

    private static final class Bridge {
        private final Activity activity;
        Bridge(Activity activity) { this.activity = activity; }

        private SharedPreferences prefs() { return activity.getSharedPreferences("soaring_plane", Context.MODE_PRIVATE); }

        /** The game also keeps its save here, so progress survives even if the app is closed straight after a change. */
        @JavascriptInterface
        public void save(String json) { prefs().edit().putString("save", json).commit(); }

        @JavascriptInterface
        public String load() { return prefs().getString("save", null); }

        @JavascriptInterface
        public void quit() {
            activity.runOnUiThread(new Runnable() {
                @Override public void run() {
                    activity.finishAndRemoveTask();
                    System.exit(0);
                }
            });
        }
    }
}
