using System.Globalization;
using Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>Writes the validators, the rule methods of functions and classes, and the registration.</summary>
internal static class ValidatorEmitter
{
    private const string Runtime = "global::" + ValidationSymbols.RuntimeNamespace;
    private const string Sink = Runtime + ".ValidationSink";
    private const string Result = Runtime + ".ValidationResult";
    private const string Never = "[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]";
    private const string Token = "global::System.Threading.CancellationToken";
    private const string ValueTask = "global::System.Threading.Tasks.ValueTask";

    // The validator of a member, or of the type a view model is of: the type it is asked as, how the code names it, and the property
    // that asks the service provider for it when it can't be given to the constructor.
    private sealed record NestedValidator(string Service, string Access, string? Property);

    // What the validator being written is given, and how its code names it.
    private sealed class Context
    {
        // The services its functions take, each once, its class validators, and the validators it runs that take services themselves.
        public Context(MergedModel model)
        {
            Model = model;
            foreach (var contributor in Model.Contributors)
            {
                if (contributor.IsClass)
                {
                    if (Classes.ContainsKey(contributor.Container)) continue;
                    Classes.Add(contributor.Container, Add(contributor.Container, Identifiers.CamelCase(Simple(contributor.Container))));
                    continue;
                }

                foreach (var dependency in contributor.Dependencies)
                {
                    if (dependency.IsCancellationToken || Dependencies.ContainsKey(dependency.Type)) continue;
                    Dependencies.Add(dependency.Type, Add(dependency.Type, dependency.Name));
                }
            }

            foreach (var source in Model.InstanceSources)
            {
                Sources.Add(source.Validator, Add(source.Validator, Identifiers.CamelCase(Simple(source.Validator))));
            }

            // One validator for each type validated, whichever members are of it: named after the first.
            foreach (var member in Model.Resolved)
            {
                if (member.Nested is { } how) NestedFor(member.Name, how.Target, how.Validator, member.NestedLazy);
            }

            if (model.Mutable is { } mutable) Whole = NestedFor("MutableTarget", mutable.Type, null, model.MutableLazy);
            Lazy = [.. Nested.Values.Where(static z => z.Property is not null)];
        }

        public MergedModel Model { get; }
        public List<(string Type, string Field, string Parameter)> Fields { get; } = [];
        public Dictionary<string, string> Dependencies { get; } = [with(StringComparer.Ordinal)];
        public Dictionary<string, string> Classes { get; } = [with(StringComparer.Ordinal)];
        public Dictionary<string, string> Sources { get; } = [with(StringComparer.Ordinal)];
        public Dictionary<string, NestedValidator> Nested { get; } = [with(StringComparer.Ordinal)];

        /// <summary>The validator of the type a view model is of.</summary>
        public NestedValidator? Whole { get; }

        /// <summary>Those asked of the service provider when they are first used.</summary>
        public List<NestedValidator> Lazy { get; }
        public HashSet<string> Taken { get; } = [with(StringComparer.Ordinal), "messages", "services", "value",];

        public string Unique(string name)
        {
            var candidate = name;
            for (var i = 1; Taken.Contains(candidate); i++)
            {
                candidate = name + i.ToString(CultureInfo.InvariantCulture);
            }

            Taken.Add(candidate);
            return candidate;
        }

        public string Add(string type, string name)
        {
            var parameter = Unique(name.TrimStart('@'));
            Fields.Add((type, "_" + parameter, Identifiers.Escape(parameter)));
            return "_" + parameter;
        }

        /// <summary>What another validator's rules are run on: the validator's name if what is called is static, the field that holds it if not.</summary>
        public string Receiver(SourceRef source) => source.IsStatic ? source.Validator : Sources[source.Validator];

        /// <summary>What a rule method of another validator is called on.</summary>
        public string Receiver(CarriedCall call) => call.Member.IsStatic ? call.Source.Validator : Sources[call.Source.Validator];

        public NestedValidator NestedFor(string member, string target, string? named, bool lazy)
        {
            var service = named ?? Runtime + ".IValidator<" + target + ">";
            if (Nested.TryGetValue(service, out var validator)) return validator;
            validator = lazy ? new(service, member + "Validator", member + "Validator") : new(service, Add(service, Identifiers.CamelCase(member) + "Validator"), null);
            Nested.Add(service, validator);
            return validator;
        }
    }

    public static string Validator(MergedModel model, CompilationModel compilation)
    {
        var target = model.Target;
        var isOptions = compilation.HasOptions && target.IsReferenceType && !model.IsAsync && !model.IsScoped;
        var writer = new SourceWriter();
        WriteFileHeader(target, writer);
        if (target.Namespace.Length > 0) writer.Open("namespace " + target.Namespace);

        var context = new Context(model);
        WriteTypeHeader(model, isOptions, writer);
        WriteFields(context, writer);
        WriteConstructor(context, writer);
        WriteValidate(context, writer);
        WriteMembers(context, writer);
        WriteFindNested(context, writer);
        WriteManifest(model, writer);
        if (isOptions) WriteOptions(target, writer);
        WriteLazyValidators(context, writer);
        if (model.Resolved.Count > 0) WriteDeclared(model, writer);
        foreach (var member in model.Resolved)
        {
            WriteRuleMethod(context, member, writer);
        }

        writer.Close();
        if (target.Namespace.Length > 0) writer.Close();
        return writer.ToString();
    }

    private static void WriteFileHeader(TargetModel target, SourceWriter writer)
    {
        writer.Line("// <auto-generated/>");
        writer.Line("#nullable enable");
        writer.Line("#pragma warning disable CS0612, CS0618, CS1998 // obsolete members, and a member whose rules all turned out to be synchronous");
        writer.Line();
        if (target.IsForeign)
        {
            writer.Line($"[assembly: {Runtime}.ContributedValidator(typeof({target.Type}), typeof({target.ValidatorFullName}))]");
            writer.Line();
        }
    }

    private static void WriteTypeHeader(MergedModel model, bool isOptions, SourceWriter writer)
    {
        var target = model.Target;
        var interfaces = $"{Runtime}.IValidator<{target.Type}>, {Runtime}.IValidateMembers<{target.Type}>"
          + ( isOptions ? $", global::Microsoft.Extensions.Options.IValidateOptions<{target.Type}>" : "" );

        writer.Line("/// <summary>");
        writer.Line($"///     Validates a <see cref=\"{target.DocumentationName}\" />: every rule declared for it, by the attributes of its members and by the");
        writer.Line("///     functions and classes that validate it, and the rules of what it derives from.");
        writer.Line("/// </summary>");
        writer.Line($"[{Runtime}.GeneratedValidator(typeof({target.Type}))]");
        writer.Line($"{( model.IsPublic ? "public" : "internal" )} sealed class {target.ValidatorName}");
        writer.Open($"    : {interfaces}");
    }

    private static void WriteFields(Context context, SourceWriter writer)
    {
        foreach (var field in context.Fields)
        {
            writer.Line($"private readonly {field.Type} {field.Field};");
        }

        writer.Line($"private readonly {Runtime}.IValidationMessageProvider? _messages;");
        if (context.Lazy.Count > 0) writer.Line("private readonly global::System.IServiceProvider? _services;");
        foreach (var validator in context.Lazy)
        {
            writer.Line($"private {validator.Service}? _{Identifiers.CamelCase(validator.Property!)};");
        }

        foreach (var regex in context.Model.Members.SelectMany(static z => z.Regexes))
        {
            writer.Line();
            writer.Line($"private static readonly global::System.Text.RegularExpressions.Regex {regex.Field} =");
            writer.Line($"    new({regex.Pattern}, {regex.Options} | global::System.Text.RegularExpressions.RegexOptions.CultureInvariant, global::System.TimeSpan.FromSeconds(2));");
        }
    }

    private static void WriteConstructor(Context context, SourceWriter writer)
    {
        var name = context.Model.Target.ValidatorName;
        writer.Line();
        writer.Line("/// <summary>");
        writer.Line("///     Creates the validator.");
        writer.Line("/// </summary>");
        foreach (var field in context.Fields)
        {
            writer.Line($"/// <param name=\"{field.Parameter.TrimStart('@')}\">What the rules declared for the type take.</param>");
        }

        writer.Line("/// <param name=\"messages\">What replaces the rules' messages, if anything does.</param>");
        if (context.Lazy.Count > 0) writer.Line("/// <param name=\"services\">Where the validators that can't be given here, as making them takes this one, are found.</param>");
        var parameters = string.Concat(context.Fields.Select(static z => z.Type + " " + z.Parameter + ", "))
          + Runtime
          + ".IValidationMessageProvider? messages = null"
          + ( context.Lazy.Count > 0 ? ", global::System.IServiceProvider? services = null" : "" );
        if (context.Fields.Count == 0 && context.Lazy.Count == 0)
        {
            writer.Line($"public {name}({parameters}) => _messages = messages;");
        }
        else
        {
            writer.Open($"public {name}({parameters})");
            foreach (var field in context.Fields)
            {
                writer.Line($"{field.Field} = {field.Parameter};");
            }

            writer.Line("_messages = messages;");
            if (context.Lazy.Count > 0) writer.Line("_services = services;");
            writer.Close();
        }
    }

    // The whole value: the rules of what the type is, then its own.
    private static void WriteValidate(Context context, SourceWriter writer)
    {
        var (model, target) = (context.Model, context.Model.Target);
        writer.Line();
        if (model.IsAsync)
        {
            writer.Line("/// <inheritdoc />");
            writer.Line($"public async {ValueTask}<{Result}> ValidateAsync({target.Type} value, {Token} cancellationToken = default)");
        }
        else
        {
            // None of the rules waits: the answer is there when the method returns, and a rule that throws faults the task it returns.
            writer.Line("/// <inheritdoc />");
            writer.Open($"public {ValueTask}<{Result}> ValidateAsync({target.Type} value, {Token} cancellationToken = default)");
            if (target.IsReferenceType) writer.Line("global::System.ArgumentNullException.ThrowIfNull(value);");
            writer.Line($"if (cancellationToken.IsCancellationRequested) return {ValueTask}.FromCanceled<{Result}>(cancellationToken);");
            writer.Open("try");
            writer.Line("return new(Validate(value));");
            writer.Close();
            writer.Open("catch (global::System.Exception exception)");
            writer.Line($"return {ValueTask}.FromException<{Result}>(exception);");
            writer.Close();
            writer.Close();
            writer.Line();
            writer.Line("/// <summary>");
            writer.Line("///     Validates a value without waiting: none of the type's rules waits.");
            writer.Line("/// </summary>");
            writer.Line("/// <param name=\"value\">The value.</param>");
            writer.Line("/// <returns>The rules the value did not meet.</returns>");
            writer.Line(Never);
            writer.Line($"public {Result} Validate({target.Type} value)");
        }

        writer.Open();
        if (target.IsReferenceType) writer.Line("global::System.ArgumentNullException.ThrowIfNull(value);");
        writer.Line($"var sink = new {Sink}(_messages);");
        foreach (var source in model.Sources)
        {
            writer.Line(
                source.DeclaredAsync
                    ? $"sink = await {context.Receiver(source)}.ValidateDeclaredAsync(value, sink, cancellationToken).ConfigureAwait(false);"
                    : $"{context.Receiver(source)}.ValidateDeclared(value, ref sink);"
            );
        }

        if (context.Whole is { } whole)
        {
            writer.Line($"sink.Add(await {whole.Access}.ValidateAsync(value.ToImmutable(), cancellationToken).ConfigureAwait(false));");
        }

        if (model.Resolved.Count > 0)
        {
            writer.Line(
                model.DeclaredAsync
                    ? "sink = await ValidateDeclaredAsync(value, sink, cancellationToken).ConfigureAwait(false);"
                    : "ValidateDeclared(value, ref sink);"
            );
        }

        writer.Line("return sink.ToResult();");
        writer.Close();
    }

    private static void WriteOptions(TargetModel target, SourceWriter writer)
    {
        writer.Line();
        writer.Line("/// <inheritdoc />");
        writer.Open($"global::Microsoft.Extensions.Options.ValidateOptionsResult global::Microsoft.Extensions.Options.IValidateOptions<{target.Type}>.Validate(string? name, {target.Type} options)");
        writer.Line("var result = Validate(options);");
        writer.Line("if (result.IsValid) return global::Microsoft.Extensions.Options.ValidateOptionsResult.Success;");
        writer.Line("var failures = new global::System.Collections.Generic.List<string>();");
        writer.Open("foreach (var failure in result.Errors)");
        writer.Line("failures.Add(failure.Path.Length == 0 ? failure.Message : failure.Path + \": \" + failure.Message);");
        writer.Close();
        writer.Line();
        writer.Line("return global::Microsoft.Extensions.Options.ValidateOptionsResult.Fail(failures);");
        writer.Close();
    }

    // The validators that are asked of the service provider when they are first used.
    private static void WriteLazyValidators(Context context, SourceWriter writer)
    {
        foreach (var validator in context.Lazy)
        {
            var field = "_" + Identifiers.CamelCase(validator.Property!);
            writer.Line();
            writer.Line($"private {validator.Service} {validator.Property} =>");
            writer.Line($"    {field} ??= _services?.GetService(typeof({validator.Service})) as {validator.Service}");
            writer.Line($"     ?? throw new global::System.InvalidOperationException(\"{context.Model.Target.ValidatorName} needs a {Escape(validator.Service.Replace("global::", ""))}, which the service provider it was given does not have.\");");
        }
    }

    private static void WriteDeclared(MergedModel model, SourceWriter writer)
    {
        var target = model.Target;
        var @static = model.NeedsInstance ? "" : "static ";
        writer.Line();
        writer.Line("/// <summary>");
        writer.Line($"///     Checks the rules declared for <see cref=\"{target.DocumentationName}\" /> itself, and no others: the validator of a type that");
        writer.Line("///     derives from it calls this.");
        writer.Line("/// </summary>");
        writer.Line("/// <param name=\"value\">The value.</param>");
        writer.Line("/// <param name=\"sink\">Where the failures go.</param>");
        if (model.DeclaredAsync) writer.Line("/// <param name=\"cancellationToken\">A token that cancels the rules that wait.</param>");
        if (model.DeclaredAsync) writer.Line("/// <returns>Where the failures went.</returns>");
        writer.Line(Never);
        writer.Open(
            model.DeclaredAsync
                ? $"public {@static}async {ValueTask}<{Sink}> ValidateDeclaredAsync({target.Type} value, {Sink} sink, {Token} cancellationToken)"
                : $"public {@static}void ValidateDeclared({target.Type} value, ref {Sink} sink)"
        );
        foreach (var member in model.Resolved)
        {
            writer.Line(Call("", new(member), "value", static z => "value." + Identifiers.Escape(z)));
        }

        if (model.DeclaredAsync) writer.Line("return sink;");
        writer.Close();
    }

    // A call of a rule method: on another validator, or, with no receiver, on this one.
    private static string Call(string receiver, SourceMemberRef member, string instance, Func<string, string> access)
    {
        var arguments = new List<string>();
        if (member.ReadsValue) arguments.Add(instance);
        if (member.Member.Length > 0) arguments.Add(access(member.Member));
        arguments.AddRange(member.Reads.Select(access));
        var method = ( receiver.Length == 0 ? "" : receiver + "." ) + member.Method;
        var list = string.Join(", ", arguments);
        return member.IsAsync
            ? $"sink = await {method}({list}, sink, cancellationToken).ConfigureAwait(false);"
            : $"{method}({list}, ref sink);";
    }

    // The rules of each member as data, with those of everything the type is: what describes the type where nothing is validated.
    private static void WriteManifest(MergedModel model, SourceWriter writer)
    {
        var members = new List<(string Member, List<string> Rules)>();
        void Add(string member, IEnumerable<string> rules)
        {
            if (member.Length == 0) return;
            foreach (var (Member, Rules) in members)
            {
                if (Member != member) continue;
                Rules.AddRange(rules);
                return;
            }

            members.Add((member, [.. rules,]));
        }

        foreach (var source in model.Sources)
        {
            foreach (var member in source.Members)
            {
                Add(member.Member, member.Rules);
            }
        }

        foreach (var call in model.MutableMembers.OrderBy(static z => z.Key, StringComparer.Ordinal).SelectMany(static z => z.Value))
        {
            Add(call.Member.Member, call.Member.Rules);
        }

        foreach (var member in model.Resolved)
        {
            Add(member.Name, member.Rules);
        }

        writer.Line();
        writer.Line("/// <summary>");
        writer.Line("///     The rules of each member, as data.");
        writer.Line("/// </summary>");
        writer.Line(Never);
        writer.Line($"public static {Runtime}.ValidationManifest Manifest {{ get; }} = new(");
        writer.Line($"    typeof({model.Target.Type}){( members.Count == 0 ? "" : "," )}");
        for (var i = 0; i < members.Count; i++)
        {
            var (member, rules) = members[i];
            writer.Line($"    new {Runtime}.ValidatedMember({Literal(member)}{Literals(rules)}){( i == members.Count - 1 ? "" : "," )}");
        }

        writer.Line(");");
    }

    // IValidateMembers: the rules of one member, wherever they are declared.
    private static void WriteMembers(Context context, SourceWriter writer)
    {
        var model = context.Model;
        var target = model.Target;
        var calls = new List<(string Member, List<(string Text, bool IsAsync)> Calls)>();
        static bool Waits(List<(string Text, bool IsAsync)> list) => list.Any(static z => z.IsAsync);
        List<(string Text, bool IsAsync)> For(string member)
        {
            foreach (var (Member, Calls) in calls)
            {
                if (Member == member) return Calls;
            }

            var list = new List<(string Text, bool IsAsync)>();
            calls.Add((member, list));
            return list;
        }

        foreach (var source in model.Sources)
        {
            var cast = "((" + source.Target + ")value).";
            foreach (var member in source.Members)
            {
                if (member.Member.Length == 0) continue;
                For(member.Member).Add((Call(context.Receiver(new CarriedCall(source, member)), member, "value", z => cast + Identifiers.Escape(z)), member.IsAsync));
            }
        }

        foreach (var entry in model.MutableMembers.OrderBy(static z => z.Key, StringComparer.Ordinal))
        {
            foreach (var call in entry.Value)
            {
                For(entry.Key).Add((Call(context.Receiver(call), call.Member, "value", static z => "value." + Identifiers.Escape(z)), call.Member.IsAsync));
            }
        }

        foreach (var member in model.Resolved.Where(static z => z.Name.Length > 0))
        {
            For(member.Name).Add((Call("", new(member), "value", static z => "value." + Identifiers.Escape(z)), member.IsAsync));
        }

        var anyAsync = calls.Any(static z => Waits(z.Calls));

        writer.Line();
        writer.Line("/// <inheritdoc />");
        writer.Open($"public bool TryValidateMember({target.Type} value, string member, out {Result} result)");
        if (target.IsReferenceType) writer.Line("global::System.ArgumentNullException.ThrowIfNull(value);");
        writer.Line($"var sink = new {Sink}(_messages);");
        if (calls.Count > 0)
        {
            writer.Open("switch (member)");
            foreach (var (member, list) in calls)
            {
                writer.Line($"case {Literal(member)}:");
                if (Waits(list))
                {
                    writer.Line("    result = default;");
                    writer.Line("    return false;");
                    continue;
                }

                foreach (var (Text, IsAsync) in list)
                {
                    writer.Line("    " + Text);
                }

                writer.Line("    break;");
            }

            writer.Close();
            writer.Line();
        }

        writer.Line("result = sink.ToResult();");
        writer.Line("return true;");
        writer.Close();

        writer.Line();
        writer.Line("/// <inheritdoc />");
        if (!anyAsync)
        {
            writer.Open($"public {ValueTask}<{Result}> ValidateMemberAsync({target.Type} value, string member, {Token} cancellationToken = default)");
            writer.Line("TryValidateMember(value, member, out var result);");
            writer.Line("return new(result);");
            writer.Close();
            return;
        }

        writer.Open($"public async {ValueTask}<{Result}> ValidateMemberAsync({target.Type} value, string member, {Token} cancellationToken = default)");
        if (target.IsReferenceType) writer.Line("global::System.ArgumentNullException.ThrowIfNull(value);");
        writer.Line($"var sink = new {Sink}(_messages);");
        writer.Open("switch (member)");
        foreach (var (member, list) in calls)
        {
            writer.Line($"case {Literal(member)}:");
            foreach (var (Text, IsAsync) in list)
            {
                writer.Line("    " + Text);
            }

            writer.Line("    break;");
        }

        writer.Close();
        writer.Line();
        writer.Line("return sink.ToResult();");
        writer.Close();
    }

    // IValidateMembers: the objects that are validated with the value, for a form. Nothing where there are none.
    private static void WriteFindNested(Context context, SourceWriter writer)
    {
        var type = context.Model.Target.Type;
        string[] calls = [.. context.Model.Sources.SelectMany(z => FindInherited(context, z)), .. FindHeld(context.Model), .. context.Model.Resolved.Where(static z => z.Name.Length > 0).SelectMany(z => FindInMember(context, z))];
        if (calls.Length == 0) return;
        writer.Line();
        writer.Line("/// <inheritdoc />");
        writer.Open($"void {Runtime}.IValidateMembers<{type}>.FindNested({type} value, {Runtime}.ValidatedFields fields)");
        foreach (var call in calls)
        {
            writer.Line(call);
        }

        writer.Close();
    }

    private static bool HasItems(IEnumerable<string> rules) => rules.Any(static z => z.StartsWith("each ", StringComparison.Ordinal));

    // The objects of a type this one derives from. One whose rules are all static was given no validator, so it validates no object with one.
    private static IEnumerable<string> FindInherited(Context context, SourceRef source) =>
        source.IsStatic
            ? source.Members.Where(static z => HasItems(z.Rules)).Select(z => $"fields.Add({Literal(z.Member)}, (({source.Target})value).{Identifiers.Escape(z.Member)});")
            : [$"(({Runtime}.IValidateMembers<{source.Target}>){context.Receiver(source)}).FindNested(value, fields);"];

    // The objects a view model holds, and not those of the value it makes.
    private static IEnumerable<string> FindHeld(MergedModel model) =>
        model
           .MutableRules.Where(static z => !z.IsStatic || HasItems(z.Rules))
           .GroupBy(static z => z.Member, StringComparer.Ordinal)
           .OrderBy(static z => z.Key, StringComparer.Ordinal)
           .Select(z => $"fields.AddHeld({Literal(z.Key)}, value.{Identifiers.Escape(z.Key)}, {( model.MutableMembers.ContainsKey(z.Key) ? "true" : "false" )});");

    private static IEnumerable<string> FindInMember(Context context, ResolvedMember member)
    {
        var name = Literal(member.Name);
        var value = "value." + Identifiers.Escape(member.Name);
        if (member.Nested is { } how)
            yield return $"fields.Add<{how.Target}>({name}, {value}, {context.NestedFor(member.Name, how.Target, how.Validator, member.NestedLazy).Access});";

        // A rule method of another validator that isn't static may validate the member's objects with a validator only it has.
        if (!HasItems(member.Rules) && member.Carried.All(static z => z.Member.IsStatic)) yield break;
        var finds = string.Concat(member.Contributed.Select(static z => z.Member.Finds));
        yield return $"fields.Add({name}, {value}" + ( finds.Length == 0 ? ");" : ", static (__item, fields) => { " + finds + "});" );
    }

    // The rule method of one member: the rules of its attributes, of the types it was copied from, and of the functions and classes.
    private static void WriteRuleMethod(Context context, ResolvedMember member, SourceWriter writer)
    {
        var model = context.Model;
        var @static = member.NeedsInstance ? "" : "static ";
        var target = model.Target;
        var name = Literal(member.Name);
        var manifest = string.Concat(member.Rules.Select(static z => ", " + Literal(z)));
        var reads = member.Reads.Count == 0 ? "" : ", Reads = new[] { " + string.Join(", ", member.Reads.Select(static z => Literal(z.Name))) + " }";
        var parameters = ( member.ReadsValue ? target.Type + " instance, " : "" )
          + ( member.Name.Length > 0 ? member.Type + " value, " : "" )
          + string.Concat(member.Reads.Select(static z => z.Type + " " + z.Parameter + ", "));

        writer.Line();
        writer.Line("/// <summary>");
        writer.Line(
            member.Name.Length == 0
                ? $"///     The rules of a <see cref=\"{target.DocumentationName}\" /> as a whole."
                : member.Attributes is not null
                    ? $"///     The rules of <see cref=\"{target.DocumentationName}.{Identifiers.Escape(member.Name)}\" />."
                    : $"///     The rules of <c>{member.Name}</c>."
        );
        writer.Line("/// </summary>");
        writer.Line($"[{Runtime}.GeneratedRule({name}{manifest}{reads}{( member.ReadsValue ? ", ReadsValue = true" : "" )})]");
        writer.Line(Never);
        writer.Open(
            member.IsAsync
                ? $"public {@static}async {ValueTask}<{Sink}> {member.Method}({parameters}{Sink} sink, {Token} cancellationToken)"
                : $"public {@static}void {member.Method}({parameters}ref {Sink} sink)"
        );
        writer.Line(member.IsAsync ? "if (sink.IsDone) return sink;" : "if (sink.IsDone) return;");
        var first = false;
        void Separate()
        {
            if (!first) writer.Line();
            first = false;
        }

        foreach (var rule in member.Attributes?.Rules.Items ?? [])
        {
            Separate();
            writer.Open($"if (!{rule.Check})");
            writer.Line($"sink.Add({name}, {Literal(rule.Code)}, {Literal(rule.Message)}, {Runtime}.ValidationSeverity.{rule.Severity}, {Sink}.Argument(\"Name\", {name}), {Sink}.Argument(\"Value\", value){Arguments(rule)});");
            writer.Close();
        }

        string Access(string other) => other == member.Name ? "value" : member.ReadParameter(other);
        if (member.Carried.Count > 0) Separate();
        foreach (var carried in member.Carried)
        {
            writer.Line(Call(context.Receiver(carried), carried.Member, "instance", Access));
        }

        if (member.Contributed.Count > 0) Separate();
        foreach (var (contributor, contributed) in member.Contributed)
        {
            if (contributed.Body.Length == 0) continue;
            var on = contributor.IsClass ? context.Classes[contributor.Container] : contributor.Container;
            var arguments = new List<string>();
            if (contributed.ReadsValue) arguments.Add("instance");
            if (contributed.Member.Length > 0) arguments.Add("value");
            foreach (var dependency in contributor.Dependencies)
            {
                arguments.Add(dependency.IsCancellationToken ? member.IsAsync ? "cancellationToken" : "default" : context.Dependencies[dependency.Type]);
            }

            var list = string.Join(", ", arguments);
            writer.Line(
                contributed.IsAsync
                    ? $"sink = await {on}.{contributed.Method}({list}, sink, cancellationToken).ConfigureAwait(false);"
                    : $"{on}.{contributed.Method}({list}, ref sink);"
            );
        }

        if (member.Nested is { } how)
        {
            Separate();
            WriteNested(member.Name, how, context.NestedFor(member.Name, how.Target, how.Validator, member.NestedLazy), writer);
        }

        if (member.IsAsync) writer.Line("return sink;");
        writer.Close();
    }

    private static void WriteNested(string member, NestedModel nested, NestedValidator validator, SourceWriter writer)
    {
        var name = Literal(member);
        string Call(string value) => $"sink.Add(await {validator.Access}.ValidateAsync({value}, cancellationToken).ConfigureAwait(false));";

        var present = "value";
        if (nested.CanBeNull)
        {
            writer.Open("if (value is { } present)");
            present = "present";
        }

        writer.Line($"var path = sink.Enter({name});");
        if (nested.IsCollection)
        {
            writer.Line("var index = 0;");
            writer.Open($"foreach (var item in {present})");
            writer.Line("if (sink.IsDone) break;");
            if (nested.ItemCanBeNull) writer.Open("if (item is { } each)");
            writer.Line("var itemPath = sink.Enter(index);");
            writer.Line(Call(nested.ItemCanBeNull ? "each" : "item"));
            writer.Line("sink.Leave(itemPath);");
            if (nested.ItemCanBeNull) writer.Close();
            writer.Line();
            writer.Line("index++;");
            writer.Close();
            writer.Line();
        }
        else
        {
            writer.Line(Call(present));
        }

        writer.Line("sink.Leave(path);");
        if (nested.CanBeNull) writer.Close();
    }

    /// <summary>The rule methods of a function or a class validator, in the type that contains it, read with the usings of its file.</summary>
    public static string Contributor(ContributorModel model)
    {
        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        // The lambdas are copied from a file that may not have nullable reference types on: their annotations are read, their warnings are not repeated.
        writer.Line("#nullable enable annotations");
        writer.Line("#pragma warning disable CS0612, CS0618, CS1998 // obsolete members, and an asynchronous rule method whose rules all turned out to be synchronous");
        foreach (var @using in model.Usings) writer.Line(@using);
        writer.Line();
        if (model.Namespace.Length > 0)
        {
            writer.Open("namespace " + model.Namespace);
            foreach (var @using in model.NamespaceUsings) writer.Line(@using);
        }

        foreach (var container in model.Containers) writer.Open(container);

        foreach (var field in model.Fields)
        {
            writer.Line(field);
            writer.Line();
        }

        var accessibility = model.IsPublic && model.Target.IsPublic ? "public" : "internal";
        var @static = model.IsClass ? "" : "static ";
        var dependencies = string.Concat(model.Dependencies.Select(static z => z.Type + " " + z.Name + ", "));
        var first = true;
        foreach (var member in model.Members.Where(static z => z.Body.Length > 0))
        {
            if (!first) writer.Line();
            first = false;
            var manifest = Manifest(member);
            var parameters = ( member.ReadsValue ? model.Target.Type + " __instance, " : "" )
              + ( member.Member.Length > 0 ? member.Type + " __value, " : "" )
              + dependencies;
            writer.Line("/// <summary>");
            writer.Line(
                member.Member.Length > 0
                    ? $"///     The rules Validate declares for <see cref=\"{model.Target.DocumentationName}.{Identifiers.Escape(member.Member)}\" />."
                    : $"///     The rules Validate declares for a <see cref=\"{model.Target.DocumentationName}\" /> as a whole."
            );
            writer.Line("/// </summary>");
            writer.Line($"[{Runtime}.GeneratedRule({Literal(member.Member)}{manifest}{( member.ReadsValue ? ", ReadsValue = true" : "" )}, DeclaredBy = nameof(Validate))]");
            writer.Line(Never);
            // [InheritFrom] copies what a type declares, and leaves out what the compiler generated: the rules reach the copy through its validator.
            writer.Line("[global::System.Runtime.CompilerServices.CompilerGenerated]");
            writer.Open(
                member.IsAsync
                    ? $"{accessibility} {@static}async global::System.Threading.Tasks.ValueTask<{Sink}> {member.Method}({parameters}{Sink} __sink, {Token} __cancellationToken)"
                    : $"{accessibility} {@static}void {member.Method}({parameters}ref {Sink} __sink)"
            );
            writer.Line(member.IsAsync ? "if (__sink.IsDone) return __sink;" : "if (__sink.IsDone) return;");
            // A line of a copied lambda keeps the indentation it was written with.
            foreach (var line in member.Body.TrimEnd('\n').Split('\n')) writer.Line(line);

            if (member.IsAsync) writer.Line("return __sink;");
            writer.Close();
        }

        for (var i = model.Namespace.Length > 0 ? -1 : 0; i < model.Containers.Length; i++) writer.Close();
        return writer.ToString();
    }

    public static string Registration(IReadOnlyList<MergedModel> models, CompilationModel compilation)
    {
        const string extensions = "global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions";
        const string services = "global::Microsoft.Extensions.DependencyInjection.IServiceCollection";
        var name = TargetReader.Identifier(compilation.AssemblyName);
        var @class = name + "ValidatorsServiceCollectionExtensions";
        var method = "Add" + name + "Validators";
        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        writer.Line("#nullable enable");
        writer.Line();
        writer.Line($"[assembly: {Runtime}.ValidatorAssembly(typeof(global::Microsoft.Extensions.DependencyInjection.{@class}), \"{method}\")]");
        writer.Line();
        writer.Open("namespace Microsoft.Extensions.DependencyInjection");
        writer.Line("/// <summary>");
        writer.Line($"///     Registers the validators of {compilation.AssemblyName}.");
        writer.Line("/// </summary>");
        writer.Open($"public static class {@class}");
        writer.Line("/// <summary>");
        writer.Line($"///     Adds the validators of {compilation.AssemblyName}, and those of the assemblies it references, each as the");
        writer.Line("///     <c>IValidator</c> of the type it validates and as its");
        writer.Line("///     <c>IValidateMembers</c>. A validator whose rules take services is scoped; the others are singletons. Where this assembly");
        writer.Line("///     adds rules to a type of another, its validator, which runs that assembly's too, replaces the one registered for the type.");
        writer.Line("/// </summary>");
        writer.Line("/// <param name=\"services\">The services.</param>");
        writer.Line("/// <returns>The services.</returns>");
        writer.Open($"public static {services} {method}(this {services} services)");
        foreach (var registration in compilation.Registrations)
        {
            writer.Line($"{registration}(services);");
        }

        writer.Line($"{extensions}.TryAddSingleton<{Runtime}.ObjectValidators>(services);");

        foreach (var model in models)
        {
            var target = model.Target;
            var validator = target.ValidatorFullName;
            var lifetime = model.IsScoped ? "Scoped" : "Singleton";
            var optionsOf = $"global::Microsoft.Extensions.Options.IValidateOptions<{target.Type}>";
            foreach (var container in model.ClassValidators)
            {
                writer.Line($"{extensions}.TryAddScoped<{container}>(services);");
            }

            foreach (var source in model.InstanceSources)
            {
                writer.Line($"{extensions}.TryAddScoped<{source.Validator}>(services);");
            }

            if (target.IsForeign)
            {
                // The validators this one runs are no longer the type's validators, nor what validates it as options.
                writer.Line($"{extensions}.RemoveAll<{Runtime}.IValidator<{target.Type}>>(services);");
                writer.Line($"{extensions}.RemoveAll<{Runtime}.IValidateMembers<{target.Type}>>(services);");
                if (compilation.HasOptions && target.IsReferenceType)
                {
                    writer.Open("for (var i = services.Count - 1; i >= 0; i--)");
                    writer.Line($"if (services[i].ServiceType == typeof({optionsOf})) services.RemoveAt(i);");
                    writer.Close();
                    writer.Line();
                }
            }

            writer.Line($"{extensions}.TryAdd{lifetime}<{Runtime}.IValidator<{target.Type}>, {validator}>(services);");

            writer.Line($"{extensions}.TryAdd{lifetime}<{Runtime}.IValidateMembers<{target.Type}>>(services, static provider => ({Runtime}.IValidateMembers<{target.Type}>)provider.GetService(typeof({Runtime}.IValidator<{target.Type}>))!);");
            writer.Line($"global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddSingleton(services, {validator}.Manifest);");
            writer.Line($"{extensions}.TryAddEnumerable(services, global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor.Singleton<{Runtime}.ObjectValidator, {Runtime}.ObjectValidator<{target.Type}>>());");
            if (!model.IsAsync && compilation.HasOptions && target.IsReferenceType && !model.IsScoped)
            {
                writer.Line($"{extensions}.TryAddEnumerable(services, global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor.Singleton<{optionsOf}, {validator}>());");
            }
        }

        writer.Line("return services;");
        writer.Close();
        writer.Close();
        writer.Close();
        return writer.ToString();
    }

    /// <summary>
    ///     <c>AddLaunchPadValidators</c>, which Foundation's <c>LaunchPadValidatorsJoint</c> template calls: the assembly's own registration
    ///     under a name the template knows. <c>[Embedded]</c> like the joint, so an assembly never sees the copy a referenced one wrote.
    /// </summary>
    public static string JointRegistration(CompilationModel compilation, bool registers)
    {
        const string services = "global::Microsoft.Extensions.DependencyInjection.IServiceCollection";
        var method = "Add" + TargetReader.Identifier(compilation.AssemblyName) + "Validators";
        var writer = new SourceWriter();
        writer.Line("// <auto-generated/>");
        writer.Line("#nullable enable");
        writer.Open("namespace Rocket.Surgery.LaunchPad.Foundation.Generated");
        writer.Line("/// <summary>");
        writer.Line($"///     Registers the validators of {compilation.AssemblyName} and of the assemblies it references.");
        writer.Line("/// </summary>");
        writer.Line("[global::Microsoft.CodeAnalysis.EmbeddedAttribute, global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]");
        writer.Open("internal static class LaunchPadValidatorsRegistration");
        writer.Line("/// <summary>");
        writer.Line("///     Registers the validators, unless they are registered already.");
        writer.Line("/// </summary>");
        writer.Line("/// <param name=\"services\">The services.</param>");
        writer.Line("/// <returns>The services.</returns>");
        writer.Line($"internal static {services} AddLaunchPadValidators(this {services} services) =>");
        writer.Line(
            registers
                ? $"    global::Microsoft.Extensions.DependencyInjection.{TargetReader.Identifier(compilation.AssemblyName)}ValidatorsServiceCollectionExtensions.{method}(services);"
                : "    services;"
        );
        writer.Close();
        writer.Close();
        return writer.ToString();
    }

    private static string Literal(string value) => ValidationSymbols.Literal(value);

    private static string Literals(List<string> values) => string.Concat(values.Select(static z => ", " + Literal(z)));

    private static string Arguments(RuleModel rule) => string.Concat(rule.Arguments.Select(static z => $", {Sink}.Argument({Literal(z.Name)}, {z.Expression})"));

    private static string Manifest(ContributedMemberModel member) => string.Concat(member.Manifest.Select(static z => ", " + Literal(z)));

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    // The last part of a type's name as generated code writes it.
    private static string Simple(string type) => type[( type.LastIndexOf('.') + 1 )..].Replace("global::", "");
}
