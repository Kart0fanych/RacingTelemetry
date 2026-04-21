using SkiaSharp;
using TelemetryApp.Core;

namespace TelemetryApp.Profiles;

public class BaseProfile : IProfile
{
    public string Name => "Base";

    private long _lastTick = DateTime.UtcNow.Ticks;
    private float _fps = 0;
 // чисто рендер-тест

    // Сглаженные значения — устраняют дискретные прыжки между кадрами
    private float _smoothRpm   = 0;
    private float _smoothSpeed = 0;
    private float _smoothThrottle = 0;
    private float _smoothBrake    = 0;
    private float _smoothClutch   = 0;

    private readonly SKPaint _white  = new() { Color = SKColors.White, IsAntialias = true };
    private readonly SKPaint _green  = new() { Color = new SKColor(0, 255, 80), IsAntialias = true };
    private readonly SKPaint _red    = new() { Color = new SKColor(255, 40, 40), IsAntialias = true };
    private readonly SKPaint _yellow = new() { Color = new SKColor(255, 220, 0), IsAntialias = true };
    private readonly SKPaint _gray   = new() { Color = new SKColor(40, 40, 40) };
    private readonly SKPaint _dim    = new() { Color = new SKColor(80, 80, 80), IsAntialias = true };

    // Кешированные шрифты — не аллоцируем в горячем пути
    private readonly SKFont _fontSmall  = new(SKTypeface.Default, 14)  { Edging = SKFontEdging.SubpixelAntialias };
    private readonly SKFont _fontMedium = new(SKTypeface.Default, 22)  { Edging = SKFontEdging.SubpixelAntialias };
    private readonly SKFont _fontLarge  = new(SKTypeface.Default, 120) { Edging = SKFontEdging.SubpixelAntialias };
    private readonly SKFont _fontGear   = new(SKTypeface.Default, 220) { Edging = SKFontEdging.SubpixelAntialias };
    private readonly SKFont _fontLabel  = new(SKTypeface.Default, 16)  { Edging = SKFontEdging.SubpixelAntialias };

    public void Draw(SKCanvas canvas, SKSize size, TelemetryFrame f)
    {
        float w = size.Width;
        float h = size.Height;

        canvas.Clear(SKColors.Black);

        long now = DateTime.UtcNow.Ticks;
        float delta = (now - _lastTick) / (float)TimeSpan.TicksPerSecond;
        _fps = _fps * 0.9f + 1f / delta * 0.1f;
        _lastTick = now;
        // Сглаживание с учётом реального времени кадра — не зависит от FPS
        float dt = delta; // секунды с прошлого кадра

        // Постоянная времени в секундах: меньше = быстрее реакция, больше = плавнее
        // RPM реагирует быстро (30ms), скорость медленнее (80ms), педали очень быстро (15ms)
        _smoothRpm      = Lerp(_smoothRpm,      f.EngineRpm, dt, 0.030f);
        _smoothSpeed    = Lerp(_smoothSpeed,    f.SpeedKmh,  dt, 0.080f);
        _smoothThrottle = Lerp(_smoothThrottle, f.Throttle,  dt, 0.015f);
        _smoothBrake    = Lerp(_smoothBrake,    f.Brake,     dt, 0.015f);
        _smoothClutch   = Lerp(_smoothClutch,   f.Clutch,    dt, 0.015f);


        double dataAgeMs = (DateTime.UtcNow - f.ReadTimestamp).TotalMilliseconds;
        canvas.DrawText($"{_fps:F0} fps  |  data age: {dataAgeMs:F0}ms", 10, 20, SKTextAlign.Left, _fontSmall, _dim);

        canvas.DrawText($"{(int)_smoothSpeed}", w * 0.5f, h * 0.30f, SKTextAlign.Center, _fontLarge, _white);
        canvas.DrawText("KM/H", w * 0.5f, h * 0.38f, SKTextAlign.Center, _fontMedium, _dim);

        string gearStr = f.Gear switch { -1 => "R", 0 => "N", _ => f.Gear.ToString() };
        canvas.DrawText(gearStr, w * 0.5f, h * 0.62f, SKTextAlign.Center, _fontGear, _yellow);

        DrawRpmBar(canvas, _smoothRpm, f.MaxEngineRpm, f.UpshiftRpm, w, h);
        DrawPedals(canvas, _smoothThrottle, _smoothBrake, _smoothClutch, w, h);
    }

    // Сглаживание независимое от FPS: tau — постоянная времени в секундах
    private static float Lerp(float current, float target, float dt, float tau)
        => current + (target - current) * (1f - MathF.Exp(-dt / tau));

    private void DrawRpmBar(SKCanvas canvas, float rpm, float maxRpm, float upshiftRpm, float w, float h)
    {
        float barX = w * 0.05f;
        float barY = h * 0.70f;
        float barW = w * 0.90f;
        float barH = h * 0.04f;

        canvas.DrawRect(barX, barY, barW, barH, _gray);
        if (maxRpm <= 0) return;

        float pct        = Math.Clamp(rpm / maxRpm, 0f, 1f);
        float upshiftPct = upshiftRpm > 0 ? Math.Clamp(upshiftRpm / maxRpm, 0f, 1f) : 0.9f;

        canvas.DrawRect(barX, barY, barW * pct, barH, pct >= upshiftPct ? _red : _green);
        float upX = barX + barW * upshiftPct;
        canvas.DrawLine(upX, barY - 2, upX, barY + barH + 2, _yellow);
    }

    private void DrawPedals(SKCanvas canvas, float throttle, float brake, float clutch, float w, float h)
    {
        float baseY = h * 0.82f;
        float pedH  = h * 0.12f;
        float pedW  = w * 0.06f;
        float gap   = w * 0.03f;

        DrawPedal(canvas, "T", throttle, w * 0.35f - pedW - gap, baseY, pedW, pedH, _green);
        DrawPedal(canvas, "B", brake,    w * 0.35f,               baseY, pedW, pedH, _red);
        DrawPedal(canvas, "C", clutch,   w * 0.35f + pedW + gap,  baseY, pedW, pedH, _dim);
    }

    private void DrawPedal(SKCanvas canvas, string label, float value, float x, float baseY, float w, float maxH, SKPaint color)
    {
        float filled = maxH * Math.Clamp(value, 0f, 1f);
        canvas.DrawRect(x, baseY, w, maxH, _gray);
        canvas.DrawRect(x, baseY + maxH - filled, w, filled, color);
        canvas.DrawText(label, x + w * 0.5f, baseY + maxH + 18, SKTextAlign.Center, _fontLabel, _dim);
    }
}
