; Unshipped analyzer release
; <https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md>

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
LPAD3001 | LaunchPad.Validation | Warning | NestedValidationAnalyzer, a member whose type has rules says neither [ValidateNested] nor [SkipValidation]
LPAD3101 | LaunchPad.Validation | Error | ValidatorGenerator, a generic type can't be validated yet
LPAD3102 | LaunchPad.Validation | Error | ValidatorGenerator, the type or a member with a rule can't be reached by the generated validator
LPAD3103 | LaunchPad.Validation | Error | ValidatorGenerator, a rule doesn't apply to the member's type
LPAD3104 | LaunchPad.Validation | Warning | ValidatorGenerator, a System.ComponentModel.DataAnnotations attribute the generator doesn't compile
LPAD3105 | LaunchPad.Validation | Error | ValidatorGenerator, a rule's argument is not valid
LPAD3106 | LaunchPad.Validation | Error | ValidatorGenerator, [ValidateNested] on a member whose type can't be validated
