using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using MinecraftServerHub.Models;

namespace MinecraftServerHub.Services;

/// <summary>Queries the public Java Edition Server List Ping status protocol (not game memory).</summary>
public sealed class MinecraftServerPinger
{
    public async Task<ServerEntry> PingAsync(ServerEntry source, CancellationToken cancellationToken = default)
    {
        var result = Clone(source);
        var watch = Stopwatch.StartNew();
        try
        {
            using var client = new TcpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            await client.ConnectAsync(source.Host, source.Port, timeout.Token).ConfigureAwait(false);
            await using var stream = client.GetStream();

            // Handshake: protocol 767 (1.21.1), next state = status. The status handshake
            // is widely accepted across Java versions; the query does not log into the server.
            using var handshakeData = new MemoryStream();
            WriteVarInt(handshakeData, 0);
            WriteVarInt(handshakeData, 767);
            var hostBytes = Encoding.UTF8.GetBytes(source.Host);
            WriteVarInt(handshakeData, hostBytes.Length);
            handshakeData.Write(hostBytes, 0, hostBytes.Length);
            handshakeData.WriteByte((byte)(source.Port >> 8));
            handshakeData.WriteByte((byte)(source.Port & 0xFF));
            WriteVarInt(handshakeData, 1);
            await WritePacketAsync(stream, handshakeData.ToArray(), timeout.Token).ConfigureAwait(false);

            // Status request packet (packet id 0, empty payload).
            await WritePacketAsync(stream, new byte[] { 0 }, timeout.Token).ConfigureAwait(false);

            var packetLength = await ReadVarIntAsync(stream, timeout.Token).ConfigureAwait(false);
            if (packetLength <= 0 || packetLength > 2_000_000) throw new IOException("Invalid status packet length.");
            var packet = await ReadExactlyAsync(stream, packetLength, timeout.Token).ConfigureAwait(false);
            using var packetStream = new MemoryStream(packet);
            var packetId = ReadVarInt(packetStream);
            if (packetId != 0) throw new IOException("Unexpected response from server.");
            var jsonLength = ReadVarInt(packetStream);
            if (jsonLength < 0 || jsonLength > packetStream.Length - packetStream.Position) throw new IOException("Invalid status JSON length.");
            var jsonBytes = new byte[jsonLength];
            _ = packetStream.Read(jsonBytes, 0, jsonBytes.Length);
            using var doc = JsonDocument.Parse(jsonBytes);
            var root = doc.RootElement;

            result.Status = "Online";
            result.Version = GetString(root, "version", "name") ?? "Unknown";
            result.OnlinePlayers = GetInt(root, "players", "online");
            result.MaxPlayers = GetInt(root, "players", "max");
            if (root.TryGetProperty("description", out var description)) result.Motd = FlattenText(description);
            result.LatencyMs = watch.ElapsedMilliseconds;
            result.LastChecked = DateTime.Now;
        }
        catch (OperationCanceledException)
        {
            result.Status = "Timeout";
            result.Motd = "Server did not respond within 5 seconds.";
            result.LatencyMs = null;
            result.LastChecked = DateTime.Now;
        }
        catch (Exception ex)
        {
            result.Status = "Offline";
            result.Motd = ex.Message.Length > 120 ? ex.Message[..120] : ex.Message;
            result.LatencyMs = null;
            result.OnlinePlayers = null;
            result.MaxPlayers = null;
            result.LastChecked = DateTime.Now;
        }
        return result;
    }

    private static ServerEntry Clone(ServerEntry s) => new()
    {
        Id = s.Id, Name = s.Name, Host = s.Host, Port = s.Port, Kind = s.Kind, Group = s.Group,
        Status = s.Status, OnlinePlayers = s.OnlinePlayers, MaxPlayers = s.MaxPlayers,
        Version = s.Version, Motd = s.Motd, LatencyMs = s.LatencyMs, LastChecked = s.LastChecked
    };

    private static string? GetString(JsonElement root, string parent, string child)
    {
        if (root.TryGetProperty(parent, out var p) && p.TryGetProperty(child, out var c) && c.ValueKind == JsonValueKind.String)
            return c.GetString();
        return null;
    }

    private static int? GetInt(JsonElement root, string parent, string child)
    {
        if (root.TryGetProperty(parent, out var p) && p.TryGetProperty(child, out var c) && c.TryGetInt32(out var value)) return value;
        return null;
    }

    private static string FlattenText(JsonElement element)
    {
        var sb = new StringBuilder();
        AppendText(element, sb);
        return sb.ToString().Trim();
    }

    private static void AppendText(JsonElement element, StringBuilder sb)
    {
        if (element.ValueKind == JsonValueKind.String) { sb.Append(element.GetString()); return; }
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray()) AppendText(child, sb);
            return;
        }
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("text", out var text)) AppendText(text, sb);
            if (element.TryGetProperty("extra", out var extra)) AppendText(extra, sb);
        }
    }

    private static async Task WritePacketAsync(NetworkStream stream, byte[] payload, CancellationToken token)
    {
        using var packet = new MemoryStream();
        WriteVarInt(packet, payload.Length);
        packet.Write(payload, 0, payload.Length);
        var bytes = packet.ToArray();
        await stream.WriteAsync(bytes, token).ConfigureAwait(false);
        await stream.FlushAsync(token).ConfigureAwait(false);
    }

    private static async Task<int> ReadVarIntAsync(Stream stream, CancellationToken token)
    {
        var numRead = 0;
        var result = 0;
        while (true)
        {
            var one = new byte[1];
            var read = await stream.ReadAsync(one, token).ConfigureAwait(false);
            if (read == 0) throw new EndOfStreamException("Server closed the connection.");
            var value = one[0];
            result |= (value & 0x7F) << (7 * numRead);
            numRead++;
            if (numRead > 5) throw new IOException("VarInt is too large.");
            if ((value & 0x80) != 0) continue;
            return result;
        }
    }

    private static int ReadVarInt(Stream stream)
    {
        var numRead = 0;
        var result = 0;
        while (true)
        {
            var read = stream.ReadByte();
            if (read < 0) throw new EndOfStreamException();
            result |= (read & 0x7F) << (7 * numRead);
            numRead++;
            if (numRead > 5) throw new IOException("VarInt is too large.");
            if ((read & 0x80) == 0) return result;
        }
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
