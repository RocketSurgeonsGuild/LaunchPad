using System.Linq.Expressions;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Blazor;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.Blazor.Tests;

[Validate]
public sealed class Pilot
{
    [NotEmpty]
    public string Name { get; set; } = "Ada";

    [LessThan(60, Severity = ValidationSeverity.Warning)]
    public int Age { get; set; } = 30;
}

[Validate]
public sealed class Stage
{
    [GreaterThan(0)]
    public int Thrust { get; set; } = 1;

    [ValidateNested]
    public Pilot? Engineer { get; set; }
}

/// <summary>Has no rules of its own: the launch has them.</summary>
public sealed class Pad
{
    public string Name { get; set; } = "";
}

public sealed partial class Launch
{
    public string Name { get; set; } = "Falcon";
    public int Crew { get; set; } = 1;
    public Pilot Pilot { get; set; } = new();
    public List<Stage> Stages { get; } = [new(), new()];
    public List<string> Tags { get; } = ["a", "b"];

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Launch> v, Checks checks)
    {
        v.Ensure(z => z.Name).NotEmpty().MustAsync(async (name, cancellationToken) => await checks.IsFree(name, cancellationToken)).WithMessage("{Name} is taken");
        v.Ensure(z => z.Crew).LessThan(8).WithSeverity(ValidationSeverity.Warning).LessThan(100);
        v.Ensure(z => z.Pilot).ValidateNested();
        v.Ensure(z => z.Stages).NotEmpty().ValidateNested();
        v.EnsureEach(z => z.Tags).NotEmpty().MaxLength(5).WithSeverity(ValidationSeverity.Info);
    }
}

/// <summary>Answers at once, or, for a name the test holds back, when the test says so.</summary>
public sealed class Checks
{
    public Dictionary<string, TaskCompletionSource<bool>> Held { get; } = [];
    public List<string> Cancelled { get; } = [];

    public async Task<bool> IsFree(string name, CancellationToken cancellationToken)
    {
        if (!Held.TryGetValue(name, out var held)) return true;
        await using var registration = cancellationToken.Register(() => Cancelled.Add(name));

        // Whoever answers late, whatever the token says, must not be shown either.
        return await held.Task;
    }
}

/// <summary>A form as a user sees it: what is beside each input, what the whole form says, and whether it is submitted.</summary>
public class FormTests
{
    private readonly Checks _checks = new();
    private readonly Launch _launch = new();
    private int _submitted;

    [Test]
    public async Task Is_Submitted_With_A_Warning_And_No_Error()
    {
        await using var context = Context();
        var form = Render(context);
        _launch.Crew = 9;

        await form.Find("form").SubmitAsync();

        await _submitted.Should().BeEqualTo(1);
        await Beside(form, "crew").Should().BeEquivalentTo(["validation-warning: Crew must be less than 8"], CollectionOrdering.Matching);
        await Texts(form, "ul.validation-notices li").Should().BeEquivalentTo(["Crew must be less than 8"], CollectionOrdering.Matching);
        await Texts(form, "ul.validation-errors li").Should().BeEmpty();
    }

    [Test]
    public async Task Is_Not_Submitted_With_An_Error_Beside_A_Warning()
    {
        await using var context = Context();
        var form = Render(context);
        _launch.Crew = 9;
        _launch.Pilot.Name = "";
        _launch.Tags[1] = "long tag";

        await form.Find("form").SubmitAsync();

        await _submitted.Should().BeEqualTo(0);
        await Beside(form, "crew").Should().BeEquivalentTo(["validation-warning: Crew must be less than 8"], CollectionOrdering.Matching);
        await Beside(form, "tag1").Should().HaveSingleItem();
        await Beside(form, "tag1").Single().Should().StartWith("validation-info: ");
        await Texts(form, "ul.validation-errors li").Should().BeEquivalentTo(["Name must not be empty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Shows_Each_Failure_Beside_Its_Own_Input()
    {
        await using var context = Context();
        _launch.Stages[1].Engineer = new() { Name = "", Age = 61 };
        var form = Render(context);
        _launch.Pilot.Name = "";
        _launch.Stages[1].Thrust = -1;
        _launch.Tags[0] = "";

        await form.Find("form").SubmitAsync();

        await _submitted.Should().BeEqualTo(0);
        await Beside(form, "pilot").Should().BeEquivalentTo(["validation-message: Name must not be empty"], CollectionOrdering.Matching);
        await Beside(form, "thrust0").Should().BeEmpty();
        await Beside(form, "thrust1").Should().BeEquivalentTo(["validation-message: Thrust must be greater than 0"], CollectionOrdering.Matching);
        await Beside(form, "engineer1").Should().BeEquivalentTo(["validation-message: Name must not be empty"], CollectionOrdering.Matching);
        await Beside(form, "tag0").Should().BeEquivalentTo(["validation-message: Tags must not be empty"], CollectionOrdering.Matching);
        await Beside(form, "tag1").Should().BeEmpty();
        await Beside(form, "name").Should().BeEmpty();
    }

    [Test]
    public async Task Takes_The_Message_Of_A_Nested_Input_Away_Once_The_Value_Is_Right()
    {
        await using var context = Context();
        _launch.Stages[1].Engineer = new() { Name = "" };
        var form = Render(context);
        _launch.Pilot.Name = "";
        _launch.Stages[1].Thrust = -1;
        _launch.Tags[0] = "";
        await form.Find("form").SubmitAsync();

        await Change(form, "pilot", "Grace");
        await Beside(form, "pilot").Should().BeEmpty();
        await Beside(form, "thrust1").Should().HaveSingleItem();
        await Change(form, "thrust1", "5");
        await Beside(form, "thrust1").Should().BeEmpty();
        await Change(form, "engineer1", "Mary");
        await Beside(form, "engineer1").Should().BeEmpty();
        await Beside(form, "tag0").Should().HaveSingleItem();
        await Change(form, "tag0", "x");

        await Texts(form, "ul.validation-errors li").Should().BeEmpty();
        await _submitted.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Validates_A_Nested_Input_When_It_Changes()
    {
        await using var context = Context();
        var form = Render(context);

        await Change(form, "thrust0", "-3");
        await Change(form, "pilot", "");
        await Change(form, "crew", "9");

        await Beside(form, "thrust0").Should().BeEquivalentTo(["validation-message: Thrust must be greater than 0"], CollectionOrdering.Matching);
        await Beside(form, "thrust1").Should().BeEmpty();
        await Beside(form, "pilot").Should().BeEquivalentTo(["validation-message: Name must not be empty"], CollectionOrdering.Matching);
        await Beside(form, "crew").Should().BeEquivalentTo(["validation-warning: Crew must be less than 8"], CollectionOrdering.Matching);

        await Change(form, "crew", "2");
        await Beside(form, "crew").Should().BeEmpty();
    }

    // The messages belong to the stage, wherever it is in the list, and go when it goes.
    [Test]
    public async Task Keeps_The_Messages_With_The_Item_They_Are_About()
    {
        await using var context = Context();
        var form = Render(context);
        await Change(form, "thrust1", "-3");

        _launch.Stages.RemoveAt(0);
        form.Render();
        await Beside(form, "thrust0").Should().HaveSingleItem();
        _launch.Stages.RemoveAt(0);
        await Change(form, "crew", "3");

        await Texts(form, "ul.validation-errors li").Should().BeEmpty();
    }

    [Test]
    public async Task Shows_Only_What_The_Last_Change_Of_A_Field_Comes_To()
    {
        await using var context = Context();
        var form = Render(context);
        var (first, second) = (_checks.Held["first"] = new(), _checks.Held["second"] = new());

        await Change(form, "name", "first");
        await Change(form, "name", "second");
        await _checks.Cancelled.Should().BeEquivalentTo(["first"], CollectionOrdering.Matching);
        second.SetResult(true);
        await form.WaitForStateAsync(() => !form.Instance.EditContext.IsValidationPending(form.Instance.EditContext.Field("Name")));

        // The first one says that the name is taken, when nobody waits for it any more.
        first.SetResult(false);
        await form.InvokeAsync(static () => Task.Delay(50));

        await Beside(form, "name").Should().BeEmpty();
        await form.Instance.EditContext.GetValidationMessages().Should().BeEmpty();
    }

    [Test]
    public async Task Leaves_Nothing_Behind_When_The_Validator_Goes_Away()
    {
        await using var context = Context();
        var form = Render(context);
        await Change(form, "crew", "9");
        await Change(form, "pilot", "");

        form.Render(static parameters => parameters.Add(z => z.HasValidator, false));

        await form.Instance.EditContext.GetValidationMessages().Should().BeEmpty();
        await form.Instance.EditContext.GetValidationNotices().Should().BeEmpty();
    }

    private BunitContext Context()
    {
        var context = new BunitContext();
        context.Services.AddSingleton(_checks).AddSingleton(new LaunchPadValidatorTests.Names()).AddValidationBlazorTestsValidators();
        return context;
    }

    private IRenderedComponent<LaunchForm> Render(BunitContext context) =>
        context.Render<LaunchForm>(parameters => parameters.Add(z => z.EditContext, new(_launch)).Add(z => z.Submitted, () => _submitted++));

    private static Task Change(IRenderedComponent<LaunchForm> form, string input, string value) => form.Find("#" + input + " input").ChangeAsync(new() { Value = value });

    private static string[] Texts(IRenderedComponent<LaunchForm> form, string selector) => [.. form.FindAll(selector).Select(static z => z.TextContent)];

    // The form's own component leaves an empty element for messages that come later.
    private static string[] Beside(IRenderedComponent<LaunchForm> form, string input) =>
        [.. form.FindAll("#" + input + " div").Where(static z => z.TextContent.Length > 0).Select(static z => z.ClassName + ": " + z.TextContent)];

    private sealed class LaunchForm : ComponentBase
    {
        [Parameter]
        public EditContext EditContext { get; set; } = null!;

        [Parameter]
        public EventCallback Submitted { get; set; }

        [Parameter]
        public bool HasValidator { get; set; } = true;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            var launch = (Launch)EditContext.Model;
            builder.OpenComponent<EditForm>(0);
            builder.AddComponentParameter(1, nameof(EditForm.EditContext), EditContext);
            builder.AddComponentParameter(2, nameof(EditForm.OnValidSubmit), EventCallback.Factory.Create<EditContext>(this, () => Submitted.InvokeAsync()));
            builder.AddComponentParameter(3, nameof(EditForm.ChildContent), (RenderFragment<EditContext>)( _ => Content ));
            builder.CloseComponent();

            void Content(RenderTreeBuilder form)
            {
                if (HasValidator)
                {
                    form.OpenComponent<LaunchPadValidator>(0);
                    form.CloseComponent();
                }

                form.OpenComponent<ValidationSummary>(1);
                form.CloseComponent();
                form.OpenComponent<ValidationNoticeSummary>(2);
                form.CloseComponent();
                Input(form, "name", () => launch.Name, value => launch.Name = value);
                Input(form, "crew", () => launch.Crew, value => launch.Crew = value);
                Input(form, "pilot", () => launch.Pilot.Name, value => launch.Pilot.Name = value);
                for (var i = 0; i < launch.Stages.Count; i++)
                {
                    var stage = launch.Stages[i];
                    Input(form, "thrust" + i, () => stage.Thrust, value => stage.Thrust = value);
                    if (stage.Engineer is { } engineer) Input(form, "engineer" + i, () => engineer.Name, value => engineer.Name = value);
                }

                for (var i = 0; i < launch.Tags.Count; i++)
                {
                    var index = i;
                    Input(form, "tag" + i, () => launch.Tags[index], value => launch.Tags[index] = value);
                }
            }
        }

        private void Input<TValue>(RenderTreeBuilder form, string id, Expression<Func<TValue>> field, Action<TValue> set)
        {
            form.OpenElement(10, "section");
            form.SetKey(id);
            form.AddAttribute(11, "id", id);
            if (typeof(TValue) == typeof(string))
            {
                form.OpenComponent<InputText>(12);
            }
            else
            {
                form.OpenComponent<InputNumber<TValue>>(12);
            }

            form.AddComponentParameter(13, "Value", field.Compile()());
            form.AddComponentParameter(14, "ValueChanged", EventCallback.Factory.Create(this, set));
            form.AddComponentParameter(15, "ValueExpression", field);
            form.CloseComponent();
            form.OpenComponent<ValidationMessage<TValue>>(16);
            form.AddComponentParameter(17, "For", field);
            form.CloseComponent();
            form.OpenComponent<ValidationNotice<TValue>>(18);
            form.AddComponentParameter(19, "For", field);
            form.CloseComponent();
            form.CloseElement();
        }
    }
}
