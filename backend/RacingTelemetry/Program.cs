using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using R3E;
using Fleck;
using System.Text.Json;
using System.Diagnostics;

var clients = new List<IWebSocketConnection>();
var server = new WebSocketServer("ws://0.0.0.0:8081");

server.Start(socket =>
{
    socket.OnOpen = () => { Console.WriteLine("Клиент подключился!"); clients.Add(socket); };
    socket.OnClose = () => { Console.WriteLine("Клиент отключился!"); clients.Remove(socket); };
    socket.OnError = (ex) => Console.WriteLine($"Ошибка WebSocket: {ex.Message}");
});

// Выделяем буфер один раз — не аллоцируем каждый цикл
int structSize = Marshal.SizeOf<R3E.DataDefinitions.Shared>();
byte[] buffer = new byte[structSize];
GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);

// Для точного таймера вместо Thread.Sleep
var stopwatch = Stopwatch.StartNew();
long targetMs = 0;
const int intervalMs = 16; // ~60fps

try
{
    while (true)
    {
        // Точный таймер: ждём до следующего фрейма
        targetMs += intervalMs;
        long waitMs = targetMs - stopwatch.ElapsedMilliseconds;
        if (waitMs > 1) Thread.Sleep((int)waitMs - 1);
        while (stopwatch.ElapsedMilliseconds < targetMs) { /* spin wait последние <1ms */ }

        if (clients.Count == 0) continue;

        try
        {
            using var mmf = MemoryMappedFile.OpenExisting("$R3E");
            using var accessor = mmf.CreateViewAccessor();

            accessor.ReadArray(0, buffer, 0, structSize);

            var data = Marshal.PtrToStructure<R3E.DataDefinitions.Shared>(handle.AddrOfPinnedObject());

            string tireFront = TelemetryConverter.GetTireCompoundName(data.TireTypeFront, data.TireSubtypeFront);
            string tireRear = TelemetryConverter.GetTireCompoundName(data.TireTypeRear, data.TireSubtypeRear);
            float frontRightTemp = (data.TireTemp.FrontRight.CurrentTemp.Left +
                                    data.TireTemp.FrontRight.CurrentTemp.Center +
                                    data.TireTemp.FrontRight.CurrentTemp.Right) / 3f;

            var telemetry = new
            {
                SpeedKmh = data.CarSpeed * 3.6f,
                EngineRpm = data.EngineRps * 60 / (2 * Math.PI),
                MaxEngineRpm = data.MaxEngineRps * 60 / (2 * Math.PI),
                Gear = data.Gear,
                TireFront = tireFront,
                TireRear = tireRear,
                FrontRightTireTemp = frontRightTemp
            };

            string json = JsonSerializer.Serialize(telemetry);

            // Отправляем асинхронно, не блокируя цикл
            foreach (var client in clients.ToList())
            {
                _ = Task.Run(() =>
                {
                    try { client.Send(json); }
                    catch { clients.Remove(client); }
                });
            }
        }
        catch (FileNotFoundException)
        {
            // Игра не запущена — молчим, не спамим консоль
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
    }
}
finally
{
    handle.Free();
}
