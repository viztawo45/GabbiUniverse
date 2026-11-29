package com.gabbiuniverse;

import android.app.Activity;
import android.content.res.AssetFileDescriptor;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.media.MediaPlayer;
import android.os.Bundle;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.widget.ImageButton;
import android.widget.LinearLayout;
import android.widget.TextView;
import java.io.IOException;
import java.util.Locale;

public final class MainActivity extends Activity {
    private static final String[] THEMES = {"Realistic", "Cozy", "Chalk"};
    private static final int[][] BACKGROUNDS = {
        {0xff252f60, 0xff090c20}, {0xffe6f5ff, 0xffabd1f3}, {0xffffefad, 0xffffce61}
    };
    private LinearLayout layout;
    private UniverseView universe;
    private TextView title;
    private TextView kind;
    private TextView name;
    private TextView fact;
    private TextView themeButton;
    private ImageButton zoomButton;
    private ImageButton soundButton;
    private MediaPlayer ambiance;
    private MediaPlayer voice;
    private boolean muted;
    private boolean resumed;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        muted = state != null && state.getBoolean("muted");
        universe = new UniverseView(this, state);
        layout = new LinearLayout(this);
        layout.setOrientation(LinearLayout.VERTICAL);
        layout.setPadding(dp(12), dp(8), dp(12), dp(8));

        LinearLayout header = row();
        title = text("Gabbi Universe", 19);
        title.setTypeface(Typeface.DEFAULT, Typeface.BOLD);
        title.setGravity(Gravity.START | Gravity.CENTER_VERTICAL);
        header.addView(title, new LinearLayout.LayoutParams(0, dp(48), 1));
        themeButton = text("", 13);
        themeButton.setTextColor(0xfff2edff);
        themeButton.setPadding(dp(11), 0, dp(11), 0);
        themeButton.setBackground(pill());
        themeButton.setOnClickListener(view -> universe.changeTheme());
        header.addView(themeButton, new LinearLayout.LayoutParams(-2, dp(44)));
        zoomButton = control(header, ControlIcon.OVERVIEW, "Zoom out to solar system", universe::toggleZoom);
        soundButton = control(header, ControlIcon.SOUND, "Mute sound", this::toggleMute);
        layout.addView(header);

        layout.addView(universe, new LinearLayout.LayoutParams(-1, 0, 1));
        kind = text("", 12);
        name = text("", 34);
        name.setTypeface(Typeface.create("sans-serif-light", Typeface.NORMAL));
        name.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);
        fact = text("", 15);
        fact.setPadding(dp(10), 0, dp(10), dp(5));
        layout.addView(kind);
        layout.addView(name);
        layout.addView(fact);

        LinearLayout controls = row();
        controls.setPadding(0, dp(4), 0, 0);
        control(controls, ControlIcon.BACK, "Previous world", () -> universe.move(-1));
        control(controls, ControlIcon.NEXT, "Next world", () -> universe.move(1));
        control(controls, ControlIcon.FACE, "Change emotion", universe::changeFace);
        control(controls, ControlIcon.DANCE, "Make the world dance", universe::dance);
        layout.addView(controls);
        updateTheme();
        updateZoom();
        updateSound();
        showWorld(false);
        setContentView(layout);
    }

    private int dp(int value) {
        return Math.round(value * getResources().getDisplayMetrics().density);
    }

    private LinearLayout row() {
        LinearLayout row = new LinearLayout(this);
        row.setGravity(Gravity.CENTER);
        return row;
    }

    private TextView text(String value, int size) {
        TextView text = new TextView(this);
        text.setText(value);
        text.setTextSize(size);
        text.setGravity(Gravity.CENTER);
        return text;
    }

    private GradientDrawable pill() {
        GradientDrawable background = new GradientDrawable();
        background.setColor(0xff252b49);
        background.setCornerRadius(dp(16));
        background.setStroke(dp(1), 0xff63688b);
        return background;
    }

    private ImageButton control(LinearLayout row, int icon, String label, Runnable action) {
        ImageButton button = new ImageButton(this);
        button.setBackground(pill());
        button.setImageBitmap(ControlIcon.image(icon));
        button.setScaleType(android.widget.ImageView.ScaleType.FIT_CENTER);
        button.setPadding(dp(10), dp(10), dp(10), dp(10));
        button.setContentDescription(label);
        button.setOnClickListener(view -> action.run());
        LinearLayout.LayoutParams size = new LinearLayout.LayoutParams(dp(48), dp(48));
        size.setMarginStart(dp(5));
        row.addView(button, size);
        return button;
    }

    void showWorld(boolean narrate) {
        UniverseView.World world = universe.world();
        kind.setText(world.kind);
        name.setText(world.name);
        fact.setText(world.fact);
        if (resumed && narrate) narrate();
    }

    void updateTheme() {
        int theme = universe.theme();
        int[] colors = BACKGROUNDS[theme];
        layout.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR, colors));
        int main = theme == 0 ? 0xfff8f3ff : 0xff202944;
        int secondary = theme == 0 ? 0xffd1d7f5 : 0xff38435f;
        title.setTextColor(main);
        name.setTextColor(main);
        kind.setTextColor(secondary);
        fact.setTextColor(secondary);
        themeButton.setText(THEMES[theme]);
        themeButton.setContentDescription(THEMES[theme] + " theme. Change theme");
        getWindow().setStatusBarColor(colors[0]);
        getWindow().setNavigationBarColor(colors[1]);
        int flags = theme == 0 ? 0 : View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
        if (theme != 0 && android.os.Build.VERSION.SDK_INT >= 26) {
            flags |= View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
        }
        getWindow().getDecorView().setSystemUiVisibility(flags);
    }

    void updateZoom() {
        zoomButton.setImageBitmap(ControlIcon.image(universe.overview() ? ControlIcon.CLOSE_UP : ControlIcon.OVERVIEW));
        zoomButton.setContentDescription(universe.overview() ? "Zoom in to selected world" : "Zoom out to solar system");
    }

    private void updateSound() {
        soundButton.setImageBitmap(ControlIcon.image(muted ? ControlIcon.MUTED : ControlIcon.SOUND));
        soundButton.setContentDescription(muted ? "Turn sound on" : "Mute sound");
    }

    private void toggleMute() {
        muted = !muted;
        updateSound();
        if (muted) releaseAudio(); else if (resumed) startAudio();
    }

    private MediaPlayer play(String file, boolean loop, float volume) {
        MediaPlayer player = new MediaPlayer();
        try (AssetFileDescriptor asset = getAssets().openFd(file)) {
            player.setDataSource(asset.getFileDescriptor(), asset.getStartOffset(), asset.getLength());
            player.setLooping(loop);
            player.setVolume(volume, volume);
            player.prepare();
            player.start();
            return player;
        } catch (IOException | IllegalStateException e) {
            player.release();
            return null;
        }
    }

    private void startAudio() {
        if (muted) return;
        ambiance = play("ambiance.wav", true, .38f);
        narrate();
    }

    private void narrate() {
        if (voice != null) voice.release();
        voice = muted ? null : play(universe.world().name.toLowerCase(Locale.ROOT) + ".wav", false, .75f);
        if (ambiance == null) return;
        float volume = voice == null ? .38f : .20f;
        ambiance.setVolume(volume, volume);
        if (voice != null) voice.setOnCompletionListener(player -> {
            if (ambiance != null) ambiance.setVolume(.38f, .38f);
        });
    }

    private void releaseAudio() {
        if (voice != null) voice.release();
        if (ambiance != null) ambiance.release();
        voice = ambiance = null;
    }

    @Override protected void onResume() {
        super.onResume();
        resumed = true;
        universe.setRunning(true);
        startAudio();
    }

    @Override protected void onPause() {
        resumed = false;
        universe.setRunning(false);
        releaseAudio();
        super.onPause();
    }

    @Override protected void onSaveInstanceState(Bundle state) {
        universe.save(state);
        state.putBoolean("muted", muted);
        super.onSaveInstanceState(state);
    }

    @Override public boolean dispatchKeyEvent(KeyEvent event) {
        int key = event.getKeyCode();
        Runnable action = switch (key) {
            case KeyEvent.KEYCODE_BUTTON_A, KeyEvent.KEYCODE_DPAD_RIGHT -> () -> universe.move(1);
            case KeyEvent.KEYCODE_BUTTON_B, KeyEvent.KEYCODE_DPAD_LEFT -> () -> universe.move(-1);
            case KeyEvent.KEYCODE_BUTTON_X -> universe::changeFace;
            case KeyEvent.KEYCODE_BUTTON_Y -> universe::dance;
            case KeyEvent.KEYCODE_BUTTON_L1, KeyEvent.KEYCODE_BUTTON_R1 -> universe::toggleZoom;
            default -> null;
        };
        if (action == null) return super.dispatchKeyEvent(event);
        if (event.getAction() == KeyEvent.ACTION_DOWN && event.getRepeatCount() == 0) action.run();
        return true;
    }
}
