namespace TelemetryApp.Core;

/// <summary>
/// Struct — копируется по значению, никаких аллокаций на heap.
/// Шины индексируются: 0=FL, 1=FR, 2=RL, 3=RR
/// </summary>
public struct TelemetryFrame
{
    // --- Движение ---
    public float SpeedKmh;
    public int   Gear;
    public int   NumGears;

    // --- Двигатель ---
    public float EngineRpm;
    public float MaxEngineRpm;
    public float UpshiftRpm;

    // --- Педали (0.0 – 1.0) ---
    public float Throttle;
    public float Brake;
    public float Clutch;

    // --- Руль (-1.0 – 1.0) ---
    public float Steer;

    // --- Топливо ---
    public float FuelLeft;
    public float FuelCapacity;
    public float FuelPerLap;

    // --- Шины FL/FR/RL/RR (inline, без массивов) ---
    public float TireTempFL, TireTempFR, TireTempRL, TireTempRR;
    public float TireWearFL, TireWearFR, TireWearRL, TireWearRR;
    public float TirePressFL, TirePressFR, TirePressRL, TirePressRR;
    public float BrakeTempFL, BrakeTempFR, BrakeTempRL, BrakeTempRR;

    // --- G-силы ---
    public float GForceX;
    public float GForceY;
    public float GForceZ;

    // --- Электроника ---
    public int   DrsState;
    public float BatterySoC;
    public int   TcSetting;
    public int   AbsSetting;

    // --- Гонка ---
    public int   Position;
    public int   CompletedLaps;
    public float LapTimeCurrentSelf;
    public float LapTimeBestSelf;
    public float TimeDeltaFront;
    public float TimeDeltaBehind;

    // --- Сессия ---
    public float SessionTimeRemaining;
    public int   PitWindowStatus;

    // Диагностика
    public DateTime ReadTimestamp;

    public static readonly TelemetryFrame Empty = default;
}
