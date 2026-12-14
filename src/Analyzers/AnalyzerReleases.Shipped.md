; Shipped analyzer releases
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 2.0.1

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
LPAD3001 | LaunchPad.Validation | Warning | NestedValidationAnalyzer, a member whose type has rules says neither [ValidateNested] nor [SkipValidation]
LPAD3002 | LaunchPad.Validation | Warning | ValidateAnalyzer, a member carries a LaunchPad rule attribute and its type does not say [Validate]
LPAD3101 | LaunchPad.Validation | Error | ValidatorGenerator, a generic type can't be validated yet
LPAD3102 | LaunchPad.Validation | Error | ValidatorGenerator, the type or a member with a rule can't be reached by the generated validator
LPAD3103 | LaunchPad.Validation | Error | ValidatorGenerator, a rule doesn't apply to the member's type
LPAD3104 | LaunchPad.Validation | Warning | ValidatorGenerator, a System.ComponentModel.DataAnnotations attribute the generator doesn't compile
LPAD3105 | LaunchPad.Validation | Error | ValidatorGenerator, a rule's argument is not valid
LPAD3106 | LaunchPad.Validation | Error | ValidatorGenerator, [ValidateNested] on a member whose type can't be validated
LPAD3107 | LaunchPad.Validation | Error | ValidatorGenerator, a statement in a Validate body that is not a call on the builder
LPAD3108 | LaunchPad.Validation | Error | ValidatorGenerator, a call on the builder the generator can't read
LPAD3109 | LaunchPad.Validation | Error | ValidatorGenerator, the type that contains a Validate function, or a class validator, is not partial
LPAD3110 | LaunchPad.Validation | Error | ValidatorGenerator, a Validate function for a type rules can't be declared for
LPAD3111 | LaunchPad.Validation | Error | ValidatorGenerator, an argument that must be a constant is not
LPAD3112 | LaunchPad.Validation | Warning | ValidatorGenerator, the rules of a member [InheritFrom] or Include copies can't be checked for the type that copies it
