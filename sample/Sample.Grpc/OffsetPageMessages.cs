using Google.Protobuf.Collections;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Sample.Grpc;

/// <summary>
///     A proto message that carries one <see cref="OffsetPage{T}" />: the members its four fields generate. The page messages of
///     <c>rockets.proto</c> implement it in the partial classes below, so one mapping fills them all.
/// </summary>
/// <typeparam name="TItem">The message of the page's items.</typeparam>
public interface IOffsetPageMessage<TItem>
{
    /// <summary>The items of the page.</summary>
    RepeatedField<TItem> Items { get; }

    /// <summary>The number of the page, from 1.</summary>
    int Page { get; set; }

    /// <summary>How many items a page holds.</summary>
    int PageSize { get; set; }

    /// <summary>How many items the whole list has.</summary>
    long TotalCount { get; set; }
}

public sealed partial class ListRocketsResponse : IOffsetPageMessage<RocketModel>;

public sealed partial class ListLaunchRecordsResponse : IOffsetPageMessage<LaunchRecordModel>;

internal static class OffsetPageMessages
{
    /// <summary>The page message of <paramref name="page" />, each item mapped with <paramref name="map" />.</summary>
    /// <remarks>The repeated field has no setter, so the items are added to it.</remarks>
    public static TMessage ToMessage<TMessage, TModel, TItem>(this OffsetPage<TModel> page, Func<TModel, TItem> map)
        where TMessage : IOffsetPageMessage<TItem>, new()
    {
        var message = new TMessage { Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount };
        message.Items.Add(page.Items.Select(map));
        return message;
    }
}
