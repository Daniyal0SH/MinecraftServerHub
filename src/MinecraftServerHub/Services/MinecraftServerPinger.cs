using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using MinecraftServerHub.Models;

namespace MinecraftServerHub.Services;

/// <summary>Reads the public Java Edition Server List Ping response only.</summary>
public sealed class MinecraftServerPinger
{
    public async Task<ServerEntry> PingAsync(ServerEntry source, CancellationToken cancellationToken = default)
    {
        var result = Copy(source);
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            using var client = new TcpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            await client.ConnectAsync(source.Host, source.Port, timeout.Token).ConfigureAwait(false);
            await using var stream = client.GetStream();

            using var handshake = new MemoryStream();
            WriteVarInt(handshake, 0);
            WriteVarInt(handshake, 767);
            var host = Encoding.UTF8.GetBytes(source.Host);
            WriteVarInt(handshake, host.Length);
            handshake.Write(host, 0, host.Length);
            handshake.WriteByte((byte)(source.Port >> 8));
            handshake.WriteByte((byte)(source.Port & 0xFF));
            WriteVarInt(handshake, 1);
            await WritePacketAsync(stream, handshake.ToArray(), timeout.Token).ConfigureAwait(false);
            await WritePacketAsync(stream, new byte[] { 0 }, timeout.Token).ConfigureAwait(false);

            var packetLength = await ReadVarIntAsync(stream, timeout.Token).ConfigureAwait(false);
            if (packetLength <= 0 || packetLength > 2_000_000) throw new IOException("Invalid status packet length.");
            var packet = await ReadExactlyAsync(stream, packetLength, timeout.Token).ConfigureAwait(false);
            using var packetStream = new MemoryStream(packet);
            if (ReadVarInt(packetStream) != 0) throw new IOException("Unexpected status response.");
            var jsonLength = ReadVarInt(packetStream);
            if (jsonLength < 0 || jsonLength > packetStream.Length - packetStream.Position) throw new IOException("Invalid status JSON length.");
            var json = new byte[jsonLength];
            _ = packetStream.Read(json, 0, json.Length);
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            result.IsOnline = true;
            result.Version = GetString(root, "version", "name") ?? "Unknown";
            result.OnlinePlayers = GetInt(root, "players", "online");
            result.MaxPlayers = GetInt(root, "players", "max");
            if (root.TryGetProperty("description", out var description)) result.Motd = FlattenText(description);
            result.LatencyMs = timer.ElapsedMilliseconds;
            result.LastChecked = DateTime.UtcNow;
        }
        catch (OperationCanceledException)
        {
            result.IsOnline = false;
            result.Motd = "Timeout";
            result.LatencyMs = null;
            result.LastChecked = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            result.IsOnline = false;
            result.Motd = ex.Message.Length > 100 ? ex.Message[..100] : ex.Message;
            result.LatencyMs = null;
            result.OnlinePlayers = null;
            result.MaxPlayers = null;
            result.LastChecked = DateTime.UtcNow;
        }
        return result;
    }

    private static ServerEntry Copy(ServerEntry s) => new()
    {
        Id = s.Id, Name = s.Name, Host = s.Host, Port = s.Port, Edition = s.Edition,
        Description = s.Description, Country = s.Country, Version = s.Version, Motd = s.Motd,
        OnlinePlayers = s.OnlinePlayers, MaxPlayers = s.MaxPlayers, LatencyMs = s.LatencyMs,
        IsOnline = s.IsOnline, IsFeatured = s.IsFeatured, LastChecked = s.LastChecked
    };

    private static string? GetString(JsonElement root, string parent, string child)
        => root.TryGetProperty(parent, out var p) && p.TryGetProperty(child, out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;

    private static int? GetInt(JsonElement root, string parent, string child)
        => root.TryGetProperty(parent, out var p) && p.TryGetProperty(child, out var c) && c.TryGetInt32(out var value) ? value : null;

    private static string FlattenText(JsonElement element)
    {
        var builder = new StringBuilder();
        AppendText(element, builder);
        return builder.ToString().Trim();
    }

    private static void AppendText(JsonElement element, StringBuilder builder)
    {
        if (element.ValueKind == JsonValueKind.String) { builder.Append(element.GetString()); return; }
        if (element.ValueKind == JsonValueKind.Array) { foreach (var child in element.EnumerateArray()) AppendText(child, builder); return; }
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("text", out var text)) AppendText(text, builder);
            if (element.TryGetProperty("extra", out var extra)) AppendText(extra, builder);
        }
    }

    private static async Task WritePacketAsync(NetworkStream stream, byte[] payload, CancellationToken token)
    {
        using var packet = new MemoryStream();
        WriteVarInt(packet, payload.Length);
        packet.Write(payload, 0, payload.Length);
        await stream.WriteAsync(packet.ToArray(), token).ConfigureAwait(false);
        await stream.FlushAsync(token).ConfigureAwait(false);
    }

    private static async Task<int> ReadVarIntAsync(Stream stream, CancellationToken token)
    {
        var result = 0;
        for (var index = 0; index < 5; index++)
        {
            var one = new byte[1];
            var read = await stream.ReadAsync(one, token).ConfigureAwait(false);
            if (read == 0) throw new EndOfStreamException("Server closed the connection.");
            result |= (one[0] & 0x7F) << (7 * index);
            if ((one[0] & 0x80) == 0) return result;
        }
        throw new IOException("VarInt is too large.");
    }

    private static int ReadVarInt(Stream stream)
    {
        var result = 0;
        for (var index = 0; index < 5; index++)
        {
            var read = stream.ReadByte();
            if (read < 0) throw new EndOfStreamException();
            result |= (read & 0x7F) << (7 * index);
            if ((read & 0x80) == 0) return result;
        }
        throw new IOException("VarInt is too large.");
    }

    private static void WriteVarInt(Stream stream, int value)
    {
        while ((value & 0xFFFFFF80) != 0)
        {
            stream.WriteByte((byte)((value & 0x7F) | 0x80));
            value = (int)((uint)value >> 7);
        }
        stream.WriteByte((byte)value);
    }

    private static async Task<byte[]> ReadExactlyAsync(Stream stream, int length, CancellationToken token)
    {
        var buffer = new byte[length];
        var offset = 0;
        while (offset < length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, length - offset), token).ConfigureAwait(false);
            if (read == 0) throw new EndOfStreamException("Incomplete status response.");
            offset += read;
        }
        return buffer;
    }
}
