package com.gabbiuniverse;

import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;

final class ControlIcon {
    static final int BACK = 0, NEXT = 1, FACE = 2, DANCE = 3, OVERVIEW = 4, CLOSE_UP = 5, SOUND = 6, MUTED = 7;
    private static final Bitmap[] IMAGES = new Bitmap[8];
    private final int icon;
    private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);

    ControlIcon(int icon) {
        this.icon = icon;
        paint.setColor(0xfff4ebff);
        paint.setStyle(Paint.Style.STROKE);
        paint.setStrokeWidth(1.8f);
        paint.setStrokeCap(Paint.Cap.ROUND);
        paint.setStrokeJoin(Paint.Join.ROUND);
    }

    static Bitmap image(int icon) {
        if (IMAGES[icon] == null) {
            Bitmap image = Bitmap.createBitmap(96, 96, Bitmap.Config.ARGB_8888);
            Canvas canvas = new Canvas(image);
            canvas.scale(4, 4);
            new ControlIcon(icon).draw(canvas);
            IMAGES[icon] = image;
        }
        return IMAGES[icon];
    }

    private void draw(Canvas canvas) {
        switch (icon) {
            case BACK -> line(canvas, 15, 5, 8, 12, 15, 19);
            case NEXT -> line(canvas, 9, 5, 16, 12, 9, 19);
            case FACE -> {
                canvas.drawCircle(12, 12, 8.2f, paint);
                canvas.drawPoint(9, 10, paint);
                canvas.drawPoint(15, 10, paint);
                canvas.drawArc(8.5f, 9.5f, 15.5f, 16.5f, 15, 150, false, paint);
            }
            case DANCE -> {
                canvas.drawCircle(13, 4.5f, 1.6f, paint);
                line(canvas, 5, 8, 9, 11, 12, 8, 16, 9, 19, 5);
                line(canvas, 12, 8, 11, 14, 7, 17, 5, 21);
                line(canvas, 11, 14, 16, 16, 19, 19);
            }
            case OVERVIEW -> {
                canvas.drawCircle(12, 12, 2.5f, paint);
                canvas.save();
                canvas.rotate(-27, 12, 12);
                canvas.drawOval(2.5f, 6.5f, 21.5f, 17.5f, paint);
                canvas.restore();
                canvas.drawCircle(18.5f, 5.5f, 1.5f, paint);
            }
            case CLOSE_UP -> {
                canvas.drawCircle(10, 10, 6, paint);
                line(canvas, 14.5f, 14.5f, 20, 20);
                line(canvas, 7.5f, 10, 12.5f, 10);
                line(canvas, 10, 7.5f, 10, 12.5f);
            }
            default -> {
                line(canvas, 3, 9, 7, 9, 11, 5, 11, 19, 7, 15, 3, 15, 3, 9);
                if (icon == MUTED) {
                    line(canvas, 15, 9, 21, 15);
                    line(canvas, 21, 9, 15, 15);
                } else {
                    canvas.drawArc(8, 7, 18, 17, -55, 110, false, paint);
                    canvas.drawArc(6, 4, 22, 20, -50, 100, false, paint);
                }
            }
        }
    }

    private void line(Canvas canvas, float... coordinates) {
        Path path = new Path();
        path.moveTo(coordinates[0], coordinates[1]);
        for (int i = 2; i < coordinates.length; i += 2) path.lineTo(coordinates[i], coordinates[i + 1]);
        canvas.drawPath(path, paint);
    }

}
