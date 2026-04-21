using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SkiaSharp.Views.Desktop;
using SkiaSharp.Views.WPF;
using SkiaSharp;
using TelemetryApp.Core;
using TelemetryApp.Profiles;

namespace TelemetryApp;

public partial class MainWindow : Window
{
    private readonly SharedMemoryReader _reader = new();
    private readonly List<IProfile> _profiles;
    private int _profileIndex = 0;
    private TelemetryFrame _frame = TelemetryFrame.Empty;

    // --- Настройка частоты кадров ---
    // Поставь нужное значение. Примеры:
    //   60  — стандарт
    //   120 — если монитор 144hz+
    //   30  — если нужна экономия CPU
    private const int TargetFps = 60;
    private static readonly long FrameTicks = TimeSpan.TicksPerSecond / TargetFps;
    private long _lastRenderTick = 0;

    public MainWindow()
    {
        InitializeComponent();

        _profiles = new List<IProfile>
        {
            new BaseProfile(),
            // new F1Profile(),
            // new NascarProfile(),
        };

        UpdateProfileLabel();

        CompositionTarget.Rendering += OnRenderFrame;
    }

    private void OnRenderFrame(object? sender, EventArgs e)
    {
        long now = DateTime.UtcNow.Ticks;
        if (now - _lastRenderTick < FrameTicks) return;
        _lastRenderTick = now;

        // Фоновый поток уже прочитал данные — просто берём готовое
        _frame = _reader.Latest;
        SkiaCanvas.InvalidateVisual();
    }

    private void OnPaintSurface(object sender, SKPaintGLSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        var size = new SKSize(e.BackendRenderTarget.Width, e.BackendRenderTarget.Height);
        _profiles[_profileIndex].Draw(canvas, size, _frame);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        _profileIndex = (_profileIndex + (e.Delta > 0 ? -1 : 1) + _profiles.Count) % _profiles.Count;
        UpdateProfileLabel();
    }

    private void UpdateProfileLabel() => ProfileLabel.Text = _profiles[_profileIndex].Name;
    private void OnDragWindow(object sender, MouseButtonEventArgs e) => DragMove();
    private void OnClose(object sender, RoutedEventArgs e) => Close();
    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnMaximize(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
            MaximizeButton.Content = "□";
        }
        else
        {
            WindowState = WindowState.Maximized;
            MaximizeButton.Content = "❐";
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        CompositionTarget.Rendering -= OnRenderFrame;
        _reader.Dispose();
        base.OnClosed(e);
    }
}
