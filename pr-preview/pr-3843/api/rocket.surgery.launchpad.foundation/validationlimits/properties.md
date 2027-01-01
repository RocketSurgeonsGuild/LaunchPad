# ValidationLimits Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationLimits](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.foundation/validationlimits.md)
- Kind: `Properties`
- Members: `5`

How much validating one request may cost, and how much an answer says of what is wrong with it. Change them with `services.Configure<ValidationLimits>(limits => limits.MaxFailures = 20)`; a value that makes no sense stops the application when it starts.

<a id="maxdetailsize"></a>

## MaxDetailSize

- Name: `MaxDetailSize`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/ValidationLimits.cs)

The size of the detail of gRPC's status, in bytes as it is sent: 1024 unless the application says otherwise.

```csharp
public int MaxDetailSize { get; set; }
```

<a id="maxfailures"></a>

## MaxFailures

- Name: `MaxFailures`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/ValidationLimits.cs)

How many failures a result has at most, warnings and information included: 100 unless the application says otherwise. Validation stops at the first failure that is one too many, once there is an error.

```csharp
public int MaxFailures { get; set; }
```

<a id="maxfailuressize"></a>

## MaxFailuresSize

- Name: `MaxFailuresSize`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/ValidationLimits.cs)

The size of gRPC's `validation-failures-bin` trailer, in bytes as it is sent: 4096 unless the application says otherwise.

```csharp
public int MaxFailuresSize { get; set; }
```

<a id="maxnoticessize"></a>

## MaxNoticesSize

- Name: `MaxNoticesSize`
- Modifiers: `get; set`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/ValidationLimits.cs)

The size of the `Validation-Notices` header and of the `validation-notices-bin` trailer, in bytes as they are sent: 1024 unless the application says otherwise.

```csharp
public int MaxNoticesSize { get; set; }
```

<a id="maxpatterntime"></a>

## MaxPatternTime

- Name: `MaxPatternTime`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/foundation/src/Foundation/Validation/ValidationLimits.cs)

How long the patterns of one request may take altogether: 2 seconds unless the application says otherwise. A pattern that isn't done by then has failed, and so has each one that comes after. The time is looked at before each pattern, so the last one can take as long again.

```csharp
public TimeSpan MaxPatternTime { get; set; }
```
