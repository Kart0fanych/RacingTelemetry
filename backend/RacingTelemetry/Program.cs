using System.IO.MemoryMappedFiles;
using R3E.DataDefinitions; // Проверь, какой namespace в файле R3E.cs
using System.Runtime.InteropServices;
using R3E;


float prevSpeed = -1f;
int prevGear = -2; // -2, чтобы отличать от нейтрали (-1)

string prevTrackName = "";
string prevTireFront = "";
string prevTireRear = "";
while (true)
{
    try
    {
        using (var mmf = MemoryMappedFile.OpenExisting("$R3E"))
        {   
            // 1. Создаем аксессор, через который будем лезть в память
            using (var accessor = mmf.CreateViewAccessor())
            {
                // 2. Считаем размер структуры и готовим буфер
                int size = Marshal.SizeOf(typeof(R3E.DataDefinitions.Shared));
                byte[] buffer = new byte[size];

                // 3. Читаем "сырые" байты из памяти в наш буфер
                accessor.ReadArray(0, buffer, 0, size);

                // 4. Магия маршалинга: превращаем байты в красивую структуру
                GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
                R3E.DataDefinitions.Shared data;
                try
                {
                    data = (R3E.DataDefinitions.Shared)Marshal.PtrToStructure(
                        handle.AddrOfPinnedObject(), 
                        typeof(R3E.DataDefinitions.Shared)
                    );
                }
                finally
                {
                    handle.Free();
                }
                // 5. Выводим данные
                string currentTireFront = TelemetryConverter.GetTireCompoundName(data.TireTypeFront, data.TireSubtypeFront);
                string currentTireRear = TelemetryConverter.GetTireCompoundName(data.TireTypeRear, data.TireSubtypeRear);
                Console.Clear();
                Console.WriteLine("=== RaceRoom Telemetry ===");
                if (currentTireFront != prevTireFront || currentTireRear != prevTireRear)
                    {
                        Console.WriteLine($"Тип передних шин: {currentTireFront}, Тип задних шин: {currentTireRear}   ");
                        prevTireFront = currentTireFront;
                        prevTireRear = currentTireRear;
                    }
                else                {
                    Console.WriteLine($"Тип передних шин: {currentTireFront}, Тип задних шин: {currentTireRear}   ");
                }
                Console.WriteLine($"Скорость: {data.CarSpeed * 3.6:F1} км/ч");
                Console.WriteLine($"Обороты: {data.EngineRps * 60 / (2 * Math.PI):F0} RPM");
            }
        }
    }
    catch (FileNotFoundException)
    {
        Console.WriteLine("Жду запуска игры и выхода на трассу...");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ошибка: {ex.Message}");
    }

    Thread.Sleep(100); // Чтобы консоль не мерцала слишком дико
}