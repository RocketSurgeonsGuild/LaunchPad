using System.Collections.Immutable;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Blazor;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.Blazor.Tests;

public sealed partial class Labels
{
    public string Name { get; set; } = "x";
    public ImmutableArray<string> Tags { get; set; } = ["a", "b"];

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Labels> v)
    {
        v.Ensure(z => z.Name).NotEmpty();
        v.EnsureEach(z => z.Tags).NotEmpty();
    }
}

public sealed class Engine
{
    public string Name { get; set; } = "Merlin";
}

public sealed class Section
{
    public int Thrust { get; set; } = 1;
    public List<Engine> Engines { get; } = [new(), new()];
    public List<string> Notes { get; } = ["n"];
}

/// <summary>Has the rules of everything in it.</summary>
public sealed partial class Assembly
{
    public List<Section> Sections { get; } = [new()];

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Assembly> v) =>
        v.EnsureEach(
            z => z.Sections,
            s =>
            {
                s.Ensure(z => z.Thrust).GreaterThan(0);
                s.EnsureEach(z => z.Engines, e => e.Ensure(z => z.Name).NotEmpty());
                s.EnsureEach(z => z.Notes).NotEmpty();
            }
        );
}

[Validate]
public sealed class Part
{
    [NotEmpty]
    public string Name { get; set; } = "Valve";

    public int Mass { get; set; } = 1;
}

/// <summary>Its parts have rules of their own, and here some more.</summary>
public sealed partial class Kit
{
    public List<Part> Parts { get; } = [new(), new()];

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Kit> v)
    {
        v.Ensure(z => z.Parts).ValidateNested();
        v.EnsureEach(z => z.Parts, p => p.Ensure(z => z.Mass).GreaterThan(0));
    }
}

[Validate]
public sealed record Commander([property: NotEmpty] string Name);

[Validate]
public sealed record Mission
{
    public Mission(string title, Commander commander, Part? payload)
    {
        ArgumentException.ThrowIfNullOrEmpty(title);
        Title = title;
        Commander = commander;
        Payload = payload;
    }

    [MinLength(3)]
    public string Title { get; init; }

    [ValidateNested]
    public Commander Commander { get; init; }

    [ValidateNested]
    public Part? Payload { get; init; }
}

[Mutable<Commander>]
public sealed partial class CommanderModel;

[Mutable<Mission>]
public sealed partial class MissionModel
{
    public CommanderModel Commander { get; set; } = new() { Name = "Ada" };
}

public sealed partial class Tags
{
    public List<string> Items { get; } = ["", "", "", "", ""];

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Tags> v) => v.EnsureEach(z => z.Items).NotEmpty();
}

[Validate]
public sealed partial class Account
{
    [NotEmpty]
    public string First { get; set; } = "Ada";

    public string User { get; set; } = "ada";

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Account> v, Checks checks) => v.Ensure(z => z.User).MustAsync(async (user, cancellationToken) => await checks.IsFree(user, cancellationToken));
}

[Validate]
public sealed class Accounts
{
    [ValidateNested]
    public List<Account> Items { get; } = [new(), new() { User = "held" }];
}

[Validate]
public sealed class Node
{
    [NotEmpty]
    public string Name { get; set; } = "n";

    [ValidateNested]
    public List<Node> Links { get; } = [];
}

/// <summary>The models a form can have, and what changes while its rules run.</summary>
public class ModelShapeTests
{
    private readonly Checks _checks = new();

    // An input can't be bound to an item of a value type: the message is the form's.
    [Test]
    public async Task Should_Say_What_Is_Wrong_With_An_Item_Of_An_Immutable_Array()
    {
        await using var form = new Form(new Labels { Tags = ["a", ""] }, _checks);

        await ( await form.Submit() ).Should().BeFalse();
        await form.Messages().Should().BeEquivalentTo(["Tags must not be empty"], CollectionOrdering.Matching);

        ( (Labels)form.Context.Model ).Tags = ["a", "b"];
        await form.Change(form.Context.Model, "Tags");
        await form.Messages().Should().BeEmpty();
    }

    [Test]
    public async Task Should_Find_The_Items_Of_An_Item()
    {
        var model = new Assembly();
        await using var form = new Form(model, _checks);
        var (section, engine) = (model.Sections[0], model.Sections[0].Engines[1]);
        (section.Notes[0], engine.Name) = ("", "");

        await ( await form.Submit() ).Should().BeFalse();
        await form.Messages(section.Notes, "0").Should().HaveSingleItem();
        await form.Messages(engine, "Name").Should().HaveSingleItem();

        engine.Name = "Raptor";
        await form.Change(engine, "Name");
        await form.Messages(engine, "Name").Should().BeEmpty();
        await form.Messages(section.Notes, "0").Should().HaveSingleItem();

        section.Notes[0] = "x";
        await form.Change(section.Notes, "0");
        await form.Messages().Should().BeEmpty();

        section.Thrust = -1;
        await form.Change(section, "Thrust");
        await form.Messages(section, "Thrust").Should().HaveSingleItem();
    }

    [Test]
    public async Task Should_Validate_An_Input_With_The_Rules_Of_The_Object_And_Of_The_One_It_Is_In()
    {
        var model = new Kit();
        await using var form = new Form(model, _checks);
        (model.Parts[1].Name, model.Parts[1].Mass) = ("", -5);

        await form.Change(model.Parts[1], "Mass");
        await form.Messages(model.Parts[1], "Mass").Should().HaveSingleItem();
        await form.Messages(model.Parts[1], "Name").Should().BeEmpty();
        await form.Change(model.Parts[1], "Name");
        await form.Messages(model.Parts[1], "Name").Should().HaveSingleItem();

        model.Parts[1].Mass = 5;
        await form.Change(model.Parts[1], "Mass");
        await form.Messages().Should().BeEquivalentTo(["Name must not be empty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Find_The_View_Models_In_A_View_Model()
    {
        var model = new MissionModel { Title = "Moon", Payload = new() };
        await using var form = new Form(model, _checks);
        (model.Commander.Name, model.Payload!.Name) = ("", "");

        await ( await form.Submit() ).Should().BeFalse();
        await form.Messages(model.Commander, "Name").Should().HaveSingleItem();
        await form.Messages(model.Payload, "Name").Should().HaveSingleItem();

        model.Commander.Name = "Grace";
        await form.Change(model.Commander, "Name");
        await form.Messages(model.Commander, "Name").Should().BeEmpty();
        model.Payload.Name = "Probe";
        await form.Change(model.Payload, "Name");
        await form.Messages().Should().BeEmpty();
        await ( await form.Submit() ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Validate_A_View_Model_Whose_Type_Cannot_Be_Made_Yet()
    {
        var model = new MissionModel { Title = "", Payload = new() };
        await using var form = new Form(model, _checks);
        model.Commander.Name = "";

        await form.Change(model, "Title");
        await form.Change(model.Commander, "Name");

        await form.Messages(model, "Title").Should().HaveSingleItem();
        await form.Messages(model.Commander, "Name").Should().HaveSingleItem();
    }

    [Test]
    public async Task Should_Not_Say_Beside_A_Right_Input_That_There_Are_More_Failures()
    {
        var model = new Tags();
        await using var form = new Form(model, _checks, 2);

        model.Items[4] = "fine";
        await form.Change(model.Items, "4");
        await form.Messages().Should().BeEmpty();
        model.Items[4] = "";
        await form.Change(model.Items, "4");
        await form.Messages(model.Items, "4").Should().BeEquivalentTo(["Items must not be empty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Take_The_Message_Of_An_Item_Away_With_The_Item()
    {
        var model = new Tags();
        model.Items.RemoveRange(0, 3);
        await using var form = new Form(model, _checks);
        await form.Submit();
        await form.Messages().Should().HaveCount(2);

        model.Items.RemoveAt(1);
        model.Items[0] = "x";
        await form.Change(model.Items, "0");

        await form.Messages().Should().BeEmpty();
    }

    [Test]
    public async Task Should_Not_Submit_What_Was_Changed_While_The_Rules_Ran()
    {
        var model = new Account { User = "held" };
        var held = _checks.Held["held"] = new();
        await using var form = new Form(model, _checks);

        var submit = form.Submit();
        model.First = "";
        await form.Change(model, "First");
        held.SetResult(true);

        await ( await submit ).Should().BeFalse();
        await form.Messages(model, "First").Should().HaveSingleItem();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Submit_A_Form_Whose_Validator_Went_Away(bool isReplaced)
    {
        var model = new Account { First = "", User = "held" };
        var held = _checks.Held["held"] = new();
        await using var form = new Form(model, _checks);

        var submit = form.Submit();
        if (isReplaced)
        {
            form.Replace(new Account());
        }
        else
        {
            form.RemoveValidator();
        }

        held.SetResult(true);

        await ( await submit ).Should().BeFalse();
    }

    [Test]
    public async Task Should_Show_The_Message_At_An_Item_That_Moved_While_Its_Rules_Ran()
    {
        var model = new Accounts();
        var held = _checks.Held["held"] = new();
        await using var form = new Form(model, _checks);
        var item = model.Items[1];

        await form.Change(item, "User");
        model.Items.RemoveAt(0);
        held.SetResult(false);
        await form.Settled(item, "User");

        await form.Messages(item, "User").Should().HaveSingleItem();
        _checks.Held.Clear();
        await form.Change(item, "User");
        await form.Settled(item, "User");
        await form.Messages().Should().BeEmpty();
    }

    [Test]
    public async Task Should_Put_The_Attributes_Of_The_Application_On_The_Notices()
    {
        await using var bunit = new BunitContext();
        var model = new Pilot { Age = 61 };
        bunit.Services.AddSingleton(_checks).AddSingleton(new LaunchPadValidatorTests.Names()).AddValidationBlazorTestsValidators();
        var context = new EditContext(model);
        var rendered = bunit.Render<CascadingValue<EditContext>>(
            parameters => parameters
                         .Add(z => z.Value, context)
                         .AddChildContent<LaunchPadValidator>()
                         .AddChildContent<ValidationNotice<int>>(notice => notice.Add(z => z.For, () => model.Age).AddUnmatched("data-field", "age"))
                         .AddChildContent<ValidationNoticeSummary>(static summary => summary.AddUnmatched("id", "notices"))
        );

        await rendered.InvokeAsync(() => context.ValidateAsync());

        await rendered.Find("div[data-field=age]").TextContent.Should().BeEqualTo("Age must be less than 60");
        await rendered.Find("ul#notices li").TextContent.Should().BeEqualTo("Age must be less than 60");
    }

    // Every object is reached over every path through the others: more than there is time for.
    [Test]
    [Timeout(10_000)]
    public async Task Should_Look_Into_Each_Object_Once(CancellationToken cancellationToken)
    {
        var nodes = Enumerable.Range(0, 30).Select(static _ => new Node()).ToArray();
        foreach (var node in nodes)
        {
            node.Links.AddRange(nodes.Where(z => z != node));
        }

        await using var form = new Form(nodes[0], _checks);
        nodes[7].Name = "";
        await form.Change(nodes[7], "Name");
        await form.Messages(nodes[7], "Name").Should().HaveSingleItem();
    }

    private sealed class Form : IAsyncDisposable
    {
        private readonly BunitContext _bunit = new();
        private readonly IRenderedComponent<CascadingValue<EditContext>> _rendered;

        public Form(object model, Checks checks, int maxFailures = 100)
        {
            _bunit.Services.AddSingleton(checks).AddSingleton(new LaunchPadValidatorTests.Names()).AddValidationBlazorTestsValidators();
            _bunit.Services.Configure<ValidationLimits>(limits => limits.MaxFailures = maxFailures);
            Context = new(model);
            _rendered = _bunit.Render<CascadingValue<EditContext>>(parameters => parameters.Add(z => z.Value, Context).AddChildContent<LaunchPadValidator>());
        }

        public EditContext Context { get; }

        public Task<bool> Submit() => _rendered.InvokeAsync(() => Context.ValidateAsync());
        public Task Change(object owner, string member) => _rendered.InvokeAsync(() => Context.NotifyFieldChanged(new(owner, member)));
        public string[] Messages() => [.. Context.GetValidationMessages()];
        public string[] Messages(object owner, string member) => [.. Context.GetValidationMessages(new FieldIdentifier(owner, member))];
        public void Replace(object model) => _rendered.Render(parameters => parameters.Add(z => z.Value, new(model)));
        public void RemoveValidator() => _rendered.Render(parameters => parameters.Add(z => z.Value, Context).Add(z => z.ChildContent, (RenderFragment?)null));
        public ValueTask DisposeAsync() => _bunit.DisposeAsync();

        // bUnit's own wait looks again only when something renders, which nothing here does once the rules of a field have run.
        public async Task Settled(object owner, string member)
        {
            using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            while (await _rendered.InvokeAsync(() => Context.IsValidationPending(new FieldIdentifier(owner, member)))) await Task.Delay(5, patience.Token);
        }
    }
}
