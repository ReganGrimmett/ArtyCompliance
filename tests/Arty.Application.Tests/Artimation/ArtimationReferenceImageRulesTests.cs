using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Xunit;

namespace Arty.Application.Tests.Artimation;

public sealed class ArtimationReferenceImageRulesTests
{
    [Fact]
    public void Image_payload_owns_hashed_bytes_and_exact_recipe_node_identity()
    {
        var context = Context();
        var png = Png();
        var payload = ArtimationReferenceImageRules.Create(context, "recorded-0001", png, DateTime.UtcNow);
        ArtimationReferenceImageRules.Validate(payload, context.TargetOrganizationId, context.RecipeDefinitionId, "recorded-0001");
        Assert.Equal(1, payload.Version.Width);
        Assert.Equal(1, payload.Version.Height);
        Assert.True(ArtimationGovernanceRules.IsSha256(payload.Version.Fingerprint));
        png[0] = 0;
        ArtimationReferenceImageRules.Validate(payload, context.TargetOrganizationId, context.RecipeDefinitionId, "recorded-0001");
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("recipe")]
    [InlineData("node")]
    [InlineData("hash")]
    [InlineData("size")]
    [InlineData("width")]
    [InlineData("version")]
    [InlineData("content")]
    public void Changed_image_or_reference_cannot_cross_recipe_ownership(string mutation)
    {
        var context = Context();
        var payload = ArtimationReferenceImageRules.Create(context, "recorded-0001", Png(), DateTime.UtcNow);
        var changed = mutation switch
        {
            "owner" => payload with { Version = payload.Version with { OwnerOrganizationId = Guid.NewGuid() } },
            "recipe" => payload with { Version = payload.Version with { RecipeDefinitionId = Guid.NewGuid() } },
            "node" => payload with { Version = payload.Version with { NodeId = "recorded-0002" } },
            "hash" => payload with { Version = payload.Version with { Sha256Hex = new('a', 64) } },
            "size" => payload with { Version = payload.Version with { Bytes = payload.Version.Bytes + 1 } },
            "width" => payload with { Version = payload.Version with { Width = 2 } },
            "version" => payload with { Version = payload.Version with { ImageVersionId = Guid.NewGuid() } },
            "content" => payload with { Content = Png(pixel: 254) },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<ArtimationValidationException>(() => ArtimationReferenceImageRules.Validate(changed,
            context.TargetOrganizationId, context.RecipeDefinitionId, "recorded-0001"));
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("recipe")]
    [InlineData("node")]
    public void Valid_reference_is_unavailable_to_another_target_recipe_or_node(string mutation)
    {
        var context = Context();
        var payload = ArtimationReferenceImageRules.Create(context, "recorded-0001", Png(), DateTime.UtcNow);
        Assert.Throws<ArtimationValidationException>(() => ArtimationReferenceImageRules.Validate(payload,
            mutation == "owner" ? Guid.NewGuid() : context.TargetOrganizationId,
            mutation == "recipe" ? Guid.NewGuid() : context.RecipeDefinitionId,
            mutation == "node" ? "recorded-0002" : "recorded-0001"));
    }

    [Theory]
    [InlineData("crc")]
    [InlineData("truncated")]
    [InlineData("trailing")]
    [InlineData("metadata")]
    [InlineData("pixels")]
    [InlineData("filter")]
    [InlineData("dimensions")]
    [InlineData("signature")]
    [InlineData("bytes")]
    public void Corrupt_oversized_or_metadata_bearing_png_fails_closed(string mutation)
    {
        var png = mutation switch
        {
            "metadata" => Png(metadata: true),
            "pixels" => Png(extraPixels: true),
            "filter" => Png(filter: 5),
            "dimensions" => Png(width: 3841),
            "bytes" => new byte[ArtimationReferenceImageRules.MaximumBytes + 1],
            _ => Png()
        };
        if (mutation == "crc") png[32] ^= 1;
        if (mutation == "signature") png[0] = 0;
        if (mutation == "truncated") png = png[..^1];
        if (mutation == "trailing") png = [.. png, 0];
        Assert.Throws<ArtimationValidationException>(() => ArtimationReferenceImageRules.ValidatePng(png));
    }

    [Fact]
    public void Customer_reference_capture_cannot_be_added_to_provider_owned_recipe_library()
    {
        var context = Context() with { RecipeOwnerOrganizationId = Guid.NewGuid(), ActorOrganizationId = Guid.NewGuid() };
        Assert.Throws<ArtimationValidationException>(() =>
            ArtimationReferenceImageRules.Create(context, "recorded-0001", Png(), DateTime.UtcNow));
    }

    private static byte[] Png(int width = 1, byte pixel = 255, byte filter = 0, bool extraPixels = false, bool metadata = false)
    {
        using var output = new MemoryStream();
        output.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4, 4), 1);
        header[8] = 8; header[9] = 6;
        Chunk(output, "IHDR", header);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
            zlib.Write(extraPixels ? new byte[] { filter, pixel, 0, 0, 255, 0 } : new byte[] { filter, pixel, 0, 0, 255 });
        Chunk(output, "IDAT", compressed.ToArray());
        if (metadata) Chunk(output, "tEXt", Encoding.UTF8.GetBytes("token\0never-store-this"));
        Chunk(output, "IEND", []);
        return output.ToArray();
    }
    private static void Chunk(Stream output, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        output.Write(length);
        var typed = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        output.Write(typed);
        uint crc = uint.MaxValue;
        foreach (var value in typed)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1;
        }
        BinaryPrimitives.WriteUInt32BigEndian(length, ~crc);
        output.Write(length);
    }
    private static ArtimationRecordingContext Context()
    {
        var owner = Guid.NewGuid();
        var now = DateTime.UtcNow;
        return new(Guid.NewGuid(), Guid.NewGuid(), owner, owner, owner, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), new('a', 64), "portal", "Commercial",
            ["portal.example.test"], now, now.AddMinutes(10));
    }
}