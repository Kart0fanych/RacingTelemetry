using SkiaSharp;
using TelemetryApp.Core;

namespace TelemetryApp.Profiles;

/// <summary>
/// Каждый профиль дисциплины реализует этот интерфейс.
/// Draw() вызывается каждый кадр — рисуй всё здесь через canvas.
/// </summary>
public interface IProfile
{
    string Name { get; }
    void Draw(SKCanvas canvas, SKSize size, TelemetryFrame frame);
}
