using System.Diagnostics;
using System.Windows;

namespace TelemetryApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var self = Process.GetCurrentProcess();

        // Поднимаем приоритет процесса — чтобы не голодал когда RaceRoom жрёт ресурсы
        self.PriorityClass = ProcessPriorityClass.High;

        // i5-8300H: 4 физических ядра, 8 логических (0-7)
        // Пиним дашборд на ядро 3 (логические потоки 6 и 7) — подальше от RaceRoom
        // Маска: 0b11000000 = 0xC0 = 192
        self.ProcessorAffinity = (nint)0b1100_0000;
    }
}
