using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Blazor;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.Blazor.Tests;

public partial class LaunchPadValidatorTests
{
    [Test]
    public async Task Adds_The_Messages_Of_The_Model_When_The_Form_Is_Validated()
    {
        var model = new Person { Name = "", Nickname = "", };
        var editContext = new EditContext(model);
        await using var renderer = await Render(editContext);

        await ( await editContext.ValidateAsync() ).Should().BeFalse();

        await editContext.GetValidationMessages(editContext.Field(nameof(Person.Name))).Should().BeEquivalentTo(["Name is required"], CollectionOrdering.Matching);
        await editContext.GetValidationMessages(editContext.Field(nameof(Person.Nickname))).Should().BeEquivalentTo(["Nickname must not be empty"], CollectionOrdering.Matching);
    }

    // Validation is asynchronous, whatever the rules are: the form's obsolete synchronous Validate can't wait for it, and says so.
    [Test]
    public async Task Refuses_The_Synchronous_Validation_Of_The_Form()
    {
        var editContext = new EditContext(new Person { Name = "", Nickname = "Countess", });
        await using var renderer = await Render(editContext);

#pragma warning disable CS0618 // the obsolete synchronous Validate is still how older forms ask
        await Assert.That(editContext.Validate).Throws<InvalidOperationException>();
#pragma warning restore CS0618
        await ( await editContext.ValidateAsync() ).Should().BeFalse();
        await editContext.GetValidationMessages().Should().BeEquivalentTo(["Name is required"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Validates_Only_The_Field_That_Changed()
    {
        var model = new Person { Name = "", Nickname = "", };
        var editContext = new EditContext(model);
        await using var renderer = await Render(editContext);

        editContext.NotifyFieldChanged(editContext.Field(nameof(Person.Name)));

        await editContext.GetValidationMessages().Should().BeEquivalentTo(["Name is required"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Clears_The_Messages_Once_The_Model_Is_Valid()
    {
        var model = new Person { Name = "", Nickname = "", };
        var editContext = new EditContext(model);
        await using var renderer = await Render(editContext);

        await editContext.ValidateAsync();
        model.Name = "Ada";
        model.Nickname = "Countess";

        await ( await editContext.ValidateAsync() ).Should().BeTrue();
        await editContext.GetValidationMessages().Should().BeEmpty();
    }

    [Test]
    public async Task Requires_A_Model_With_Rules()
    {
        var editContext = new EditContext(new Plain());
        await using var renderer = await Render(editContext);

        await Assert.That(async () => await editContext.ValidateAsync()).Throws<InvalidOperationException>();
    }

    // The form binds to the mutable view model; the rules are the immutable request's. A field is checked without making the request.
    [Test]
    public async Task Validates_A_View_Model_With_The_Rules_Of_The_Value_It_Makes()
    {
        var model = new PersonRequestViewModel { Name = "", Nickname = "Countess", };
        var editContext = new EditContext(model);
        await using var renderer = await Render(editContext);

        await ( await editContext.ValidateAsync() ).Should().BeFalse();
        await editContext.GetValidationMessages(editContext.Field(nameof(PersonRequestViewModel.Name))).Should().BeEquivalentTo(["Name must not be empty"], CollectionOrdering.Matching);
        await editContext.GetValidationMessages(editContext.Field(nameof(PersonRequestViewModel.Nickname))).Should().BeEmpty();

        model.Name = "Ada";
        editContext.NotifyFieldChanged(editContext.Field(nameof(PersonRequestViewModel.Name)));

        await editContext.GetValidationMessages().Should().BeEmpty();
    }

    // A field whose rule waits is pending until the rule has run; the others are validated at once.
    [Test]
    public async Task Shows_A_Field_As_Pending_While_Its_Rule_Waits()
    {
        var names = new Names();
        var model = new Account { UserName = "taken", Email = "", };
        var editContext = new EditContext(model);
        await using var renderer = await Render(editContext, services => services.AddSingleton(names));
        var userName = editContext.Field(nameof(Account.UserName));

        editContext.NotifyFieldChanged(editContext.Field(nameof(Account.Email)));
        await editContext.GetValidationMessages().Should().BeEquivalentTo(["Email must not be empty"], CollectionOrdering.Matching);

        editContext.NotifyFieldChanged(userName);
        await editContext.IsValidationPending(userName).Should().BeTrue();
        await editContext.GetValidationMessages(userName).Should().BeEmpty();

        names.Answer.SetResult(false);
        await WaitFor(() => !editContext.IsValidationPending(userName));

        await editContext.GetValidationMessages(userName).Should().BeEquivalentTo(["UserName is taken"], CollectionOrdering.Matching);
    }

    // The form's asynchronous validation awaits the rule that waits.
    [Test]
    public async Task Awaits_The_Rules_That_Wait_When_The_Form_Is_Validated()
    {
        var names = new Names();
        names.Answer.SetResult(false);
        var editContext = new EditContext(new Account { UserName = "taken", Email = "ada@example.com", });
        await using var renderer = await Render(editContext, services => services.AddSingleton(names));

        await ( await editContext.ValidateAsync() ).Should().BeFalse();
        await editContext.GetValidationMessages().Should().BeEquivalentTo(["UserName is taken"], CollectionOrdering.Matching);
    }

    // The messages of a form that has more to say than fits: the last one is the form's own, which its summary shows.
    [Test]
    public async Task Says_That_There_Are_More_Failures_Than_It_Shows()
    {
        var editContext = new EditContext(new Person { Name = "", Nickname = "", });
        await using var renderer = await Render(editContext, static services => services.Configure<ValidationLimits>(static limits => limits.MaxFailures = 1));

        await ( await editContext.ValidateAsync() ).Should().BeFalse();

        await editContext.GetValidationMessages()
                         .Should()
                         .BeEquivalentTo(["Name is required", "There are more failures than are listed here"], CollectionOrdering.Matching);
        await editContext.GetValidationMessages(editContext.Field("")).Should().BeEquivalentTo(["There are more failures than are listed here"], CollectionOrdering.Matching);
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }
    }

    private static async Task<HtmlRenderer> Render(EditContext editContext, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection().AddLogging().AddSingleton(new Names()).AddValidationBlazorTestsValidators();
        configure?.Invoke(services);
        var provider = services.BuildServiceProvider();
        var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.Dispatcher.InvokeAsync(
            () => renderer.RenderComponentAsync<Form>(ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(Form.EditContext)] = editContext, }))
        );
        return renderer;
    }

    [Validate]
    public class Person
    {
        [NotEmpty(Message = "{Name} is required")]
        public string Name { get; set; } = "";

        [NotEmpty]
        public string Nickname { get; set; } = "";
    }

    public class Plain
    {
        public string Name { get; set; } = "";
    }

    [Validate]
    public readonly record struct PersonRequest([property: NotEmpty] string Name, [property: NotEmpty] string Nickname);

    [Mutable<PersonRequest>]
    public sealed partial class PersonRequestViewModel;

    /// <summary>What knows which names are free: it answers when the test says so.</summary>
    public sealed class Names
    {
        public TaskCompletionSource<bool> Answer { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    [Validate]
    public sealed partial class Account
    {
        public string UserName { get; set; } = "";

        [NotEmpty]
        public string Email { get; set; } = "";

        [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
        private static void Validate(IValidationBuilder<Account> v, Names names) =>
            v.Ensure(x => x.UserName).MustAsync(async (name, cancellationToken) => await names.Answer.Task.WaitAsync(cancellationToken)).WithMessage("{Name} is taken");
    }

    // Stands in for an EditForm: cascades the edit context to the validator.
    private sealed class Form : ComponentBase
    {
        [Parameter]
        public EditContext EditContext { get; set; } = null!;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<CascadingValue<EditContext>>(0);
            builder.AddComponentParameter(1, nameof(CascadingValue<EditContext>.Value), EditContext);
            builder.AddComponentParameter(
                2,
                nameof(CascadingValue<EditContext>.ChildContent),
                (RenderFragment)( child =>
                                {
                                    child.OpenComponent<LaunchPadValidator>(3);
                                    child.CloseComponent();
                                } )
            );
            builder.CloseComponent();
        }
    }
}
