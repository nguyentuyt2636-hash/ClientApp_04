using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;

const int port = 5000;
var prices = new ConcurrentDictionary<string, decimal>
{
    ["VNM"] = 72000m,
    ["FPT"] = 135000m,
    ["VCB"] = 91000m,
    ["HPG"] = 28500m,
    ["MWG"] = 61000m
};

var clients = new ConcurrentDictionary<Guid, StreamWriter>();
var listener = new TcpListener(IPAddress.Any, port);
listener.Start();

Console.WriteLine($"Server đang lắng nghe tại 127.0.0.1:{port} ...");

_ = Task.Run(async () =>
{
    var random = new Random();
    string[] codes = prices.Keys.ToArray();

    while (true)
    {
        await Task.Delay(2000);
        if (clients.IsEmpty)
            continue;

        string ma = codes[random.Next(codes.Length)];
        decimal step = random.Next(-3, 4) * 500m;
        decimal giaMoi = prices.AddOrUpdate(
            ma,
            10000m,
            (_, giaCu) => Math.Max(1000m, giaCu + step)
        );

        string updateLine = string.Create(
            CultureInfo.InvariantCulture,
            $"UPDATE|{ma}|{giaMoi}"
        );

        foreach (var entry in clients)
        {
            try
            {
                await entry.Value.WriteLineAsync(updateLine);
                await entry.Value.FlushAsync();
            }
            catch
            {
                if (clients.TryRemove(entry.Key, out StreamWriter? deadWriter))
                    deadWriter.Dispose();
            }
        }

        Console.WriteLine($"Đã gửi: {updateLine}");
    }
});

while (true)
{
    TcpClient tcpClient = await listener.AcceptTcpClientAsync();
    _ = HandleClientAsync(tcpClient, prices, clients);
}

static async Task HandleClientAsync(
    TcpClient tcpClient,
    ConcurrentDictionary<string, decimal> prices,
    ConcurrentDictionary<Guid, StreamWriter> clients)
{
    Guid clientId = Guid.NewGuid();
    string clientName = tcpClient.Client.RemoteEndPoint?.ToString() ?? clientId.ToString();

    try
    {
        using NetworkStream stream = tcpClient.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true);
        var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true);

        clients[clientId] = writer;

        string snapshotBody = string.Join(
            ";",
            prices.Select(p => string.Create(CultureInfo.InvariantCulture, $"{p.Key},{p.Value}"))
        );
        await writer.WriteLineAsync($"SNAPSHOT|{snapshotBody}");
        await writer.FlushAsync();

        Console.WriteLine($"Client kết nối: {clientName}");

        while (true)
        {
            string? line = await reader.ReadLineAsync();
            if (line == null)
                break;

            if (line.StartsWith("HELLO|"))
            {
                clientName = line["HELLO|".Length..].Trim();
                Console.WriteLine($"Tên Client đăng ký: {clientName}");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Lỗi với Client {clientName}: {ex.Message}");
    }
    finally
    {
        if (clients.TryRemove(clientId, out StreamWriter? writer))
            writer.Dispose();
        tcpClient.Close();
        Console.WriteLine($"Client đã ngắt: {clientName}");
    }
}
