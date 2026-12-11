using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Wauncher.Services;

/// <summary>Extends ClassicCounter's Scaleform loading screen at its setMapInfo callback.</summary>
internal static class LoadingScreenMapLayers
{
    private const string BackgroundInstance = "WaBackgroundContainer";
    private const string LayerInstance = "WaMapLayer";
    private const ushort BackgroundSprite = 13;
    private const ushort BackgroundShape = 12;
    private const ushort PanelSprite = 98;
    private const ushort LayerSprite = 50000;

    public static byte[] Build(byte[] source, IReadOnlyDictionary<string, byte[]> images)
    {
        if (images.Count == 0)
            return source;

        byte[] body = ReadBody(source);
        int prefixSize = ((5 + 4 * (body[0] >> 3) + 7) / 8) + 4;
        var tags = ReadTags(body, prefixSize);
        var shapeTag = tags.Single(t => t.Code == 2 && ReadId(t) == BackgroundShape);
        int bitmapOffset = 2 + RectSize(shapeTag.Data[2]) + 2;
        if (shapeTag.Data[bitmapOffset - 1] != 0x43 ||
            BinaryPrimitives.ReadUInt16LittleEndian(shapeTag.Data.AsSpan(bitmapOffset)) != 11)
            throw Unsupported();

        var ordered = images.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase).ToArray();
        using var output = new MemoryStream();
        output.Write(body, 0, prefixSize);
        bool hasCallback = false;
        bool hasBackground = false;
        bool hasPanel = false;
        foreach (Tag tag in tags)
        {
            if (tag.Code == 12 && TryAddMapCallback(tag.Data, ordered, out byte[]? actions))
            {
                if (hasCallback)
                    throw Unsupported();
                hasCallback = true;
                WriteTag(output, 12, actions!);
            }
            else if (tag.Code == 39 && ReadId(tag) == BackgroundSprite)
            {
                hasBackground = true;
                WriteLayers(output, shapeTag, bitmapOffset, ordered);
                WriteTag(output, 39, EditSprite(tag.Data, attachLayer: true));
            }
            else if (tag.Code == 39 && ReadId(tag) == PanelSprite)
            {
                hasPanel = true;
                WriteTag(output, 39, EditSprite(tag.Data, attachLayer: false));
            }
            else
            {
                WriteTag(output, tag.Code, tag.Data);
            }
        }

        if (!hasCallback || !hasBackground || !hasPanel)
            throw Unsupported();

        using var result = new MemoryStream();
        result.Write("CWS"u8);
        result.WriteByte(source[3]);
        WriteU32(result, checked((uint)output.Length + 8));
        using (var zlib = new ZLibStream(result, CompressionLevel.Optimal, leaveOpen: true))
            output.WriteTo(zlib);
        return result.ToArray();
    }

    private static void WriteLayers(Stream output, Tag shapeTag, int bitmapOffset, KeyValuePair<string, byte[]>[] maps)
    {
        using var timeline = new MemoryStream();
        WriteU16(timeline, LayerSprite);
        WriteU16(timeline, maps.Length + 1);
        WriteTag(timeline, 12, [0x07, 0]); // Stop on the empty frame until setMapInfo selects a map.
        WriteTag(timeline, 1, []);

        for (int i = 0; i < maps.Length; i++)
        {
            int bitmap = LayerSprite + 1 + i * 2;
            int shape = bitmap + 1;
            using var jpeg = new MemoryStream();
            WriteU16(jpeg, bitmap);
            jpeg.Write(maps[i].Value);
            WriteTag(output, 21, jpeg.ToArray());

            byte[] data = (byte[])shapeTag.Data.Clone();
            BinaryPrimitives.WriteUInt16LittleEndian(data, (ushort)shape);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(bitmapOffset), (ushort)bitmap);
            WriteTag(output, 2, data);

            if (i > 0)
                WriteTag(timeline, 28, [1, 0]); // Remove last frame's bitmap at depth 1.
            WriteTag(timeline, 26, Place(shape, 1));
            WriteTag(timeline, 1, []);
        }

        WriteTag(timeline, 0, []);
        WriteTag(output, 39, timeline.ToArray());
    }

    private static byte[] EditSprite(byte[] sprite, bool attachLayer)
    {
        using var output = new MemoryStream();
        output.Write(sprite, 0, 4);
        bool changed = false;
        foreach (Tag tag in ReadTags(sprite, 4))
        {
            if (attachLayer && !changed && tag.Code == 1)
            {
                WriteTag(output, 26, Place(LayerSprite, 5, LayerInstance));
                changed = true;
            }

            if (!attachLayer && tag.Code == 26 && tag.Data.AsSpan().SequenceEqual(Place(14, 8)))
            {
                WriteTag(output, 26, Place(14, 8, BackgroundInstance));
                changed = true;
            }
            else
            {
                WriteTag(output, tag.Code, tag.Data);
            }
        }

        return changed ? output.ToArray() : throw Unsupported();
    }

    private static bool TryAddMapCallback(byte[] actions, KeyValuePair<string, byte[]>[] maps, out byte[]? result)
    {
        result = null;
        ReadOnlySpan<byte> functionName = "setMapInfo\0"u8;
        // AVM1 function definitions include a separate body length. Find the top-level
        // definition, and verify the function's map parameter and unbranched prefix.
        for (int offset = 0; offset < actions.Length;)
        {
            byte opcode = actions[offset++];
            if (opcode == 0)
                break;
            if (opcode < 0x80)
                continue;
            int length = BinaryPrimitives.ReadUInt16LittleEndian(actions.AsSpan(offset));
            int payload = offset + 2;
            int end = checked(payload + length);
            if (end > actions.Length)
                throw Unsupported();

            if (opcode is 0x8e or 0x9b)
            {
                int functionLength = BinaryPrimitives.ReadUInt16LittleEndian(actions.AsSpan(end - 2));
                if (opcode == 0x8e && actions.AsSpan(payload, length).StartsWith(functionName))
                {
                    ReadOnlySpan<byte> signature = [8, 0, 7, 0x2a, 0, 1, (byte)'m', (byte)'a', (byte)'p', 0];
                    if (!actions.AsSpan(payload + functionName.Length, length - functionName.Length).StartsWith(signature)
                        || end + functionLength > actions.Length)
                        throw Unsupported();

                    using var inserted = new MemoryStream();
                    GoToFrame(inserted, 1);
                    for (int i = 0; i < maps.Length; i++)
                    {
                        Push(inserted, [4, 1]); // setMapInfo's first parameter, the actual map name.
                        PushString(inserted, maps[i].Key);
                        inserted.WriteByte(0x49); // Equals2
                        inserted.WriteByte(0x12); // Not
                        using var frame = new MemoryStream();
                        GoToFrame(frame, i + 2);
                        inserted.Write([0x9d, 2, 0]); // If: skip this frame selection for a different map.
                        WriteU16(inserted, checked((ushort)frame.Length));
                        frame.WriteTo(inserted);
                    }

                    using var output = new MemoryStream();
                    output.Write(actions, 0, end - 2);
                    WriteU16(output, checked((ushort)(functionLength + inserted.Length)));
                    inserted.WriteTo(output);
                    output.Write(actions, end, actions.Length - end);
                    result = output.ToArray();
                    return true;
                }

                end += functionLength;
            }

            offset = end;
        }

        return false;
    }

    private static void GoToFrame(Stream actions, int frame)
    {
        PushNumber(actions, frame);
        PushNumber(actions, 1);
        PushString(actions, "Panel");
        actions.WriteByte(0x1c); // GetVariable
        foreach (string instance in new[] { BackgroundInstance, "ImageThumbnail", LayerInstance })
        {
            PushString(actions, instance);
            actions.WriteByte(0x4e); // GetMember
        }
        PushString(actions, "gotoAndStop");
        actions.WriteByte(0x52); // CallMethod
        actions.WriteByte(0x17); // Pop return value
    }

    private static byte[] Place(int character, int depth, string? name = null)
    {
        using var data = new MemoryStream();
        data.WriteByte(name == null ? (byte)6 : (byte)38);
        WriteU16(data, depth);
        WriteU16(data, character);
        data.WriteByte(0); // Identity matrix.
        if (name != null)
        {
            data.Write(Encoding.ASCII.GetBytes(name));
            data.WriteByte(0);
        }
        return data.ToArray();
    }

    private static byte[] ReadBody(byte[] source)
    {
        if (source.Length < 9)
            throw Unsupported();

        if (source.AsSpan(0, 3).SequenceEqual("FWS"u8))
            return source[8..];

        if (!source.AsSpan(0, 3).SequenceEqual("CWS"u8))
            throw Unsupported();

        using var input = new MemoryStream(source, 8, source.Length - 8);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }

    private static int RectSize(byte first) => (5 + 4 * (first >> 3) + 7) / 8;
    private static int ReadId(Tag tag) => BinaryPrimitives.ReadUInt16LittleEndian(tag.Data);

    private static IEnumerable<Tag> ReadTags(byte[] data, int offset)
    {
        while (offset < data.Length)
        {
            ushort header = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset));
            offset += 2;
            int size = header & 63;
            if (size == 63)
            {
                size = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset));
                offset += 4;
            }

            if (size < 0 || size > data.Length - offset)
                throw Unsupported();
            int code = header >> 6;
            yield return new Tag(code, data.AsSpan(offset, size).ToArray());
            if (code == 0)
                yield break;
            offset += size;
        }
    }

    private static void WriteTag(Stream output, int code, byte[] data)
    {
        WriteU16(output, (code << 6) | Math.Min(data.Length, 63));
        if (data.Length >= 63)
            WriteU32(output, (uint)data.Length);
        output.Write(data);
    }

    private static void Push(Stream actions, byte[] data)
    {
        actions.WriteByte(0x96);
        WriteU16(actions, data.Length);
        actions.Write(data);
    }

    private static void PushNumber(Stream actions, int number) =>
        Push(actions, [7, (byte)number, (byte)(number >> 8), 0, 0]);

    private static void PushString(Stream actions, string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        actions.WriteByte(0x96);
        WriteU16(actions, checked((ushort)(bytes.Length + 2)));
        actions.WriteByte(0);
        actions.Write(bytes);
        actions.WriteByte(0);
    }

    private static void WriteU16(Stream output, int value)
    {
        Span<byte> data = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16LittleEndian(data, checked((ushort)value));
        output.Write(data);
    }

    private static void WriteU32(Stream output, uint value)
    {
        Span<byte> data = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(data, value);
        output.Write(data);
    }

    private static InvalidDataException Unsupported() => new("Unsupported ClassicCounter loading screen.");
    private sealed record Tag(int Code, byte[] Data);
}
