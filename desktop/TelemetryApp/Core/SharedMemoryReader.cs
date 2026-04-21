using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;

namespace TelemetryApp.Core;

// Устанавливаем точность таймера Windows до 1ms (по умолчанию 15.6ms)
internal static class WinTimer
{
    [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint uPeriod);
    [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint uPeriod);
    public static void Begin() => timeBeginPeriod(1);
    public static void End()   => timeEndPeriod(1);
}

public sealed class SharedMemoryReader : IDisposable
{
    private readonly int _structSize = Marshal.SizeOf<R3E.DataDefinitions.Shared>();
    private readonly byte[] _buffer;
    private readonly GCHandle _handle;

    private MemoryMappedFile?         _mmf;
    private MemoryMappedViewAccessor? _accessor;

    // Struct копируется по значению — volatile гарантирует видимость между потоками
    private TelemetryFrame _latest;
    private readonly object _lock = new();

    public TelemetryFrame Latest
    {
        get { lock (_lock) return _latest; }
    }

    private readonly Thread _thread;
    private volatile bool _running = true;
    private bool _disposed;

    // Целевой интервал: 4ms = 250Hz
    private static readonly long _targetTicks = Stopwatch.Frequency / 60;

    public SharedMemoryReader()
    {
        _buffer = new byte[_structSize];
        _handle = GCHandle.Alloc(_buffer, GCHandleType.Pinned);

        WinTimer.Begin(); // Точность таймера 1ms вместо 15.6ms

        _thread = new Thread(ReadLoop)
        {
            IsBackground = true,
            Name = "TelemetryReader",
            Priority = ThreadPriority.AboveNormal
        };
        _thread.Start();
    }

    private void ReadLoop()
    {
        var sw = Stopwatch.StartNew();
        long nextTick = sw.ElapsedTicks;

        while (_running)
        {
            EnsureConnected();

            if (_accessor is null)
            {
                Thread.Sleep(500);
                nextTick = sw.ElapsedTicks;
                continue;
            }

            try
            {
                _accessor.ReadArray(0, _buffer, 0, _structSize);
                var raw = Marshal.PtrToStructure<R3E.DataDefinitions.Shared>(_handle.AddrOfPinnedObject());
                var frame = Map(raw);
                frame.ReadTimestamp = DateTime.UtcNow;
                lock (_lock) { _latest = frame; }
            }
            catch
            {
                DropConnection();
            }

            // Точное ожидание: Sleep до последних ~1ms, потом spin
            nextTick += _targetTicks;
            long sleepTicks = nextTick - sw.ElapsedTicks - Stopwatch.Frequency / 1000;
            if (sleepTicks > 0)
                Thread.Sleep((int)(sleepTicks * 1000 / Stopwatch.Frequency));
            while (sw.ElapsedTicks < nextTick) { /* spin */ }
        }
    }

    private void EnsureConnected()
    {
        if (_accessor is not null) return;
        try
        {
            _mmf      = MemoryMappedFile.OpenExisting("$R3E");
            _accessor = _mmf.CreateViewAccessor();
        }
        catch { DropConnection(); }
    }

    private void DropConnection()
    {
        _accessor?.Dispose(); _accessor = null;
        _mmf?.Dispose();      _mmf      = null;
        lock (_lock) { _latest = TelemetryFrame.Empty; }
    }

    // Нет аллокаций — всё примитивные типы
    private static TelemetryFrame Map(R3E.DataDefinitions.Shared r) => new()
    {
        SpeedKmh             = r.CarSpeed * 3.6f,
        Gear                 = r.Gear,
        NumGears             = r.NumGears,
        EngineRpm            = r.EngineRps * 9.549297f,
        MaxEngineRpm         = r.MaxEngineRps * 9.549297f,
        UpshiftRpm           = r.UpshiftRps * 9.549297f,
        Throttle             = r.Throttle,
        Brake                = r.Brake,
        Clutch               = r.Clutch,
        Steer                = r.SteerInputRaw,
        FuelLeft             = r.FuelLeft,
        FuelCapacity         = r.FuelCapacity,
        FuelPerLap           = r.FuelPerLap,

        TireTempFL  = Avg(r.TireTemp.FrontLeft),
        TireTempFR  = Avg(r.TireTemp.FrontRight),
        TireTempRL  = Avg(r.TireTemp.RearLeft),
        TireTempRR  = Avg(r.TireTemp.RearRight),
        TireWearFL  = r.TireWear.FrontLeft,
        TireWearFR  = r.TireWear.FrontRight,
        TireWearRL  = r.TireWear.RearLeft,
        TireWearRR  = r.TireWear.RearRight,
        TirePressFL = r.TirePressure.FrontLeft,
        TirePressFR = r.TirePressure.FrontRight,
        TirePressRL = r.TirePressure.RearLeft,
        TirePressRR = r.TirePressure.RearRight,
        BrakeTempFL = r.BrakeTemp.FrontLeft.CurrentTemp,
        BrakeTempFR = r.BrakeTemp.FrontRight.CurrentTemp,
        BrakeTempRL = r.BrakeTemp.RearLeft.CurrentTemp,
        BrakeTempRR = r.BrakeTemp.RearRight.CurrentTemp,

        GForceX              = r.LocalAcceleration.X / 9.81f,
        GForceY              = r.LocalAcceleration.Y / 9.81f,
        GForceZ              = r.LocalAcceleration.Z / 9.81f,
        DrsState             = r.Drs.Equipped,
        BatterySoC           = r.BatterySoC,
        TcSetting            = r.TractionControlSetting,
        AbsSetting           = r.AbsSetting,
        Position             = r.Position,
        CompletedLaps        = r.CompletedLaps,
        LapTimeCurrentSelf   = r.LapTimeCurrentSelf,
        LapTimeBestSelf      = r.LapTimeBestSelf,
        TimeDeltaFront       = r.TimeDeltaFront,
        TimeDeltaBehind      = r.TimeDeltaBehind,
        SessionTimeRemaining = r.SessionTimeRemaining,
        PitWindowStatus      = r.PitWindowStatus,
    };

    private static float Avg(R3E.DataDefinitions.TireTempInformation t)
        => (t.CurrentTemp.Left + t.CurrentTemp.Center + t.CurrentTemp.Right) / 3f;

    public void Dispose()
    {
        if (_disposed) return;
        _running = false;
        _thread.Join(200);
        DropConnection();
        _handle.Free();
        WinTimer.End();
        _disposed = true;
    }
}
