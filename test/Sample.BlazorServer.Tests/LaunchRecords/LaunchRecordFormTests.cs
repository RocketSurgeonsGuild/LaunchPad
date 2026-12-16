using Bunit;
using Keryx;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using Sample.BlazorServer.Tests.Helpers;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.LaunchRecords;
using Sample.Core.Operations.Rockets;
using CreatePage = Sample.BlazorServer.Pages.LaunchRecords.Create;
using EditPage = Sample.BlazorServer.Pages.LaunchRecords.Edit;

namespace Sample.BlazorServer.Tests.LaunchRecords;

/// <summary>
///     The launch record forms bind to the view models of CreateLaunchRecord and EditLaunchRecord, validate them with the rules of the
///     requests, and send the request the view model makes. Each form is rendered with the application's services and filled in as a user
///     would.
/// </summary>
public class LaunchRecordFormTests : WebAppFixtureTest
{
    private static readonly OffsetDateTime ScheduledLaunch = new(new(2027, 1, 15, 10, 30), Offset.Zero);

    [Test]
    public async Task Create_Sends_The_Launch_Record_The_Form_Is_Filled_With()
    {
        var rocketId = await CreateRocket();
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        await using var context = Context(scope);
        var form = context.Render<CreatePage>(parameters => parameters.Add(z => z.RocketId, rocketId.Value));

        await Input(form, "Partner").ChangeAsync(new() { Value = "SpaceX" });
        await Input(form, "Payload").ChangeAsync(new() { Value = "Satellites" });
        await Input(form, "PayloadWeightKg").ChangeAsync(new() { Value = "1000" });
        await Input(form, "ScheduledLaunchDate").ChangeAsync(new() { Value = "2027-01-15T10:30" });
        await form.Find("form").SubmitAsync();

        await context.Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"/rockets/{rocketId.Value}");
        var record = await LaunchRecords(scope, rocketId).SingleAsync();
        await record.Partner.Should().BeEqualTo("SpaceX");
        await record.Payload.Should().BeEqualTo("Satellites");
        await record.PayloadWeightKg.Should().BeEqualTo(1000L);
        await record.ScheduledLaunchDate.Should().BeEqualTo(ScheduledLaunch);
        await record.ActualLaunchDate.Should().BeNull();
    }

    [Test]
    public async Task Create_Shows_The_Rules_The_Form_Breaks_And_Sends_Nothing()
    {
        var rocketId = await CreateRocket();
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        await using var context = Context(scope);
        var form = context.Render<CreatePage>(parameters => parameters.Add(z => z.RocketId, rocketId.Value));

        await Input(form, "PayloadWeightKg").ChangeAsync(new() { Value = "-1" });
        await form.Find("form").SubmitAsync();

        await Messages(form).Should().BeEquivalentTo(
            ["Partner must not be empty", "Payload must not be empty", "PayloadWeightKg must be greater than or equal to 0"],
            CollectionOrdering.Any
        );
        await context.Services.GetRequiredService<NavigationManager>().Uri.Should().NotEndWith($"/rockets/{rocketId.Value}");
        await ( await LaunchRecords(scope, rocketId).CountAsync() ).Should().BeEqualTo(0);
    }

    [Test]
    public async Task Edit_Shows_The_Launch_Record()
    {
        var rocketId = await CreateRocket();
        var id = await CreateLaunchRecord(rocketId);
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        await using var context = Context(scope);

        var form = context.Render<EditPage>(parameters => parameters.Add(z => z.RocketId, rocketId.Value).Add(z => z.Id, id.Value));

        await form.WaitForStateAsync(() => Input(form, "Partner").GetAttribute("value") == "SpaceX");
        await Input(form, "Payload").GetAttribute("value").Should().BeEqualTo("Satellites");
        await Input(form, "PayloadWeightKg").GetAttribute("value").Should().BeEqualTo("1000");
        await Input(form, "ScheduledLaunchDate").GetAttribute("value").Should().BeEqualTo("2027-01-15T10:30");
        await Input(form, "ActualLaunchDate").GetAttribute("value").Should().BeEqualTo("");
    }

    [Test]
    public async Task Edit_Sends_The_Changes_Made_In_The_Form()
    {
        var rocketId = await CreateRocket();
        var id = await CreateLaunchRecord(rocketId);
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        await using var context = Context(scope);
        var form = context.Render<EditPage>(parameters => parameters.Add(z => z.RocketId, rocketId.Value).Add(z => z.Id, id.Value));
        await form.WaitForStateAsync(() => Input(form, "Partner").GetAttribute("value") == "SpaceX");

        await Input(form, "Partner").ChangeAsync(new() { Value = "Blue Origin" });
        await Input(form, "ActualLaunchDate").ChangeAsync(new() { Value = "2027-01-16T08:00" });
        await form.Find("form").SubmitAsync();

        await context.Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"/rockets/{rocketId.Value}");
        var record = await LaunchRecords(scope, rocketId).SingleAsync();
        await record.Partner.Should().BeEqualTo("Blue Origin");
        await record.Payload.Should().BeEqualTo("Satellites");
        await record.ActualLaunchDate.Should().BeEqualTo(new OffsetDateTime(new(2027, 1, 16, 8, 0), Offset.Zero));
    }

    [Test]
    public async Task Edit_Shows_The_Rule_A_Change_Breaks_And_Sends_Nothing()
    {
        var rocketId = await CreateRocket();
        var id = await CreateLaunchRecord(rocketId);
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        await using var context = Context(scope);
        var form = context.Render<EditPage>(parameters => parameters.Add(z => z.RocketId, rocketId.Value).Add(z => z.Id, id.Value));
        await form.WaitForStateAsync(() => Input(form, "Partner").GetAttribute("value") == "SpaceX");

        await Input(form, "Partner").ChangeAsync(new() { Value = "" });
        await Messages(form).Should().BeEquivalentTo(["Partner must not be empty"], CollectionOrdering.Any);
        await form.Find("form").SubmitAsync();

        await context.Services.GetRequiredService<NavigationManager>().Uri.Should().NotEndWith($"/rockets/{rocketId.Value}");
        await ( await LaunchRecords(scope, rocketId).SingleAsync() ).Partner.Should().BeEqualTo("SpaceX");
    }

    [Test]
    public async Task Edit_Shows_Not_Found_For_A_Launch_Of_Another_Rocket_And_Offers_No_Form()
    {
        var rocketId = await CreateRocket();
        var id = await CreateLaunchRecord(rocketId);
        var otherRocketId = await CreateRocket("98765432109876");
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        await using var context = Context(scope);

        var form = context.Render<EditPage>(parameters => parameters.Add(z => z.RocketId, otherRocketId.Value).Add(z => z.Id, id.Value));

        await form.WaitForStateAsync(() => form.FindAll("[role='alert']").Count > 0);
        await form.Find("[role='alert']").TextContent.Should().Contain("was not found");
        await form.FindAll("form").Count.Should().BeEqualTo(0);
        await ( await LaunchRecords(scope, rocketId).SingleAsync() ).Id.Should().BeEqualTo(id);
    }

    // The form's own services are bUnit's (the navigation manager, the renderer); the rest are the application's, of one scope as a circuit has.
    // LaunchPadValidator asks the IServiceProvider it is given for the validators, and bUnit gives a component its own container, which
    // doesn't reach the fallback, so the validators the application registers are registered there too.
    private static BunitContext Context(AsyncServiceScope scope)
    {
        var context = new BunitContext();
        context.Services.AddSampleCoreValidators();
        context.Services.AddFallbackServiceProvider(scope.ServiceProvider);
        return context;
    }

    private static AngleSharp.Dom.IElement Input<T>(IRenderedComponent<T> form, string member) where T : IComponent => form.Find($"[id='Model.{member}']");

    private static string[] Messages<T>(IRenderedComponent<T> form) where T : IComponent => [.. form.FindAll(".validation-message:not([hidden])").Select(z => z.TextContent)];

    private static IAsyncEnumerable<LaunchRecordModel> LaunchRecords(AsyncServiceScope scope, RocketId rocketId) =>
        scope.ServiceProvider.GetRequiredService<IMediator>().Stream(new GetRocketLaunchRecords.Request { Id = rocketId });

    private async Task<RocketId> CreateRocket(string serialNumber = "12345678901234")
    {
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider
                                .GetRequiredService<IMediator>()
                                .Send(new CreateRocket.Request { SerialNumber = serialNumber, Type = RocketType.Falcon9 }, TestContext.CancellationToken);
        return result.Value is CreateRocket.Response response ? response.Id : throw new InvalidOperationException($"The rocket was not created: {result.Value}");
    }

    private async Task<LaunchRecordId> CreateLaunchRecord(RocketId rocketId)
    {
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider
                                .GetRequiredService<IMediator>()
                                .Send(
                                     new CreateLaunchRecord.Request
                                     {
                                         RocketId = rocketId,
                                         Partner = "SpaceX",
                                         Payload = "Satellites",
                                         PayloadWeightKg = 1000,
                                         ScheduledLaunchDate = ScheduledLaunch,
                                     },
                                     TestContext.CancellationToken
                                 );
        return result.Value is CreateLaunchRecord.Response response
            ? response.Id
            : throw new InvalidOperationException($"The launch record was not created: {result.Value}");
    }
}
