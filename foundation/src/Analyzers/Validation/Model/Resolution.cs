using System.Collections.Immutable;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>
///     Everything that declares rules for one type in this compilation (the attributes of its members, the functions and classes that
///     validate it), and, once resolved, the validators of other types its own validator runs.
/// </summary>
/// <remarks>
///     A validator holds only the rules declared for its type. The rules of a base class or an interface stay in that type's validator, and
///     every validator of a type that derives from it calls it. The rules <c>[InheritFrom]</c> and <c>Include</c> bring are called member by
///     member, from the rule method of the member that was copied.
/// </remarks>
internal sealed class MergedModel(TargetModel target)
{
    public TargetModel Target { get; } = target;
    public IReadOnlyList<MemberModel> Members { get; set; } = [];
    public List<ContributorModel> Contributors { get; } = [];
    public LinkModel? Links { get; set; }

    /// <summary>The rule methods of the validator, one for each member with rules, in the order they run.</summary>
    public List<ResolvedMember> Resolved { get; } = [];

    /// <summary>The validators of the types this one is: of its base classes and interfaces, and, for a type of another assembly, of the type.</summary>
    public List<SourceRef> Sources { get; } = [];

    /// <summary>For the view model of a <c>[Mutable]</c> type: the type it is of, which its whole value is validated as.</summary>
    public MutableLinkModel? Mutable { get; set; }

    /// <summary>Whether the validator of the type the view model is of is asked of the service provider when it is first used.</summary>
    public bool MutableLazy { get; set; }

    /// <summary>The type the view model is of, when this compilation has rules for it.</summary>
    public MergedModel? MutableTarget { get; set; }

    /// <summary>For a view model: the rule methods of the type it is of that can check one of its members.</summary>
    public Dictionary<string, List<CarriedCall>> MutableMembers { get; } = [with(StringComparer.Ordinal)];

    /// <summary>The rules of the members a view model has too, those that can't be applied to one of its members alone included.</summary>
    public List<SourceMemberRef> MutableRules { get; } = [];

    /// <summary>Whether a rule declared for the type waits.</summary>
    public bool DeclaredAsync { get; set; }

    /// <summary>Whether the type is validated asynchronously only: a rule waits, here or in a validator this one runs.</summary>
    public bool IsAsync { get; set; }

    /// <summary>Whether a rule method reads what the validator was made with: services, class validators, the validators of members.</summary>
    public bool NeedsInstance { get; set; }

    public ResolutionState State { get; set; }

    /// <summary>Whether a validator is written: the type has rules, or is something that has.</summary>
    public bool WillEmit => Resolved.Count > 0 || Sources.Count > 0 || Mutable is not null;

    /// <summary>Whether the validator can't outlive a scope: it, or a validator it holds, takes services.</summary>
    public bool IsScoped => NeedsInstance || Mutable is not null || InstanceSources.Any();

    /// <summary>Whether the validator can be public: the type is, and so is everything its constructor takes.</summary>
    public bool IsPublic =>
        Target.IsPublic
     && Contributors.All(static z => z.IsClass ? z.IsPublic : z.Dependencies.All(static d => d.IsPublic))
     && InstanceSources.All(static z => z.IsPublic);

    public IEnumerable<string> ClassValidators => Contributors.Where(static z => z.IsClass).Select(static z => z.Container).Distinct(StringComparer.Ordinal);

    /// <summary>The validators this one is given: those it calls a rule method of that is not static.</summary>
    public IEnumerable<SourceRef> InstanceSources =>
        Sources
           .Where(static z => !z.IsStatic)
           .Concat(Resolved.SelectMany(static z => z.Carried).Where(static z => !z.Member.IsStatic).Select(static z => z.Source))
           .Concat(MutableMembers.Values.SelectMany(static z => z).Where(static z => !z.Member.IsStatic).Select(static z => z.Source))
           .GroupBy(static z => z.Validator, StringComparer.Ordinal)
           .Select(static z => z.First());

    public SourceRef AsSource => field ??= new(this);
}

internal enum ResolutionState
{
    None,
    InProgress,
    Done,
}

/// <summary>A rule method another validator has, and which validator.</summary>
internal sealed record CarriedCall(SourceRef Source, SourceMemberRef Member);

/// <summary>The rule method of one member: everything declared for it, in the order it runs.</summary>
internal sealed class ResolvedMember(string name, string type)
{
    /// <summary>The member, or empty for the rules about the whole value.</summary>
    public string Name { get; } = name;

    public string Type { get; } = type;
    public string Method => Name.Length == 0 ? "Ensure_Value" : "Ensure" + Name;

    /// <summary>The rules of the member's attributes.</summary>
    public MemberModel? Attributes { get; set; }

    /// <summary>The rule methods of the types the member was copied from.</summary>
    public List<CarriedCall> Carried { get; } = [];

    /// <summary>The rule methods written from the functions and classes that validate the type.</summary>
    public List<(ContributorModel Contributor, ContributedMemberModel Member)> Contributed { get; } = [];

    /// <summary>The other members the method takes the values of.</summary>
    public List<ReadModel> Reads { get; } = [];

    public bool IsAsync { get; set; }

    /// <summary>
    ///     Whether the member's validator is asked of the service provider when it is first used, and not given to the constructor: making
    ///     it takes this validator, or it can't be named in the constructor's signature.
    /// </summary>
    public bool NestedLazy { get; set; }

    /// <summary>Whether the method reads what the validator was made with, and so is not static.</summary>
    public bool NeedsInstance { get; set; }

    /// <summary>Whether a rule of the member waits, as things stand: one of its own, or one of a rule method it calls.</summary>
    public bool Waits => Nested is not null || Contributed.Any(static z => z.Member.IsAsync) || Carried.Any(static z => z.Member.IsAsync);

    /// <summary>Whether the method reads what the validator was made with, as things stand.</summary>
    public bool ReadsInstance => TakesServices || Carried.Any(static z => !z.Member.IsStatic);

    /// <summary>Whether what is declared for the member here takes a service, a class validator or the validator of the member.</summary>
    public bool TakesServices =>
        Nested is not null || Contributed.Any(static z => z.Contributor.IsClass || z.Contributor.Dependencies.Any(static d => !d.IsCancellationToken));

    public bool ReadsValue => Name.Length == 0 || Attributes is { ReadsValue: true } || Contributed.Any(static z => z.Member.ReadsValue);

    public NestedModel? Nested => Attributes?.Nested ?? Contributed.Select(static z => z.Member.Nested).FirstOrDefault(static z => z is not null);

    public IEnumerable<string> Rules =>
        ( Attributes?.Rules.Select(static z => z.Manifest) ?? [] )
       .Concat(Carried.SelectMany(static z => z.Member.Rules))
       .Concat(Contributed.SelectMany(static z => z.Member.Manifest));

    public string ReadParameter(string member) => Reads.First(z => z.Name == member).Parameter;

    public void AddRead(string member, string type)
    {
        if (Reads.Any(z => z.Name == member)) return;
        var parameter = char.ToLowerInvariant(member[0]) + member[1..];
        if (parameter is "value" or "instance" or "sink" or "cancellationToken" || Reads.Any(z => z.Parameter == parameter)) parameter = "other" + member;
        Reads.Add(new(member, parameter, type));
    }
}

/// <summary>A validator whose rules another runs: one this compilation writes, or one of a referenced assembly.</summary>
internal sealed class SourceRef
{
    private readonly SourceModel? _referenced;
    private List<SourceMemberRef>? _members;

    public SourceRef(MergedModel local) => Local = local;

    public SourceRef(SourceModel referenced) => _referenced = referenced;

    public MergedModel? Local { get; }
    public string Target => Local?.Target.Type ?? _referenced!.Target;
    public string Validator => Local?.Target.ValidatorFullName ?? _referenced!.Validator;
    public IEnumerable<string> Reaches => _referenced?.Reaches ?? [];
    public bool IsStatic => Local is { } local ? !local.NeedsInstance : _referenced!.IsStatic;
    public bool IsPublic => Local?.IsPublic ?? _referenced!.IsPublic;
    public bool HasDeclared => Local is { } local ? local.Resolved.Count > 0 : _referenced!.HasDeclared;
    public bool DeclaredAsync => Local?.DeclaredAsync ?? _referenced!.DeclaredAsync;

    public IReadOnlyList<SourceMemberRef> Members =>
        _members ??= Local is { } local
            ? [.. local.Resolved.Select(static z => new SourceMemberRef(z))]
            : [.. _referenced!.Members.Select(static z => new SourceMemberRef(z))];
}

/// <summary>A rule method of a validator, as another calls it.</summary>
internal sealed class SourceMemberRef
{
    private readonly ResolvedMember? _local;
    private readonly SourceMemberModel? _referenced;

    public SourceMemberRef(ResolvedMember local) => _local = local;

    public SourceMemberRef(SourceMemberModel referenced) => _referenced = referenced;

    public string Member => _local?.Name ?? _referenced!.Member;
    public string Method => _local?.Method ?? _referenced!.Method;
    public string Type => _local?.Type ?? _referenced!.Type;
    public bool IsStatic => _local is { } local ? !local.NeedsInstance : _referenced!.IsStatic;
    public bool IsAsync => _local?.IsAsync ?? _referenced!.IsAsync;
    public bool ReadsValue => _local?.ReadsValue ?? _referenced!.ReadsValue;
    public IEnumerable<string> Reads => _local is { } local ? local.Reads.Select(static z => z.Name) : _referenced!.Reads;
    public IEnumerable<string> Rules => _local is { } local ? local.Rules : _referenced!.Rules;
}

/// <summary>
///     Puts together what the compilation declares for each type, then decides what each validator runs: which other validators, which of
///     their rule methods, and whether any of it waits.
/// </summary>
internal sealed class Resolver
{
    private readonly Dictionary<string, MergedModel> _byType = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, SourceRef> _referenced = [with(StringComparer.Ordinal)];

    private readonly List<UncarriedRule> _uncarried = [];

    /// <summary>Puts together what each type is validated by, and finds the rules a validator can't take from another type.</summary>
    /// <param name="attributed">The types whose members carry rules.</param>
    /// <param name="contributed">The functions and class validators, in the order their rules run.</param>
    public static (IReadOnlyList<MergedModel> Models, IReadOnlyList<UncarriedRule> Uncarried) Resolve(
        ImmutableArray<ValidatedTypeModel> attributed,
        EquatableArray<ContributorModel> contributed
    )
    {
        var resolver = new Resolver();
        foreach (var model in attributed)
        {
            var merged = resolver.For(model.Target);
            merged.Members = model.Members.Items;
            merged.Links = model.Links;
        }

        foreach (var model in contributed)
        {
            var merged = resolver.For(model.Target);
            merged.Contributors.Add(model);
            merged.Links ??= model.Links;
        }

        var all = resolver._byType.Values.OrderBy(static z => z.Target.ValidatorFullName, StringComparer.Ordinal).ToList();
        foreach (var model in all)
        {
            resolver.Structure(model);
        }

        resolver.Flags(all);
        foreach (var model in all)
        {
            resolver.Cycles(model);
        }

        return ([.. all.Where(static z => z.WillEmit)], resolver._uncarried);
    }

    private MergedModel For(TargetModel target)
    {
        if (!_byType.TryGetValue(target.Type, out var merged)) _byType.Add(target.Type, merged = new(target));
        return merged;
    }

    // The validators that hold rules for a type: those of referenced assemblies, then the one this compilation writes.
    private IEnumerable<SourceRef> SourcesOf(SourceLinkModel link, MergedModel self)
    {
        foreach (var referenced in link.Referenced)
        {
            if (!_referenced.TryGetValue(referenced.Validator, out var source)) _referenced.Add(referenced.Validator, source = new(referenced));
            yield return source;
        }

        if (_byType.TryGetValue(link.Type, out var local) && !ReferenceEquals(local, self))
        {
            Structure(local);
            yield return local.AsSource;
        }
    }

    private void Structure(MergedModel model)
    {
        if (model.State != ResolutionState.None) return;
        model.State = ResolutionState.InProgress;

        ResolvedMember Member(string name, string type)
        {
            if (model.Resolved.FirstOrDefault(z => z.Name == name) is { } existing) return existing;
            var member = new ResolvedMember(name, type);
            model.Resolved.Add(member);
            return member;
        }

        foreach (var member in model.Members)
        {
            var resolved = Member(member.Name, member.Type);
            resolved.Attributes = member;
            foreach (var read in member.Reads)
            {
                resolved.Reads.Add(read);
            }
        }

        var declared = ByName(model.Links?.Declared ?? EquatableArray<CopiedMemberModel>.Empty);
        var links = ( model.Links?.Inherits.Items ?? [] ).Select((link, index) => (Link: link, Owner: model.Target.Type, Index: index));
        var includes = model.Contributors.SelectMany(static z => z.Includes.Select((link, index) => (Link: link, Owner: z.HintName, Index: index)));
        foreach (var (link, owner, index) in links.Concat(includes))
        {
            var copied = ByName(link.Members);
            foreach (var source in SourcesOf(link.Source, model))
            {
                foreach (var rule in source.Members)
                {
                    if (rule.Member.Length == 0 || !copied.TryGetValue(rule.Member, out var type)) continue;
                    if (Refusal(rule, link.Name, type, name => copied.ContainsKey(name) || declared.ContainsKey(name)) is { } reason)
                    {
                        _uncarried.Add(new(owner, index, new[] { rule.Member, link.Name, model.Target.DocumentationName, reason }.ToEquatableArray()));
                        continue;
                    }

                    var resolved = Member(rule.Member, type);
                    // [InheritFrom] and Include of the same type bring the same rules: they run once.
                    if (resolved.Carried.Any(z => ReferenceEquals(z.Source, source) && z.Member.Method == rule.Method)) continue;
                    resolved.Carried.Add(new(source, rule));
                    foreach (var read in rule.Reads)
                    {
                        resolved.AddRead(read, copied.TryGetValue(read, out var readType) ? readType : declared[read]);
                    }
                }
            }
        }

        foreach (var contributor in model.Contributors)
        {
            foreach (var member in contributor.Members)
            {
                Member(member.Member, member.Type).Contributed.Add((contributor, member));
            }
        }

        foreach (var link in model.Links?.IsA.Items ?? [])
        {
            foreach (var source in SourcesOf(link, model))
            {
                if (source.HasDeclared) model.Sources.Add(source);
            }
        }

        if (model.Links?.Mutable is { } mutable)
        {
            _byType.TryGetValue(mutable.Type, out var target);
            if (target is not null) Structure(target);
            if (mutable.IsValidated || target is { WillEmit: true })
            {
                model.Mutable = mutable;
                model.MutableTarget = target;
                var members = ByName(mutable.Members);
                foreach (var source in mutable.Sources.SelectMany(z => SourcesOf(z, model)))
                {
                    foreach (var rule in source.Members)
                    {
                        // A rule that reads the whole value is left to the validation of the whole view model.
                        if (rule.Member.Length == 0 || !members.TryGetValue(rule.Member, out var type)) continue;
                        model.MutableRules.Add(rule);
                        if (Refusal(rule, "", type, members.ContainsKey) is not null) continue;
                        if (!model.MutableMembers.TryGetValue(rule.Member, out var calls)) model.MutableMembers.Add(rule.Member, calls = []);
                        calls.Add(new(source, rule));
                    }
                }
            }
        }

        model.State = ResolutionState.Done;
    }

    private static Dictionary<string, string> ByName(EquatableArray<CopiedMemberModel> members)
    {
        var byName = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var member in members)
        {
            byName[member.Name] = member.Type;
        }

        return byName;
    }

    // Why a rule method can't check a member of another type: what it takes is more than that type has.
    private static string? Refusal(SourceMemberRef rule, string source, string type, Func<string, bool> has)
    {
        return rule.ReadsValue
            ? "they read the whole " + source
            : rule.Reads.FirstOrDefault(z => !has(z)) is { } missing
            ? "they compare it with '" + missing + "', which is not there"
            : rule.Type.TrimEnd('?') == type.TrimEnd('?') ? null : "its type there is not the same";
    }

    // Whether anything waits, and whether a rule method needs what the validator was made with: both spread from the validators a
    // validator calls, so they are settled together, until nothing changes.
    private void Flags(List<MergedModel> models)
    {
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var model in models)
            {
                if (Settle(model)) changed = true;
            }
        }
    }

    private bool Settle(MergedModel model)
    {
        var changed = false;
        foreach (var member in model.Resolved)
        {
            if (member.Waits && !member.IsAsync) changed = member.IsAsync = true;
            if (member.ReadsInstance && !member.NeedsInstance) changed = member.NeedsInstance = true;
        }

        var declaredAsync = model.Resolved.Any(static z => z.IsAsync);
        if (declaredAsync && !model.DeclaredAsync) changed = model.DeclaredAsync = true;

        var isAsync = declaredAsync
         || model.Sources.Any(static z => z.DeclaredAsync)
         || model.Mutable is not null;
        if (isAsync && !model.IsAsync) changed = model.IsAsync = true;

        var instance = model.Resolved.Any(static z => z.NeedsInstance);
        if (instance && !model.NeedsInstance) changed = model.NeedsInstance = true;
        return changed;
    }

    // A validator is given the validators of its members when it is made, unless making one of them takes this validator: two types
    // that validate each other, or a type with a member of its own type. That one is asked of the service provider when it is first used.
    private void Cycles(MergedModel model)
    {
        foreach (var member in model.Resolved)
        {
            if (member.Nested is not { } nested) continue;
            member.NestedLazy = !nested.IsPublic || Reaches(nested.Validator is null ? [nested.Target, .. nested.Reaches] : nested.Reaches, model.Target.Type);
        }

        if (model.Mutable is { } mutable) model.MutableLazy = !mutable.IsPublic || Reaches([mutable.Type, .. mutable.Reaches], model.Target.Type);
    }

    private bool Reaches(IEnumerable<string> from, string to)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>(from);
        while (pending.Count > 0)
        {
            var type = pending.Pop();
            if (type == to) return true;
            if (!seen.Add(type) || !_byType.TryGetValue(type, out var model) || !model.WillEmit) continue;
            foreach (var next in Needs(model))
            {
                pending.Push(next);
            }
        }

        return false;
    }

    // The types whose validators a validator of this compilation is made with, or asks for.
    private static IEnumerable<string> Needs(MergedModel model)
    {
        foreach (var member in model.Resolved)
        {
            if (member.Nested is not { } nested) continue;
            if (nested.Validator is null) yield return nested.Target;
            foreach (var type in nested.Reaches)
            {
                yield return type;
            }
        }

        if (model.Mutable is { } mutable)
        {
            yield return mutable.Type;
            foreach (var type in mutable.Reaches)
            {
                yield return type;
            }
        }

        foreach (var source in model.InstanceSources)
        {
            yield return source.Target;
            foreach (var type in source.Reaches)
            {
                yield return type;
            }
        }
    }
}
