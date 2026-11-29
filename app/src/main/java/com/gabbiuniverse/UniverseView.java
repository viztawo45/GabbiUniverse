package com.gabbiuniverse;

import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.DashPathEffect;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.PointF;
import android.graphics.RadialGradient;
import android.graphics.RectF;
import android.graphics.Shader;
import android.os.Bundle;
import android.os.SystemClock;
import android.view.MotionEvent;
import android.view.View;
import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Random;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

final class UniverseView extends View {
    private static final int INK = 0xff262541, CREAM = 0xfffff7dd, GOLD = 0xffffca65;
    private static final int BLUE = 0xff8bdbef, LILAC = 0xffbdabf4, CORAL = 0xfff47588, SUIT = 0xfffaf6ff;
    private static final int[] SUIT_COLORS = {LILAC, BLUE, CORAL};
    private static final float TAU = (float) (Math.PI * 2), DANCE_SECONDS = 2.6f, FLIGHT_SECONDS = 6.8f;
    private final MainActivity activity;
    private final float density;
    private final List<World> worlds = new ArrayList<>();
    private final List<Bitmap> portraits = new ArrayList<>();
    private final Random random = new Random();
    private final long crewSeed;
    private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG | Paint.FILTER_BITMAP_FLAG);
    private final Path shape = new Path();
    private final RectF rect = new RectF();
    private final DashPathEffect dotted = new DashPathEffect(new float[]{2, 6}, 0);
    private final float[][] stars = new float[120][3];
    private final PointF rocketPoint = new PointF();
    private final PointF rocketAhead = new PointF();
    private float width, height, closeRadius, rowHeight;
    private float time, expressionAt = 4, themeAt = 300, launchAt = -100, nextLaunch, danceAt = -100;
    private float spin, tilt, zoom, touchX, touchY;
    private int selected, theme, expression, rows, pilot = -1;
    private boolean overview, running;
    private long lastTick;

    UniverseView(MainActivity activity, Bundle state) {
        super(activity);
        this.activity = activity;
        density = getResources().getDisplayMetrics().density;
        crewSeed = state == null ? random.nextLong() : state.getLong("crewSeed");
        loadWorlds();
        loadPortraits();
        Random sky = new Random(749);
        for (float[] star : stars) {
            star[0] = sky.nextFloat();
            star[1] = sky.nextFloat();
            star[2] = .45f + sky.nextFloat() * 1.3f;
        }
        if (state != null) {
            selected = Math.max(0, Math.min(state.getInt("world"), worlds.size() - 1));
            overview = state.getBoolean("overview");
            zoom = overview ? 1 : 0;
            theme = state.getInt("theme");
            expression = state.getInt("expression");
            time = state.getFloat("sceneTime");
            expressionAt = state.getFloat("expressionAt");
            themeAt = state.getFloat("themeAt");
            pilot = state.getInt("pilot");
            launchAt = state.getFloat("launchAt");
        }
        nextLaunch = state == null ? interval() : state.getFloat("nextLaunch");
        setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO);
    }

    private void loadWorlds() {
        try (BufferedReader input = new BufferedReader(new InputStreamReader(
                activity.getAssets().open("worlds.json"), StandardCharsets.UTF_8))) {
            StringBuilder json = new StringBuilder();
            for (String line; (line = input.readLine()) != null; ) json.append(line);
            JSONArray catalogue = new JSONArray(json.toString());
            for (int i = 0; i < catalogue.length(); i++) worlds.add(new World(catalogue.getJSONObject(i)));
        } catch (IOException | JSONException e) {
            throw new IllegalStateException("Could not load the world catalogue", e);
        }
    }

    private void loadPortraits() {
        try {
            String[] names = activity.getAssets().list("crew");
            if (names != null) {
                for (String name : names) {
                    try (InputStream input = activity.getAssets().open("crew/" + name)) {
                        Bitmap image = BitmapFactory.decodeStream(input);
                        if (image != null) portraits.add(image);
                    }
                }
            }
        } catch (IOException ignored) {
            // A missing portrait leaves an empty visor.
        }
        Collections.shuffle(portraits, new Random(crewSeed));
    }

    void save(Bundle state) {
        state.putInt("world", selected);
        state.putInt("theme", theme);
        state.putInt("expression", expression);
        state.putBoolean("overview", overview);
        state.putFloat("sceneTime", time);
        state.putFloat("expressionAt", expressionAt);
        state.putFloat("themeAt", themeAt);
        state.putLong("crewSeed", crewSeed);
        state.putInt("pilot", pilot);
        state.putFloat("launchAt", launchAt);
        state.putFloat("nextLaunch", nextLaunch);
    }

    World world() { return worlds.get(selected); }
    int theme() { return theme; }
    boolean overview() { return overview; }

    void setRunning(boolean running) {
        this.running = running;
        lastTick = SystemClock.uptimeMillis();
        invalidate();
    }

    void move(int direction) {
        visit((selected + direction + worlds.size()) % worlds.size());
    }

    private void visit(int index) {
        if (index == selected) return;
        selected = index;
        spin = tilt = 0;
        danceAt = -100;
        activity.showWorld(true);
        invalidate();
    }

    void changeFace() {
        expression = (expression + 1) % 4;
        expressionAt = time + 4;
        invalidate();
    }

    void dance() {
        danceAt = time;
        invalidate();
    }

    void toggleZoom() {
        overview = !overview;
        activity.updateZoom();
        invalidate();
    }

    void changeTheme() {
        theme = (theme + 1) % 3;
        themeAt = time + 300;
        activity.updateTheme();
        invalidate();
    }

    @Override protected void onSizeChanged(int w, int h, int oldw, int oldh) {
        width = w / density;
        height = h / density;
        closeRadius = Math.min(width * .25f, height * .30f);
        int columns = width >= 570 ? 7 : width >= 390 ? 5 : 4;
        rows = (worlds.size() + columns - 1) / columns;
        float cell = (width - 24) / columns;
        rowHeight = Math.min(105, height / rows);
        for (int i = 0; i < worlds.size(); i++) {
            World world = worlds.get(i);
            int row = i / columns;
            int column = i % columns;
            int count = Math.min(columns, worlds.size() - row * columns);
            if ((row & 1) != 0) column = count - 1 - column;
            world.x = width / 2 + (column - (count - 1) / 2f) * cell;
            world.y = height / 2 + (row - (rows - 1) / 2f) * rowHeight + (column % 2 - .5f) * 5;
            world.radius = Math.max(1, Math.min(28,
                    Math.min(cell * .31f, (rowHeight - 20) * .33f)) * world.size);
        }
    }

    @Override protected void onDraw(Canvas canvas) {
        super.onDraw(canvas);
        if (width <= 1 || height <= 1) return;
        if (running) tick();
        canvas.save();
        canvas.scale(density, density);
        drawStars(canvas);
        float mix = smooth(zoom);
        drawAstronauts(canvas, mix);
        float age = time - danceAt;
        float envelope = age < DANCE_SECONDS ? sin((float) Math.PI * age / DANCE_SECONDS) : 0;
        float roll = 17 * sin(age * 7.2f) * envelope;
        float bounce = .12f * (1 - cos(age * 13)) * envelope;
        World world = world();
        float r = closeRadius * world.size * (1 - mix * .72f);
        if (mix < 1) {
            if (mix > 0) canvas.saveLayerAlpha(0, 0, width, height, Math.round(255 * (1 - mix)));
            drawWorld(canvas, world, width / 2, height / 2 - r * bounce, r, true, roll, age, false);
            if (mix > 0) canvas.restore();
        }
        if (mix > 0) {
            if (mix < 1) canvas.saveLayerAlpha(0, 0, width, height, Math.round(255 * mix));
            drawOverview(canvas, roll, bounce, age);
            if (mix < 1) canvas.restore();
        }
        float flightAge = time - launchAt;
        if (flightAge >= 0 && flightAge < FLIGHT_SECONDS) {
            float radius = lerp(r, world.radius, mix);
            float tx = lerp(width / 2, world.x, mix);
            float ty = lerp(height / 2, world.y, mix) - radius * bounce;
            drawRocket(canvas, tx, ty, radius, flightAge);
        }
        canvas.restore();
        if (running) postInvalidateOnAnimation();
    }

    private void tick() {
        long now = SystemClock.uptimeMillis();
        float elapsed = Math.min(.25f, (now - lastTick) / 1000f);
        lastTick = now;
        time += elapsed;
        spin = (spin + elapsed * .4f) % TAU;
        zoom = Math.max(0, Math.min(1, zoom + (overview ? 1 : -1) * elapsed / .32f));
        if (time >= expressionAt) {
            expression = (expression + 1) % 4;
            expressionAt = time + 4;
        }
        if (time >= themeAt) changeTheme();
        if (time >= nextLaunch) {
            launchAt = nextLaunch;
            nextLaunch += interval();
            pilot++;
        }
    }

    private float interval() { return 15 + random.nextFloat() * 5; }

    private void drawStars(Canvas canvas) {
        fill(theme == 0 ? 0x7bdce4ff : theme == 1 ? 0x64638db7 : 0x718e6827);
        for (float[] star : stars) {
            canvas.drawCircle(star[0] * width, star[1] * height, star[2], paint);
        }
    }

    private void drawOverview(Canvas canvas, float roll, float bounce, float age) {
        stroke(theme == 0 ? 0x8baebdff : 0x77535d7c, 1.4f);
        paint.setPathEffect(dotted);
        for (int i = 1; i < worlds.size(); i++) {
            World previous = worlds.get(i - 1), next = worlds.get(i);
            canvas.drawLine(previous.x, previous.y, next.x, next.y, paint);
        }
        paint.setPathEffect(null);
        for (int i = 0; i < worlds.size(); i++) {
            World world = worlds.get(i);
            boolean active = i == selected;
            float y = world.y - (active ? world.radius * bounce : 0);
            drawWorld(canvas, world, world.x, y, world.radius, active, active ? roll : 0, age, true);
            if (active) {
                canvas.save();
                canvas.translate(world.x, y - world.radius - 4);
                polygon(canvas, GOLD, 0, 0, -7, -8, -3, -8, -3, -13, 3, -13, 3, -8, 7, -8);
                canvas.restore();
            }
            fill(INK);
            paint.setTextSize(10);
            float half = world.labelWidth(paint) / 2 + 3;
            float label = world.y + world.radius + 3;
            canvas.drawRoundRect(world.x - half, label, world.x + half, label + 13, 4, 4, paint);
            fill(CREAM);
            paint.setTextAlign(Paint.Align.CENTER);
            canvas.drawText(world.name, world.x, label + 9.8f, paint);
        }
    }

    private void drawWorld(Canvas canvas, World world, float x, float y, float r, boolean active,
                           float roll, float age, boolean mini) {
        if (r < 1) return;
        if (active && age >= 0 && age < DANCE_SECONDS) {
            int alpha = Math.round(255 * Math.min(1, Math.min(age * 5, (DANCE_SECONDS - age) * 4)));
            for (int i = 0; i < 8; i++) {
                float angle = i * TAU / 8 + age * .8f;
                float distance = r + (mini ? 6 : 16);
                sparkle(canvas, x + cos(angle) * distance, y + sin(angle) * distance,
                        mini ? 2.5f : 5, (i % 2 == 0 ? GOLD : LILAC) & 0xffffff | alpha << 24);
            }
        }
        canvas.save();
        canvas.translate(x, y);
        canvas.rotate(roll);
        canvas.scale(r, r);
        if (world.rings != 0) {
            canvas.save();
            canvas.rotate(world.name.equals("Uranus") ? -64 : -19);
            stroke(world.ring, .14f);
            canvas.drawOval(-1.43f, -.43f, 1.43f, .43f, paint);
            if (!mini && world.rings == 1) {
                stroke(world.light, .05f);
                canvas.drawOval(-1.57f, -.49f, 1.57f, .49f, paint);
            }
            canvas.restore();
        }
        fill(world.mid);
        paint.setShader(world.gradient);
        canvas.drawOval(-1, -world.shape, 1, world.shape, paint);
        paint.setShader(null);
        drawSurface(canvas, world);
        stroke(active ? CREAM : INK, mini ? .07f : .017f);
        canvas.drawOval(-1, -world.shape, 1, world.shape, paint);
        if (active) drawExpression(canvas);
        canvas.restore();
    }

    private void drawSurface(Canvas canvas, World world) {
        shape.reset();
        shape.addOval(-1, -world.shape, 1, world.shape, Path.Direction.CW);
        canvas.save();
        canvas.clipPath(shape);
        canvas.rotate(tilt);
        if (world.surface.equals("Earth")) {
            float longitude = sin(spin) * .37f;
            canvas.save();
            canvas.translate(longitude, 0);
            fill(world.light);
            shape.reset();
            shape.moveTo(-.92f, -.36f);
            shape.cubicTo(-.5f, -.94f, -.05f, -.65f, -.05f, -.4f);
            shape.lineTo(-.28f, -.22f);
            shape.cubicTo(-.44f, -.15f, -.10f, .04f, -.18f, .21f);
            shape.lineTo(-.42f, .71f);
            shape.cubicTo(-.66f, .55f, -.46f, .09f, -.74f, -.02f);
            shape.close();
            canvas.drawPath(shape, paint);
            canvas.drawOval(.28f, -.48f, .93f, -.06f, paint);
            canvas.drawOval(.42f, -.25f, .69f, .36f, paint);
            canvas.restore();
        } else if (world.surface.equals("Bands") || world.surface.equals("Jupiter") || world.surface.equals("Sun")) {
            for (int i = 0; i < 5; i++) {
                float y = -.8f + i * .32f;
                stroke((i % 2 == 0 ? world.light : world.dark) & 0xffffff | 0x68000000,
                        theme == 2 ? .06f : .105f);
                shape.reset();
                shape.moveTo(-1, y);
                shape.cubicTo(-.42f, y + .21f + .08f * sin(spin + i), .48f, y - .12f, 1, y + .04f);
                canvas.drawPath(shape, paint);
            }
            if (world.surface.equals("Jupiter")) {
                fill(0xc6a74c40);
                canvas.drawOval(.29f + .2f * sin(spin), .36f, .64f + .2f * sin(spin), .53f, paint);
            }
        } else {
            fill(world.dark & 0xffffff | 0x58000000);
            for (int i = 0; i < 5; i++) {
                float angle = i * 2.39f + spin;
                canvas.drawCircle(.73f * cos(angle), .68f * sin(angle), .08f + i * .015f, paint);
            }
        }
        canvas.restore();
    }

    private void drawExpression(Canvas canvas) {
        for (int side : new int[]{-1, 1}) {
            float x = side * .25f;
            fill(0xbbf58fa3);
            canvas.drawOval(x * 1.44f - .07f, .055f, x * 1.44f + .07f, .135f, paint);
            if (expression == 3) {
                stroke(INK, .042f);
                canvas.drawArc(x - .085f, -.15f, x + .085f, -.018f, 12, 156, false, paint);
            } else {
                fill(INK);
                canvas.drawOval(x - .072f, -.171f, x + .072f, .009f, paint);
                fill(CREAM);
                canvas.drawCircle(x - .02f, -.11f, .021f, paint);
                if (expression == 2) {
                    stroke(INK, .032f);
                    canvas.drawLine(x - .07f, -.205f + side * .027f, x + .07f, -.205f - side * .027f, paint);
                }
            }
        }
        if (expression == 1) {
            fill(INK);
            canvas.drawOval(-.08f, .065f, .08f, .245f, paint);
        } else {
            stroke(INK, .042f);
            if (expression == 0) canvas.drawArc(-.12f, .025f, .12f, .22f, 9, 162, false, paint);
            if (expression == 2) {
                canvas.drawArc(-.11f, .11f, .11f, .28f, 198, 144, false, paint);
                fill(BLUE);
                canvas.drawOval(.23f, .015f, .28f, .125f, paint);
            }
            if (expression == 3) canvas.drawOval(-.047f, .108f, .047f, .173f, paint);
        }
    }

    private void drawAstronauts(Canvas canvas, float mix) {
        int turn = (int) (time / 10) * 3;
        float closeScale = Math.max(.62f, Math.min(1.05f, height / 385));
        float mapScale = Math.max(.35f, Math.min(.58f, (rowHeight - 24) / 135));
        float scale = lerp(closeScale, mapScale, mix);
        for (int i = 0; i < 3; i++) {
            float phase = time * (.32f + .034f * i) + i * 1.95f;
            float x = width * ((i == 0 ? .14f : i == 1 ? .86f : .5f) + (i == 2 ? .22f : .045f) * sin(phase));
            float y = height * ((i == 0 ? .25f : i == 1 ? .40f : .86f) + .07f * cos(phase * 1.34f));
            float lane = rows == 4 ? i - 1 : rows == 3 ? i == 0 ? -.5f : .5f : 0;
            float mapX = width * (.23f + .27f * i + .09f * sin(phase));
            float mapY = height / 2 + lane * rowHeight + 8 + 3 * cos(phase * 1.34f);
            canvas.save();
            canvas.translate(lerp(x, mapX, mix), lerp(y, mapY, mix));
            canvas.rotate(20 * sin(phase));
            canvas.scale(scale, scale);
            int accent = SUIT_COLORS[i];
            box(canvas, accent, -17, -1, 17, 18, 5);
            oval(canvas, SUIT, -21, 2, -9, 12);
            oval(canvas, SUIT, 9, 1, 21, 11);
            oval(canvas, SUIT, -11, 13, -1, 27);
            oval(canvas, SUIT, 1, 13, 11, 27);
            box(canvas, SUIT, -10, -3, 10, 20, 5);
            box(canvas, accent, -4, 6, 4, 12, 2);
            oval(canvas, SUIT, -16, -26, 16, 6);
            visor(canvas, 0, -10, 12.8f, turn + i);
            canvas.restore();
        }
    }

    private void drawRocket(Canvas canvas, float x, float y, float radius, float age) {
        float rx = radius + 28, ry = Math.max(24, radius * .55f + 16);
        flightPoint(rocketPoint, age, x, y, rx, ry);
        flightPoint(rocketAhead, age + .01f, x, y, rx, ry);
        canvas.save();
        canvas.translate(rocketPoint.x, rocketPoint.y);
        canvas.rotate((float) Math.toDegrees(Math.atan2(rocketAhead.y - rocketPoint.y, rocketAhead.x - rocketPoint.x)) + 90);
        fill(GOLD);
        canvas.drawOval(-5, 18, 5, 34 + sin(time * 42) * 3, paint);
        polygon(canvas, CORAL, -8, 5, -16, 22, -4, 17, 4, 17, 16, 22, 8, 5);
        box(canvas, SUIT, -11, -18, 11, 20, 10);
        polygon(canvas, CORAL, -9, -14, 0, -27, 9, -14);
        visor(canvas, 0, -3, 8, pilot);
        canvas.restore();
    }

    private static void flightPoint(PointF point, float at, float x, float y, float rx, float ry) {
        float gate = x - rx;
        if (at < 1.45f) {
            float t = at / 1.45f;
            point.set(curve(-46, gate, gate, t), curve(y - 55, y - 36, y, t));
        } else if (at <= 5.15f) {
            float angle = (float) Math.PI - TAU * (at - 1.45f) / 3.7f;
            point.set(x + rx * cos(angle), y + ry * sin(angle));
        } else {
            float t = (at - 5.15f) / 1.65f;
            point.set(curve(gate, gate, -46, t), curve(y, y + 45, y + 70, t));
        }
    }

    private void visor(Canvas canvas, float x, float y, float r, int index) {
        oval(canvas, BLUE, x - r, y - r, x + r, y + r);
        if (portraits.isEmpty() || index < 0) return;
        canvas.save();
        shape.reset();
        shape.addCircle(x, y, r - .8f, Path.Direction.CW);
        canvas.clipPath(shape);
        rect.set(x - r, y - r, x + r, y + r);
        fill(Color.WHITE);
        canvas.drawBitmap(portraits.get(index % portraits.size()), null, rect, paint);
        canvas.restore();
    }

    private void sparkle(Canvas canvas, float x, float y, float r, int color) {
        fill(color);
        canvas.drawOval(x - r, y - r / 4, x + r, y + r / 4, paint);
        canvas.drawOval(x - r / 4, y - r, x + r / 4, y + r, paint);
    }

    private void box(Canvas canvas, int color, float l, float t, float r, float b, float corner) {
        fill(color);
        canvas.drawRoundRect(l, t, r, b, corner, corner, paint);
        stroke(INK, 1.6f);
        canvas.drawRoundRect(l, t, r, b, corner, corner, paint);
    }

    private void oval(Canvas canvas, int color, float l, float t, float r, float b) {
        fill(color);
        canvas.drawOval(l, t, r, b, paint);
        stroke(INK, 1.6f);
        canvas.drawOval(l, t, r, b, paint);
    }

    private void polygon(Canvas canvas, int color, float... points) {
        shape.reset();
        shape.moveTo(points[0], points[1]);
        for (int i = 2; i < points.length; i += 2) shape.lineTo(points[i], points[i + 1]);
        shape.close();
        fill(color);
        canvas.drawPath(shape, paint);
        stroke(INK, 1.5f);
        canvas.drawPath(shape, paint);
    }

    private void fill(int color) {
        paint.setColor(color);
        paint.setStyle(Paint.Style.FILL);
    }

    private void stroke(int color, float width) {
        paint.setColor(color);
        paint.setStyle(Paint.Style.STROKE);
        paint.setStrokeWidth(width);
        paint.setStrokeCap(Paint.Cap.ROUND);
        paint.setStrokeJoin(Paint.Join.ROUND);
    }

    @Override public boolean onTouchEvent(MotionEvent event) {
        float x = event.getX() / density, y = event.getY() / density;
        switch (event.getActionMasked()) {
            case MotionEvent.ACTION_DOWN -> { touchX = x; touchY = y; }
            case MotionEvent.ACTION_MOVE -> {
                if (!overview) {
                    spin += (x - touchX) * .035f;
                    tilt = Math.max(-75, Math.min(75, tilt + (y - touchY) * .8f));
                    touchX = x;
                    touchY = y;
                }
            }
            case MotionEvent.ACTION_UP -> {
                if (overview && Math.hypot(x - touchX, y - touchY) < 12) {
                    for (int i = 0; i < worlds.size(); i++) {
                        World world = worlds.get(i);
                        if (Math.hypot(x - world.x, y - world.y) <= world.radius + 10) {
                            visit(i);
                            performClick();
                            break;
                        }
                    }
                }
            }
            default -> {}
        }
        return true;
    }

    @Override public boolean performClick() { return super.performClick(); }

    private static float sin(float x) { return (float) Math.sin(x); }
    private static float cos(float x) { return (float) Math.cos(x); }
    private static float lerp(float a, float b, float t) { return a + (b - a) * t; }
    private static float curve(float a, float b, float c, float t) { return lerp(lerp(a, b, t), lerp(b, c, t), t); }
    private static float smooth(float t) { return t * t * (3 - 2 * t); }

    static final class World {
        final String name, kind, fact, surface;
        final int dark, mid, light, rings, ring;
        final float size, shape;
        final RadialGradient gradient;
        float x, y, radius;
        private float textWidth;

        World(JSONObject json) throws JSONException {
            name = json.getString("name");
            kind = json.getString("kind");
            fact = json.getString("fact");
            surface = json.getString("surface");
            JSONArray colors = json.getJSONArray("colors");
            dark = Color.parseColor(colors.getString(0));
            mid = Color.parseColor(colors.getString(1));
            light = Color.parseColor(colors.getString(2));
            rings = json.optInt("rings");
            ring = (light & 0xffffff) | 0xe8000000;
            size = (float) json.getDouble("size");
            shape = (float) json.optDouble("shape", 1);
            int highlight = surface.equals("Earth") ? 0xff91cef2 : light;
            gradient = new RadialGradient(-.33f, -.37f, 1.45f,
                    new int[]{highlight, mid, dark}, new float[]{0, .57f, 1}, Shader.TileMode.CLAMP);
        }

        float labelWidth(Paint paint) {
            if (textWidth == 0) textWidth = paint.measureText(name);
            return textWidth;
        }
    }
}
