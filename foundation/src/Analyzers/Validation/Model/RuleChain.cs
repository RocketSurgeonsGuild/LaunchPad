namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>The method that checks a rule: the <c>[ValidationRule]</c> of the extension method that declares it says which.</summary>
internal readonly record struct RuleCheck(string Container, string Method);

/// <summary>One rule of a chain, before the chain is written.</summary>
internal sealed class ChainRule
{
    /// <summary>The expression that says whether the value is valid.</summary>
    public string Check { get; set; } = "";

    public bool IsAsync { get; set; }
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
    public string Severity { get; set; } = "Error";
    public List<(string Name, string Expression)> Placeholders { get; } = [];
    public List<string> Conditions { get; } = [];
    public string Manifest { get; set; } = "";
    public UnpublishedPattern? NotPublished { get; set; }
}

/// <summary>A chain of rules about one member, or about each item of one.</summary>
/// <param name="member">The member; empty for the whole value.</param>
/// <param name="collection">The collection whose items the rules are about, or null.</param>
/// <param name="number">The number of the loop over that collection.</param>
/// <param name="value">The value the rules are about.</param>
internal sealed class RuleChain(string member, string? collection, string number, string value)
{
    public string Member { get; } = member;
    public string? Collection { get; } = collection;
    public string Number { get; } = number;
    public string Value { get; } = value;

    /// <summary>What messages call the member.</summary>
    public string DisplayName { get; set; } = member;

    /// <summary>Whether a rule is checked only where none before it failed.</summary>
    public bool StopsOnFailure { get; set; }

    /// <summary>The local functions the lambdas of the chain became.</summary>
    public List<string> Functions { get; } = [];

    public List<ChainRule> Rules { get; } = [];
}
