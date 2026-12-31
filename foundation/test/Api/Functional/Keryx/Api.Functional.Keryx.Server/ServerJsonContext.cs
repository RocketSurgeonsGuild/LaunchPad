using System.Text.Json.Serialization;
using Api.Functional.Keryx.Contracts;

namespace Api.Functional.Keryx.Server;

/// <summary>The JSON metadata of the bodies and responses the generated Minimal API endpoints read and write (LPAD1030).</summary>
[JsonSerializable(typeof(RocketModel))]
[JsonSerializable(typeof(CreateRocket.Request), TypeInfoPropertyName = "CreateRocketRequest")]
[JsonSerializable(typeof(CreateRocket.Response), TypeInfoPropertyName = "CreateRocketResponse")]
[JsonSerializable(typeof(EditRocket.Request), TypeInfoPropertyName = "EditRocketRequest")]
[JsonSerializable(typeof(LaunchRocket.Request), TypeInfoPropertyName = "LaunchRocketRequest")]
[JsonSerializable(typeof(ScheduleLaunch.Request), TypeInfoPropertyName = "ScheduleLaunchRequest")]
[JsonSerializable(typeof(TaggedRocket))]
[JsonSerializable(typeof(RenameRocket.Request), TypeInfoPropertyName = "RenameRocketRequest")]
[JsonSerializable(typeof(PatchRocketName.Request), TypeInfoPropertyName = "PatchRocketNameRequest")]
#pragma warning disable CS0618 // ScrubLaunch is deprecated, and exposed as a deprecated operation
[JsonSerializable(typeof(ScrubLaunch.Request), TypeInfoPropertyName = "ScrubLaunchRequest")]
#pragma warning restore CS0618
[JsonSerializable(typeof(RecoverRocket.Request), TypeInfoPropertyName = "RecoverRocketRequest")]
[JsonSerializable(typeof(Countdown))]
[JsonSerializable(typeof(StartCountdown.Request), TypeInfoPropertyName = "StartCountdownRequest")]
[JsonSerializable(typeof(StartCountdown.Response), TypeInfoPropertyName = "StartCountdownResponse")]
[JsonSerializable(typeof(CountedTag))]
[JsonSerializable(typeof(EchoCountedTag.Request), TypeInfoPropertyName = "EchoCountedTagRequest")]
[JsonSerializable(typeof(StampedTag))]
[JsonSerializable(typeof(EchoStampedTag.Request), TypeInfoPropertyName = "EchoStampedTagRequest")]
[JsonSerializable(typeof(KeyedTag))]
[JsonSerializable(typeof(EchoKeyedTag.Request), TypeInfoPropertyName = "EchoKeyedTagRequest")]
[JsonSerializable(typeof(DatedTag))]
[JsonSerializable(typeof(EchoDatedTag.Request), TypeInfoPropertyName = "EchoDatedTagRequest")]
[JsonSerializable(typeof(RowTag))]
[JsonSerializable(typeof(EchoRowTag.Request), TypeInfoPropertyName = "EchoRowTagRequest")]
[JsonSerializable(typeof(RevisionTag))]
[JsonSerializable(typeof(EchoRevisionTag.Request), TypeInfoPropertyName = "EchoRevisionTagRequest")]
[JsonSerializable(typeof(TextTag))]
[JsonSerializable(typeof(EchoRequiredCountedTag.Request), TypeInfoPropertyName = "EchoRequiredCountedTagRequest")]
[JsonSerializable(typeof(EchoRequiredTextTag.Request), TypeInfoPropertyName = "EchoRequiredTextTagRequest")]
[JsonSerializable(typeof(EditRequiredTextTag.Request), TypeInfoPropertyName = "EditRequiredTextTagRequest")]
[JsonSerializable(typeof(ListedTags))]
[JsonSerializable(typeof(EchoListedCountedTags.Request), TypeInfoPropertyName = "EchoListedCountedTagsRequest")]
[JsonSerializable(typeof(EchoListedRowTags.Request), TypeInfoPropertyName = "EchoListedRowTagsRequest")]
[JsonSerializable(typeof(Rocket.Surgery.LaunchPad.Foundation.CursorPage<RocketModel>))]
[JsonSerializable(typeof(Rocket.Surgery.LaunchPad.Foundation.OffsetPage<RocketModel>))]
[JsonSerializable(typeof(ParametersRead))]
[JsonSerializable(typeof(SeatRead))]
[JsonSerializable(typeof(BookSeat.Request), TypeInfoPropertyName = "BookSeatRequest")]
[JsonSerializable(typeof(ChangeSeat.Request), TypeInfoPropertyName = "ChangeSeatRequest")]
[JsonSerializable(typeof(PatchSeat.Request), TypeInfoPropertyName = "PatchSeatRequest")]
internal sealed partial class ServerJsonContext : JsonSerializerContext;
