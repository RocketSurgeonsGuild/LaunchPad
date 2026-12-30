using System.Collections;
using System.ComponentModel;
using System.Globalization;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     The fields of a value and of the objects in it that its validator validates, for a form: which object and member a failure's path
///     (<c>Stages[0].Thrust</c>) is about, and the rules of the field an input changed.
/// </summary>
/// <remarks>
///     The generated validators say which objects they validate (<see cref="IValidateMembers{T}.FindNested" />), so nothing is found by
///     reflection. The objects are those the value has when a nested one is first asked for: make a new one after a change.
/// </remarks>
[PublicAPI]
public sealed class ValidatedFields
{
    private readonly ObjectValidator _validator;
    private readonly IServiceProvider _services;
    private readonly List<Place> _places = [];
    private readonly Dictionary<string, Place> _byPath = [with(StringComparer.Ordinal)];

    // The members several rules are about: a validator of the object's own, and those declared where the object is.
    private readonly HashSet<string> _shared = [with(StringComparer.Ordinal)];

    // What was looked into, and with which validator: an object can be in the value in many places, and lead back to itself.
    private readonly Dictionary<object, List<(Type Validator, Place Place)>> _visited = [with(ReferenceEqualityComparer.Instance)];
    private readonly Place _root;
    private Place _current;
    private bool _isFilled;

    internal ValidatedFields(ObjectValidator validator, IServiceProvider services, object value)
    {
        _validator = validator;
        _services = services;
        _current = _root = new(value, "", null, "", new Root(validator, services, value));
    }

    /// <summary>
    ///     The object and member a failure is about.
    /// </summary>
    /// <param name="path">The failure's path.</param>
    /// <returns>
    ///     The object that has the member, and the member's name. For an item of a list it is the list and the item's index, as in a form's
    ///     <c>For="() => Model.Names[0]"</c>. A path that leads to no object the validators validate is the whole value's.
    /// </returns>
    public (object Owner, string Member) Locate(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.EndsWith(']'))
        {
            var bracket = path.LastIndexOf('[');
            if (bracket > 0 && At(path[..bracket]) is { Value: IList list } && !list.GetType().IsValueType) return (list, path[( bracket + 1 )..^1]);
        }
        else if (path.LastIndexOf('.') is > 0 and var dot && At(path[..dot]) is { Value: var owner } && !owner.GetType().IsValueType)
        {
            return (owner, path[( dot + 1 )..]);
        }

        return (_root.Value, path);
    }

    /// <summary>
    ///     A field, to validate it alone.
    /// </summary>
    /// <param name="owner">The object that has the member, or the list.</param>
    /// <param name="member">The member's name, or the item's index.</param>
    /// <returns>
    ///     The field, or <see langword="null" /> where the validators of the value don't validate the object, or the list has no such item (any more).
    /// </returns>
    public ValidatedField? Find(object owner, string member)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(member);
        if (ReferenceEquals(owner, _root.Value)) return new(member, member, _root.Members!, "");
        Fill();
        foreach (var place in _places)
        {
            if (!ReferenceEquals(place.Value, owner)) continue;
            var path = place.Path + "." + member;
            if (place.Members is null && place.Value is IList list)
            {
                if (!int.TryParse(member, NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index >= list.Count) return null;
                path = place.Path + "[" + member + "]";
            }

            // The rules of an object without a validator of its own, and those about the items of a list, are among those of the member it is in,
            // which runs the object's own validator too.
            Place? outer = null;
            for (var above = place; above.Owner is not null; above = above.Owner)
            {
                if (above.Members is null || _shared.Contains(above.Path)) outer = above;
            }

            return outer is null
                ? new(path, member, place.Members!, place.Path + ".")
                : new(path, outer.Member, outer.Owner!.Members!, outer.Owner.Path.Length == 0 ? "" : outer.Owner.Path + ".");
        }

        return null;
    }

    /// <summary>
    ///     Adds what a member holds that has a validator of its own: called by the generated validators.
    /// </summary>
    /// <param name="member">The member's name.</param>
    /// <param name="value">The object, or the collection of them.</param>
    /// <param name="validator">The validator of the object, or of each.</param>
    /// <typeparam name="T">The type validated.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void Add<T>(string member, object? value, IValidator<T> validator)
    {
        ArgumentNullException.ThrowIfNull(validator);
        switch (value)
        {
            case T single:
                Visit(PathOf(member), single);
                break;
            case IEnumerable many:
                foreach (var (path, item) in Items(member, many))
                {
                    if (item is T each) Visit(path, each);
                }

                break;
            default:
                break;
        }

        void Visit(string path, T found) =>
            LookInto(
                new(found!, path, _current, member, new Members<T>(validator, found)),
                validator.GetType(),
                () => ( validator as IValidateMembers<T> )?.FindNested(found, this)
            );
    }

    /// <summary>
    ///     Adds what a member holds whose rules are declared for the member itself: called by the generated validators.
    /// </summary>
    /// <param name="member">The member's name.</param>
    /// <param name="value">The object, or the collection of them.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void Add(string member, object? value)
    {
        switch (value)
        {
            case null or string:
                break;
            case IEnumerable many:
                foreach (var (path, item) in Items(member, many))
                {
                    if (item is not null) AddPlace(new(item, path, _current, member, null));
                }

                break;
            default:
                AddPlace(new(value, PathOf(member), _current, member, null));
                break;
        }
    }

    /// <summary>
    ///     Adds the items of a member whose rules are declared for the member itself, and the collections in each: called by the generated validators.
    /// </summary>
    /// <param name="member">The member's name.</param>
    /// <param name="value">The collection.</param>
    /// <param name="nested">Adds the collections in an item.</param>
    /// <typeparam name="TItem">The type of an item.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void Add<TItem>(string member, IEnumerable<TItem>? value, Action<TItem, ValidatedFields> nested)
    {
        ArgumentNullException.ThrowIfNull(nested);
        if (value is null) return;
        foreach (var (path, item) in Items(member, value))
        {
            if (item is null) continue;
            var place = new Place(item, path, _current, member, null);
            AddPlace(place);
            In(place, () => nested((TItem)item, this));
        }
    }

    /// <summary>
    ///     Adds what a member of a view model holds, which is validated with the type the view model is of: called by the generated validators.
    /// </summary>
    /// <param name="member">The member's name.</param>
    /// <param name="value">The object, or the collection of them: view models themselves, or what the type holds.</param>
    /// <param name="hasRules">
    ///     Whether the validator of the view model can validate the member alone. The rules of one it can't, a view model in the view model, are those
    ///     registered for the object's type.
    /// </param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void AddHeld(string member, object? value, bool hasRules)
    {
        if (hasRules) Add(member, value);
        if (value is null or string || _services.GetService(typeof(ObjectValidators)) is not ObjectValidators validators) return;
        if (value is IEnumerable many)
        {
            var index = 0;
            foreach (var item in many)
            {
                Visit(PathOf(member, index), item);
                index++;
            }
        }
        else
        {
            Visit(PathOf(member), value);
        }

        void Visit(string path, object? found)
        {
            if (found is null || validators.Find(found.GetType()) is not { } validator) return;
            LookInto(new(found, path, _current, member, new Root(validator, _services, found)), validator.Type, () => validator.FindNested(_services, found, this));
        }
    }

    private void LookInto(Place place, Type validator, Action find)
    {
        AddPlace(place);
        if (!_visited.TryGetValue(place.Value, out var visits)) _visited.Add(place.Value, visits = []);
        foreach (var visit in visits)
        {
            if (visit.Validator != validator) continue;
            if (visit.Place.Path != place.Path) place.Same = visit.Place;
            return;
        }

        visits.Add((validator, place));
        In(place, find);
    }

    private void In(Place place, Action find)
    {
        var before = _current;
        _current = place;
        find();
        _current = before;
    }

    private void AddPlace(Place place)
    {
        _places.Add(place);
        if (!_byPath.TryAdd(place.Path, place)) _shared.Add(place.Path);
    }

    private IEnumerable<(string Path, object? Item)> Items(string member, IEnumerable items)
    {
        AddPlace(new(items, PathOf(member), _current, member, null));
        var index = 0;
        foreach (var item in items)
        {
            yield return (PathOf(member, index), item);
            index++;
        }
    }

    private string PathOf(string member) => _current.Path.Length == 0 ? member : _current.Path + "." + member;
    private string PathOf(string member, int index) => PathOf(member) + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";

    // What is in an object that was looked into in another place has the paths of that place.
    private Place? At(string path)
    {
        Fill();
        while (true)
        {
            if (_byPath.TryGetValue(path, out var place)) return place;
            Place? same = null;
            var end = path.Length;
            while (same is null && ( end = path.AsSpan(0, end).LastIndexOfAny('.', '[') ) > 0)
            {
                same = _byPath.GetValueOrDefault(path[..end])?.Same;
            }

            if (same is null) return null;
            path = same.Path + path[end..];
        }
    }

    private void Fill()
    {
        if (_isFilled) return;
        _isFilled = true;
        _validator.FindNested(_services, _root.Value, this);
    }

    // The members are null for what has no validator of its own.
    private sealed class Place(object value, string path, Place? owner, string member, ValidatedMembers? members)
    {
        public object Value => value;
        public string Path => path;
        public Place? Owner => owner;
        public string Member => member;
        public ValidatedMembers? Members => members;
        public Place? Same { get; set; }
    }

    private sealed class Root(ObjectValidator validator, IServiceProvider services, object value) : ValidatedMembers
    {
        public override bool TryValidate(string member, out ValidationResult result) => validator.TryValidateMember(services, value, member, out result);

        public override ValueTask<ValidationResult> ValidateAsync(string member, CancellationToken cancellationToken) =>
            validator.ValidateMemberAsync(services, value, member, cancellationToken);
    }

    // One written by hand may validate the whole value only: what isn't about the field is left out of the answer.
    private sealed class Members<T>(IValidator<T> validator, T value) : ValidatedMembers
    {
        public override bool TryValidate(string member, out ValidationResult result)
        {
            result = default;
            return validator is IValidateMembers<T> members && members.TryValidateMember(value, member, out result);
        }

        public override ValueTask<ValidationResult> ValidateAsync(string member, CancellationToken cancellationToken) =>
            validator is IValidateMembers<T> members ? members.ValidateMemberAsync(value, member, cancellationToken) : validator.ValidateAsync(value, cancellationToken);
    }
}

/// <summary>Validates the members of one object.</summary>
internal abstract class ValidatedMembers
{
    public abstract bool TryValidate(string member, out ValidationResult result);
    public abstract ValueTask<ValidationResult> ValidateAsync(string member, CancellationToken cancellationToken);
}

/// <summary>
///     One field of a value, or of an object in it.
/// </summary>
[PublicAPI]
public sealed class ValidatedField
{
    private readonly string _member;
    private readonly ValidatedMembers _members;
    private readonly string _prefix;

    internal ValidatedField(string path, string member, ValidatedMembers members, string prefix)
    {
        Path = path;
        _member = member;
        _members = members;
        _prefix = prefix;
    }

    /// <summary>
    ///     Where the field is, seen from the whole value: <c>Stages[0].Thrust</c>.
    /// </summary>
    public string Path { get; }

    /// <summary>
    ///     Whether a path is the field's, or leads to something in it.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true" /> for <c>Stages</c>, <c>Stages[0]</c> and <c>Stages[0].Thrust</c> where the field is <c>Stages</c>.</returns>
    public bool Contains(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.StartsWith(Path, StringComparison.Ordinal) && ( path.Length == Path.Length || path[Path.Length] is '.' or '[' );
    }

    // The rules that run may be about more than the field, whose failures would take the place of its own.
    private bool IsWider => _prefix.Length + _member.Length != Path.Length;

    /// <summary>
    ///     Validates the field, if none of its rules waits.
    /// </summary>
    /// <param name="limits">What it may cost, and how many failures the field can have.</param>
    /// <param name="result">Its failures, whose paths start at the whole value, when the method returns <see langword="true" />.</param>
    /// <returns><see langword="false" /> when a rule of the field is asynchronous.</returns>
    public bool TryValidate(ValidationLimits limits, out ValidationResult result)
    {
        using (Begin(limits))
        {
            if (!_members.TryValidate(_member, out result)) return false;
        }

        result = Own(result);
        return true;
    }

    /// <summary>
    ///     Validates the field.
    /// </summary>
    /// <param name="limits">What it may cost, and how many failures the field can have.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Its failures, whose paths start at the whole value.</returns>
    public async ValueTask<ValidationResult> ValidateAsync(ValidationLimits limits, CancellationToken cancellationToken = default)
    {
        using (Begin(limits))
        {
            return Own(await _members.ValidateAsync(_member, cancellationToken).ConfigureAwait(false));
        }
    }

    private ValidationLimitsScope Begin(ValidationLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return ( IsWider ? new() { MaxFailures = int.MaxValue, MaxPatternTime = limits.MaxPatternTime } : limits ).Begin();
    }

    private ValidationResult Own(ValidationResult result)
    {
        if (result.Failures.IsEmpty) return result;
        var own = new List<ValidationFailure>(result.Failures.Length);
        foreach (var failure in result.Failures)
        {
            // A list that was cut says so for the field it is about.
            var path = failure.Code == ValidationLimits.MoreFailures ? Path : _prefix + failure.Path;
            if (Contains(path)) own.Add(new(path, failure.Code, failure.Message, failure.Severity, failure.Arguments));
        }

        return new([.. own]);
    }
}
