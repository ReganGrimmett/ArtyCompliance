using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Arty.Application.Artimation.Recording;

public static class ArtimationReferenceImageRules
{
    public const int MaximumBytes = 4 * 1024 * 1024;
    public const int MaximumWidth = 3840;
    public const int MaximumHeight = 2160;
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly Regex NodeId = new("^[A-Za-z0-9._:-]{1,128}$", RegexOptions.CultureInvariant);
    private static readonly uint[] CrcTable = CreateCrcTable();

    public static ArtimationReferenceImagePayload Create(
        ArtimationRecordingContext context, string nodeId, byte[] png, DateTime capturedAtUtc)
    {
        ArtimationRecordingRules.ValidateContext(context, capturedAtUtc);
        if (!NodeId.IsMatch(nodeId) || png.Length is < 1 or > MaximumBytes)
            throw Invalid();
        var content = png.ToArray();
        var (width, height) = ValidatePng(content);
        var version = new ArtimationReferenceImageVersion(Guid.NewGuid(), context.SessionId,
            context.TargetOrganizationId, context.RecipeDefinitionId, context.DraftConcurrencyToken,
            nodeId, width, height, content.Length, Hash(content), capturedAtUtc, "");
        version = version with { Fingerprint = Fingerprint(version) };
        return new(version, content);
    }

    public static void Validate(ArtimationReferenceImagePayload payload, Guid ownerOrganizationId,
        Guid recipeDefinitionId, string nodeId)
    {
        var version = payload.Version;
        if (ownerOrganizationId == Guid.Empty || recipeDefinitionId == Guid.Empty ||
            version.ImageVersionId == Guid.Empty || version.RecordingSessionId == Guid.Empty ||
            version.DraftConcurrencyToken == Guid.Empty || version.CapturedAtUtc.Kind != DateTimeKind.Utc ||
            version.OwnerOrganizationId != ownerOrganizationId || version.RecipeDefinitionId != recipeDefinitionId ||
            version.NodeId != nodeId || !NodeId.IsMatch(nodeId) || version.Fingerprint != Fingerprint(version) ||
            payload.Content.Length is < 1 or > MaximumBytes || payload.Content.Length != version.Bytes ||
            Hash(payload.Content) != version.Sha256Hex)
            throw Invalid();
        var dimensions = ValidatePng(payload.Content);
        if (dimensions.Width != version.Width || dimensions.Height != version.Height) throw Invalid();
    }

    public static string Fingerprint(ArtimationReferenceImageVersion version) =>
        ArtimationFingerprint.ComputeObject(version with { Fingerprint = "" });

    public static (int Width, int Height) ValidatePng(byte[] content)
    {
        if (content.Length is < 45 or > MaximumBytes || !content.AsSpan(0, 8).SequenceEqual(Signature))
            throw Invalid();
        try
        {
            var offset = 8;
            var width = 0;
            var height = 0;
            var channels = 0;
            var header = false;
            var ended = false;
            var seenData = false;
            var dataEnded = false;
            using var data = new MemoryStream();
            while (offset < content.Length)
            {
                if (content.Length - offset < 12) throw Invalid();
                var length = BinaryPrimitives.ReadUInt32BigEndian(content.AsSpan(offset, 4));
                if (length > MaximumBytes || length > content.Length - offset - 12) throw Invalid();
                var size = (int)length;
                var typeBytes = content.AsSpan(offset + 4, 4);
                var type = Encoding.ASCII.GetString(typeBytes);
                var chunk = content.AsSpan(offset + 8, size);
                if (BinaryPrimitives.ReadUInt32BigEndian(content.AsSpan(offset + 8 + size, 4)) !=
                    Crc(content.AsSpan(offset + 4, size + 4))) throw Invalid();
                if (!header && type != "IHDR") throw Invalid();
                switch (type)
                {
                    case "IHDR":
                        if (header || size != 13) throw Invalid();
                        var unsignedWidth = BinaryPrimitives.ReadUInt32BigEndian(chunk[..4]);
                        var unsignedHeight = BinaryPrimitives.ReadUInt32BigEndian(chunk.Slice(4, 4));
                        if (unsignedWidth is < 1 or > MaximumWidth || unsignedHeight is < 1 or > MaximumHeight ||
                            chunk[8] != 8 || chunk[9] is not (2 or 6) || chunk[10] != 0 || chunk[11] != 0 || chunk[12] != 0)
                            throw Invalid();
                        width = (int)unsignedWidth;
                        height = (int)unsignedHeight;
                        channels = chunk[9] == 6 ? 4 : 3;
                        header = true;
                        break;
                    case "IDAT":
                        if (ended || dataEnded || data.Length + size > MaximumBytes) throw Invalid();
                        data.Write(chunk);
                        seenData = true;
                        break;
                    case "IEND":
                        if (size != 0 || !seenData || ended || offset + 12 != content.Length) throw Invalid();
                        ended = true;
                        break;
                    case "sRGB" when size == 1:
                    case "gAMA" when size == 4:
                    case "pHYs" when size == 9:
                        if (seenData) dataEnded = true;
                        break;
                    default: throw Invalid(); // no text/EXIF/embedded metadata or unknown critical data
                }
                offset += size + 12;
            }
            if (!ended || data.Length == 0) throw Invalid();
            data.Position = 0;
            using var pixels = new ZLibStream(data, CompressionMode.Decompress);
            var rowBytes = width * channels + 1;
            var expectedBytes = (long)rowBytes * height;
            var buffer = new byte[8192];
            long count = 0;
            while (true)
            {
                var read = pixels.Read(buffer, 0, (int)Math.Min(buffer.Length, expectedBytes - count + 1));
                if (read == 0) break;
                if (count + read > expectedBytes) throw Invalid();
                for (var index = 0; index < read; index++)
                    if ((count + index) % rowBytes == 0 && buffer[index] > 4) throw Invalid();
                count += read;
            }
            if (count != expectedBytes) throw Invalid();
            return (width, height);
        }
        catch (InvalidDataException) { throw Invalid(); }
        catch (IOException) { throw Invalid(); }
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static uint Crc(ReadOnlySpan<byte> bytes)
    {
        var result = uint.MaxValue;
        foreach (var value in bytes) result = CrcTable[(result ^ value) & 255] ^ (result >> 8);
        return ~result;
    }
    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (uint index = 0; index < table.Length; index++)
        {
            var value = index;
            for (var bit = 0; bit < 8; bit++) value = (value & 1) != 0 ? 0xedb88320 ^ (value >> 1) : value >> 1;
            table[index] = value;
        }
        return table;
    }
    private static ArtimationValidationException Invalid() =>
        new("artimation.reference_image.invalid", "Reference image ownership, version or bounded PNG integrity is invalid.");
}