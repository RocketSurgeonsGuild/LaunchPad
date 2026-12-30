using System.Net;
using System.Text;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Refit;
using Sample.BlazorWasm.Tests.Helpers;

using CreatePage = Sample.BlazorWasm.Pages.LaunchRecords.Create;
using EditPage = Sample.BlazorWasm.Pages.LaunchRecords.Edit;

namespace Sample.BlazorWasm.Tests.LaunchRecords;

/// <summary>
///     The launch record forms validate in the browser with the rules Sample.Core's requests apply on the server, and send Sample.Minimal the
///     request the form is filled with. Each form is rendered with the application's services and a mocked client, and filled in as a user
///     would.
/// </summary>
public class LaunchRecordFormTests
{
    private static readonly Guid RocketId = Guid.Parse("0058f30b-982a-9428-aa4e-aa704a6eb989");
    private static readonly Guid LaunchRecordId = Guid.Parse("88240a2c-8af2-10da-61b4-50627a3ef1a8");
    private static readonly DateTime ScheduledLaunch = new(2027, 1, 15, 10, 30, 0);
    private static readonly Guid Version = Guid.Parse("5b0d1f43-3b5e-4f0a-9d55-0d8f1c2a7e61");

    private static CancellationToken Cancellation => TUnit.Core.TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Create_Sends_The_Launch_Record_The_Form_Is_Filled_With()
    {
        var client = IRocketsClient.Mock();
        client.CreateLaunchRecord(Any(), Any(), Any()).Returns(new CreateLaunchRecordResponse { Id = LaunchRecordId });
        await using var context = await PageContext.Create(client.Object, Cancellation);
        var form = context.Render<CreatePage>(parameters => parameters.Add(z => z.RocketId, RocketId));

        await Input(form, "Partner").ChangeAsync(new() { Value = "SpaceX" });
        await Input(form, "Payload").ChangeAsync(new() { Value = "Satellites" });
        await Input(form, "PayloadWeightKg").ChangeAsync(new() { Value = "1000" });
        await Input(form, "ScheduledLaunchDate").ChangeAsync(new() { Value = "2027-01-15T10:30" });
        await form.Find("form").SubmitAsync();

        await context.Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"/rockets/{RocketId}");
        client.CreateLaunchRecord(
                   request => request.RocketId == RocketId
                    && request.Partner == "SpaceX"
                    && request.Payload == "Satellites"
                    && request.PayloadWeightKg == 1000
                    && request.ScheduledLaunchDate.DateTime == ScheduledLaunch
                    && request.ActualLaunchDate == null,
                   Any(),
                   Any()
               )
              .WasCalled(Times.Once);
    }

    [Test]
    public async Task Create_Sends_The_Same_Idempotency_Key_When_Submitted_Twice()
    {
        var keys = new HashSet<string>();
        var client = IRocketsClient.Mock();
        client.CreateLaunchRecord(
                   Any(),
                   key =>
                   {
                       keys.Add(key!);
                       return true;
                   },
                   Any()
               )
              .Returns(new CreateLaunchRecordResponse { Id = LaunchRecordId });
        await using var context = await PageContext.Create(client.Object, Cancellation);
        var form = context.Render<CreatePage>(parameters => parameters.Add(z => z.RocketId, RocketId));
        await Input(form, "Partner").ChangeAsync(new() { Value = "SpaceX" });
        await Input(form, "Payload").ChangeAsync(new() { Value = "Satellites" });
        await Input(form, "ScheduledLaunchDate").ChangeAsync(new() { Value = "2027-01-15T10:30" });

        await form.Find("form").SubmitAsync();
        await form.Find("form").SubmitAsync();

        // one key for the form, so Sample.Minimal answers the second submit as it did the first and schedules one launch
        client.CreateLaunchRecord(Any(), Any(), Any()).WasCalled(Times.Exactly(2));
        await keys.Should().HaveCount(1);
        await keys.Single().Should().NotBeNull();
    }

    [Test]
    public async Task Create_Shows_The_Rules_The_Form_Breaks_And_Sends_Nothing()
    {
        var client = IRocketsClient.Mock();
        await using var context = await PageContext.Create(client.Object, Cancellation);
        var form = context.Render<CreatePage>(parameters => parameters.Add(z => z.RocketId, RocketId));

        await Input(form, "PayloadWeightKg").ChangeAsync(new() { Value = "-1" });
        await form.Find("form").SubmitAsync();

        await Messages(form).Should().BeEquivalentTo(
            ["Partner must not be empty", "Payload must not be empty", "PayloadWeightKg must be greater than or equal to 0"],
            CollectionOrdering.Any
        );
        client.CreateLaunchRecord(Any(), Any(), Any()).WasNeverCalled();
    }

    [Test]
    public async Task Edit_Shows_The_Launch_Record()
    {
        var client = IRocketsClient.Mock();
        client.GetRocketLaunchRecord(RocketId, LaunchRecordId, Any(), Any()).Returns(LaunchRecord());
        await using var context = await PageContext.Create(client.Object, Cancellation);

        var form = context.Render<EditPage>(parameters => parameters.Add(z => z.RocketId, RocketId).Add(z => z.Id, LaunchRecordId));

        await form.WaitForStateAsync(() => form.FindAll("[id='Model.Partner']").Count > 0);
        await Input(form, "Partner").GetAttribute("value").Should().BeEqualTo("SpaceX");
        await Input(form, "Payload").GetAttribute("value").Should().BeEqualTo("Satellites");
        await Input(form, "PayloadWeightKg").GetAttribute("value").Should().BeEqualTo("1000");
        await Input(form, "ScheduledLaunchDate").GetAttribute("value").Should().BeEqualTo("2027-01-15T10:30:00");
        await Input(form, "ActualLaunchDate").GetAttribute("value").Should().BeEqualTo("");
    }

    [Test]
    public async Task Edit_Sends_The_Changes_Made_In_The_Form()
    {
        var client = IRocketsClient.Mock();
        client.GetRocketLaunchRecord(RocketId, LaunchRecordId, Any(), Any()).Returns(LaunchRecord());
        client.EditLaunchRecord(Any(), Any(), Any(), Any()).Returns(LaunchRecord());
        await using var context = await PageContext.Create(client.Object, Cancellation);
        var form = context.Render<EditPage>(parameters => parameters.Add(z => z.RocketId, RocketId).Add(z => z.Id, LaunchRecordId));
        await form.WaitForStateAsync(() => form.FindAll("[id='Model.Partner']").Count > 0);

        await Input(form, "Partner").ChangeAsync(new() { Value = "Blue Origin" });
        await Input(form, "ActualLaunchDate").ChangeAsync(new() { Value = "2027-01-16T08:00" });
        await form.Find("form").SubmitAsync();

        await context.Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"/rockets/{RocketId}");
        client.EditLaunchRecord(
                   LaunchRecordId,
                   request => request.Id == LaunchRecordId
                    && request.RocketId == RocketId
                    && request.Partner == "Blue Origin"
                    && request.Payload == "Satellites"
                    && request.PayloadWeightKg == 1000
                    && request.ScheduledLaunchDate.DateTime == ScheduledLaunch
                    && request.ActualLaunchDate!.Value.DateTime == new DateTime(2027, 1, 16, 8, 0, 0),
                   // the version of the launch record the form was filled from, so a record changed since is not overwritten
                   $"\"{Version}\"",
                   Any()
               )
              .WasCalled(Times.Once);
    }

    [Test]
    public async Task Edit_Shows_The_Rule_A_Change_Breaks_And_Sends_Nothing()
    {
        var client = IRocketsClient.Mock();
        client.GetRocketLaunchRecord(RocketId, LaunchRecordId, Any(), Any()).Returns(LaunchRecord());
        await using var context = await PageContext.Create(client.Object, Cancellation);
        var form = context.Render<EditPage>(parameters => parameters.Add(z => z.RocketId, RocketId).Add(z => z.Id, LaunchRecordId));
        await form.WaitForStateAsync(() => form.FindAll("[id='Model.Partner']").Count > 0);

        await Input(form, "Partner").ChangeAsync(new() { Value = "" });
        await form.Find("form").SubmitAsync();

        await Messages(form).Should().BeEquivalentTo(["Partner must not be empty"], CollectionOrdering.Any);
        client.EditLaunchRecord(Any(), Any(), Any(), Any()).WasNeverCalled();
    }

    [Test]
    public async Task Edit_Shows_Not_Found_For_A_Launch_Of_Another_Rocket_And_Offers_No_Form()
    {
        var client = IRocketsClient.Mock();
        client.GetRocketLaunchRecord(RocketId, LaunchRecordId, Any(), Any()).Throws(await NotFound($"Launch record {LaunchRecordId} of rocket {RocketId} was not found"));
        await using var context = await PageContext.Create(client.Object, Cancellation);

        var form = context.Render<EditPage>(parameters => parameters.Add(z => z.RocketId, RocketId).Add(z => z.Id, LaunchRecordId));

        await form.WaitForStateAsync(() => form.FindAll("[role='alert']").Count > 0);
        await form.Find("[role='alert']").TextContent.Should().Contain("was not found");
        await form.FindAll("form").Count.Should().BeEqualTo(0);
    }

    private static LaunchRecordModel LaunchRecord() => new()
    {
        Id = LaunchRecordId,
        Partner = "SpaceX",
        Payload = "Satellites",
        PayloadWeightKg = 1000,
        ScheduledLaunchDate = new(ScheduledLaunch, TimeSpan.Zero),
        RocketSerialNumber = "12345678901234",
        RocketType = RocketType.Falcon9,
        Version = Version,
    };

    // the error Sample.Minimal answers for a launch the rocket doesn't have: 404, with problem details
    private static async Task<ApiException> NotFound(string detail)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://minimal/v1/rockets/{RocketId}/launch-records/{LaunchRecordId}");
        using var response = new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            RequestMessage = request,
            Content = new StringContent($$"""{"title":"Not Found","status":404,"detail":"{{detail}}"}""", Encoding.UTF8, "application/problem+json"),
        };
        return await ApiException.Create(request, HttpMethod.Get, response, new());
    }

    private static AngleSharp.Dom.IElement Input<T>(IRenderedComponent<T> form, string member) where T : IComponent => form.Find($"[id='Model.{member}']");

    private static string[] Messages<T>(IRenderedComponent<T> form) where T : IComponent => [.. form.FindAll(".validation-message:not([hidden])").Select(z => z.TextContent)];
}
