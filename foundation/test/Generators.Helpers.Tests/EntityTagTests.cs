using System.Globalization;
using System.Net;

namespace Generators.Helpers.Tests;

/// <summary>What the generated HTTP servers read from an <c>If-Match</c> header and write as an <c>ETag</c> one.</summary>
public class EntityTagTests
{
    [Test]
    [Arguments(null, null)]
    [Arguments("", null)]
    [Arguments("   ", null)]
    [Arguments("*", null)]
    [Arguments(" * ", null)]
    [Arguments("\"7\"", "7")]
    [Arguments("  \"7\"  ", "7")]
    [Arguments("7", "7")]
    [Arguments("\"7", null)]
    [Arguments("W/\"7\"", "7")]
    [Arguments("W/7", "7")]
    [Arguments(",\"7\",", "7")]
    [Arguments("\"7\", \"8\"", null)]
    [Arguments("7, 8", null)]
    [Arguments("\"7\" 8", null)]
    [Arguments("\"7\", *", null)]
    [Arguments("W/\"7", null)]
    [Arguments("\"\"", "")]
    [Arguments("W/\"\"", "")]
    [Arguments("\"a, b\"", "a, b")]
    [Arguments("\"*\"", "*")]
    [Arguments("\"W/7\"", "W/7")]
    public async Task Should_Read_The_One_Entity_Tag(string? header, string? expected) => await ApiFormat.EntityTag(header).Should().BeEqualTo(expected);

    [Test]
    [Arguments(null, null, true, true)]
    [Arguments(" ", null, true, true)]
    [Arguments(" , ,", null, true, true)]
    [Arguments("*", null, true, true)]
    [Arguments("\"7\"", "7", true, true)]
    [Arguments("\"7\", \"8\"", "7|8", false, true)]
    [Arguments("\"7\",W/\"8\" ,, 9", "7|8|9", false, true)]
    [Arguments("\"7\",\"7\"", "7|7", false, true)]
    [Arguments("\"a, b\", \"c\"", "a, b|c", false, true)]
    [Arguments("\"*\", \"7\"", "*|7", false, true)]
    [Arguments("\"\", \"7\"", "|7", false, true)]
    // no list of entity tags
    [Arguments("\"7", "", false, false)]
    [Arguments("\"7\", \"8", "", false, false)]
    [Arguments("\"", "", false, false)]
    [Arguments("\"7, \"8\"", "", false, false)]
    [Arguments("\"7\"8", "", false, false)]
    [Arguments("7\"", "", false, false)]
    [Arguments("*, \"7\"", "", false, false)]
    [Arguments("\"7\", *", "", false, false)]
    [Arguments("W/", "", false, false)]
    [Arguments("\"7\", W/", "", false, false)]
    public async Task Should_Read_Every_Entity_Tag(string? header, string? expected, bool isOne, bool isAny)
    {
        await ( ApiFormat.EntityTags(header) is { } tags ? string.Join('|', tags) : null ).Should().BeEqualTo(expected);
        await ApiFormat.IsEntityTag(header).Should().BeEqualTo(isOne);
        await ApiFormat.IsEntityTag(header, several: true).Should().BeEqualTo(isAny);
    }

    [Test]
    [Arguments(null, null, true)]
    [Arguments("\"7\", W/\"8\"", "7|8", true)]
    [Arguments("\"7\", \"eight\"", "7|0", false)]
    [Arguments("\"7\", *", "", false)]
    public async Task Should_Read_Every_Entity_Tag_As_Its_Type(string? header, string? expected, bool isValid)
    {
        await ( ApiFormat.EntityTagsOf<long>(header) is { } tags ? string.Join('|', tags) : null ).Should().BeEqualTo(expected);
        await ApiFormat.IsEntityTagOf<long>(header, several: true).Should().BeEqualTo(isValid);
    }

    [Test]
    [Arguments(null, null, true)]
    [Arguments("\"Bw==\", W/\"AAE=\"", "Bw==|AAE=", true)]
    [Arguments("\"Bw==\", \"not base 64\"", "Bw==|", false)]
    [Arguments("\"Bw==\", *", "", false)]
    public async Task Should_Read_Every_Entity_Tag_As_Base_64(string? header, string? expected, bool isValid)
    {
        await ( ApiFormat.EntityTagsBytes(header) is { } tags ? string.Join('|', tags.Select(Convert.ToBase64String)) : null ).Should().BeEqualTo(expected);
        await ApiFormat.IsBase64EntityTag(header, several: true).Should().BeEqualTo(isValid);
    }

    [Test]
    [Arguments("\"AAAAAAAAB9E=\"", new byte[] { 0, 0, 0, 0, 0, 0, 7, 209 })]
    [Arguments("AAAAAAAAB9E=", new byte[] { 0, 0, 0, 0, 0, 0, 7, 209 })]
    [Arguments("W/\"Bw==\"", new byte[] { 7 })]
    public async Task Should_Read_Base_64(string header, byte[] expected)
    {
        await ApiFormat.EntityTagBytes(header)!.Should().BeEquivalentTo(expected, CollectionOrdering.Matching);
        await ApiFormat.IsBase64EntityTag(header).Should().BeTrue();
    }

    [Test]
    [Arguments(null, true)]
    [Arguments("*", true)]
    [Arguments("\"not base 64\"", false)]
    [Arguments("\"Bw=\"", false)]
    public async Task Should_Tell_No_Entity_Tag_From_One_That_Is_Not_Base_64(string? header, bool isNone)
    {
        await ( ApiFormat.EntityTagBytes(header) is null ).Should().BeTrue();
        await ApiFormat.IsBase64EntityTag(header).Should().BeEqualTo(isNone);
    }

    // A comma is the decimal separator of German, and a full stop groups its digits.
    [Test]
    [NotInParallel(nameof(CultureInfo))]
    public async Task Should_Read_And_Write_With_The_Invariant_Culture()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            await ApiFormat.EntityTagValue<decimal>("\"1.5\"").Should().BeEqualTo(1.5m);
            await ApiFormat.IsEntityTagOf<decimal>("\"1.5\"").Should().BeTrue();
            await Written(response => ApiFormat.SetETag(response, 1.5m)).Should().BeEqualTo("\"1.5\"");
            await Written(response => ApiFormat.SetETag(response, new DateOnly(2026, 12, 30))).Should().BeEqualTo("\"2026-12-30\"");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    public async Task Should_Tell_No_Entity_Tag_From_One_That_Does_Not_Parse()
    {
        await ApiFormat.EntityTagValue<long>("\"seven\"").Should().BeNull();
        await ApiFormat.IsEntityTagOf<long>("\"seven\"").Should().BeFalse();
        await ApiFormat.EntityTagObject<IPAddress>("\"seven\"").Should().BeNull();
        await ApiFormat.IsEntityTagOf<IPAddress>("\"seven\"").Should().BeFalse();
        foreach (var none in (string?[])[null, "", "*"])
        {
            await ApiFormat.EntityTagValue<long>(none).Should().BeNull();
            await ApiFormat.IsEntityTagOf<long>(none).Should().BeTrue();
            await ( ApiFormat.EntityTagObject<IPAddress>(none) is null ).Should().BeTrue();
        }
    }

    [Test]
    [Arguments(null, null)]
    [Arguments("", null)]
    [Arguments("7", "\"7\"")]
    [Arguments("\"7\"", "\"7\"")]
    [Arguments("W/\"7\"", "W/\"7\"")]
    [Arguments("W/7", "\"W/7\"")]
    [Arguments("W/", "\"W/\"")]
    [Arguments("*", "\"*\"")]
    public async Task Should_Write_A_Text_As_An_Entity_Tag(string? value, string? expected) =>
        await Written(response => ApiFormat.SetETag(response, value)).Should().BeEqualTo(expected);

    [Test]
    public async Task Should_Write_Bytes_In_Base_64()
    {
        await Written(response => ApiFormat.SetETag(response, (byte[]?)null)).Should().BeNull();
        await Written(response => ApiFormat.SetETag(response, [])).Should().BeNull();
        await Written(response => ApiFormat.SetETag(response, [0, 0, 0, 0, 0, 0, 7, 209])).Should().BeEqualTo("\"AAAAAAAAB9E=\"");
    }

    [Test]
    public async Task Should_Write_Nothing_For_No_Value()
    {
        await Written(response => ApiFormat.SetETag(response, (long?)null)).Should().BeNull();
        await Written(response => ApiFormat.SetETag(response, (IPAddress)null!)).Should().BeNull();
    }

    // The value a client got is the one the handler compares with its own, whatever the time zone of the server is.
    [Test]
    public async Task Should_Read_Back_What_It_Wrote()
    {
        await ReadBack(42L);
        await ReadBack((long?)42);
        await ReadBack(Guid.Parse("7f1c1e42-6f0a-4a43-8a68-2f1f4b1f3f10"));
        await ReadBack(1.10m);
        await ReadBack(0.1d);
        await ReadBack(new DateTimeOffset(2026, 12, 30, 14, 5, 6, TimeSpan.FromHours(5.5)).AddTicks(1_234_567));
        await ReadBack(new DateOnly(2026, 12, 30));
        await ReadBack(new TimeOnly(14, 5, 6).Add(TimeSpan.FromTicks(1_234_567)));
        await ReadBack(TimeSpan.FromTicks(-1_234_567_890_123));

        var address = IPAddress.Parse("10.0.0.7");
        await ApiFormat.EntityTagObject<IPAddress>(Written(response => ApiFormat.SetETag(response, address))).Should().BeEqualTo(address);
        await ApiFormat.EntityTagBytes(Written(response => ApiFormat.SetETag(response, [1, 2, 3])))!.Should().BeEquivalentTo(new byte[] { 1, 2, 3 }, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(DateTimeKind.Utc)]
    [Arguments(DateTimeKind.Local)]
    [Arguments(DateTimeKind.Unspecified)]
    public async Task Should_Read_Back_A_Date_And_Time_Of_Each_Kind(DateTimeKind kind)
    {
        var value = new DateTime(2026, 12, 30, 14, 5, 6, kind).AddTicks(1_234_567);

        await ReadBack(value);
        await ApiFormat.EntityTagValue<DateTime>(Written(response => ApiFormat.SetETag(response, value)))!.Value.Kind.Should().BeEqualTo(kind);
    }

    private static async Task ReadBack<T>(T value) where T : struct, ISpanFormattable, ISpanParsable<T>
    {
        var header = Written(response => ApiFormat.SetETag(response, value));

        await ApiFormat.IsEntityTagOf<T>(header).Should().BeTrue();
        await Assert.That(ApiFormat.EntityTagValue<T>(header)).IsEqualTo(value).Because($"{header} is what {value} was written as");
    }

    private static async Task ReadBack<T>(T? value) where T : struct, ISpanFormattable, ISpanParsable<T> =>
        await Assert.That(ApiFormat.EntityTagValue<T>(Written(response => ApiFormat.SetETag(response, value)))).IsEqualTo(value);

    // null when there is no such header
    private static string? Written(Action<HttpResponse> write)
    {
        var context = new DefaultHttpContext();
        write(context.Response);
        return context.Response.Headers.TryGetValue("ETag", out var written) ? written.ToString() : null;
    }
}
