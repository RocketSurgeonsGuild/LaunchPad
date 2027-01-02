; Shipped analyzer releases
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 2.0.1

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
LPAD0001 | LaunchPad | Error | GeneratorDiagnostics
LPAD0002 | LaunchPad | Warning | GeneratorDiagnostics
LPAD0005 | LaunchPad | Error | GeneratorDiagnostics
LPAD0009 | LaunchPad | Error | GeneratorDiagnostics
LPAD1001 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1002 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1003 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1004 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1005 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1006 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1007 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1008 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1009 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1010 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1014 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1015 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1017 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1019 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1020 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1021 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1023 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1024 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1025 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1026 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1027 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1028 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1029 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1030 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1040 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1041 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1042 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1043 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1044 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1045 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1046 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1047 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1048 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1049 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1050 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1051 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1052 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1053 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1054 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1055 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1056 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1057 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1058 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1059 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1060 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1061 | LaunchPad.Api | Warning | ApiDiagnostics
LPAD1062 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1063 | LaunchPad.Api | Error | FilledMemberAnalyzer
LPAD1064 | LaunchPad.Api | Error | ApiDiagnostics
LPAD1065 | LaunchPad.Api | Error | FilledMemberAnalyzer
LPAD2024 | LaunchPad.Primitives.Usage | Error | PrimitivesReferenceAnalyzer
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
LPAD3113 | LaunchPad.Validation | Warning | ValidatorGenerator, a pattern ECMA-262 can't express is left out of the published documents
LPAD4001 | LaunchPad.Events | Error | EventHostAnalyzer, an event host is not a top-level static partial class
LPAD4002 | LaunchPad.Events | Error | EventHostAnalyzer, the package of an event host's transport is not referenced
LPAD4003 | LaunchPad.Events | Error | EventHostAnalyzer, an event host lists an event twice
LPAD4004 | LaunchPad.Events | Error | EventHostAnalyzer, an event's name on the wire is not valid
LPAD4005 | LaunchPad.Events | Error | EventHostAnalyzer, two events of an event host have the same name on the wire
LPAD4006 | LaunchPad.Events | Error | EventHostAnalyzer, a listed type can't be an event
LPAD4007 | LaunchPad.Events | Error | EventHostAnalyzer, the version of a listed event is not valid
LPAD4008 | LaunchPad.Events | Error | ServerSentEventsGenerator, two event hosts have the same route
LPAD4009 | LaunchPad.Events | Warning | EventHostAnalyzer, an event host lists no event, or a class lists events without [EventHost]
LPAD4010 | LaunchPad.Events | Error | EventHostAnalyzer, an event host sets AllowAnonymous together with Policy, Roles or AuthenticationSchemes
LPAD4011 | LaunchPad.Events | Error | EventHostAnalyzer, an attribute that says who may connect, from where or how often has no effect on an event host
LPAD4012 | LaunchPad.Events | Error | EventHostsGenerator, a setting of an event host or an event it lists is empty, blank or can't be read
LPAD4013 | LaunchPad.Events | Error | EventHostAnalyzer, a type marked Event, or one it is nested in, is not partial
LPAD4014 | LaunchPad.Events | Error | EventHostAnalyzer, a sent type is not marked Event
LPAD4020 | LaunchPad.Events | Error | EventDiagnostics
LPAD4030 | LaunchPad.Events | Error | EventHostAnalyzer, an event host over a broker names no DbContext and there is not exactly one
LPAD4031 | LaunchPad.Events | Error | EventHostAnalyzer, an event host names a type that is not a DbContext it can keep its events in
LPAD4032 | LaunchPad.Events | Error | EventHostAnalyzer, an event's name can't be the name of a topic
LPAD4033 | LaunchPad.Events | Error | AzureServiceBusGenerator, two events have the same topic
LPAD4034 | LaunchPad.Events | Error | EventHostAnalyzer, an event host has a setting its transport doesn't use
LPAD4036 | LaunchPad.Events | Error | EventHostAnalyzer, a received event has no request derived from Received<T>
LPAD4037 | LaunchPad.Events | Error | EventHostAnalyzer, a received event has more than one request derived from Received<T>
LPAD4038 | LaunchPad.Events | Error | EventHostAnalyzer, an event host that receives events names no valid subscription
LPAD4039 | LaunchPad.Events | Error | EventHostAnalyzer, an event host lists a received event over a transport that only sends
LPAD4040 | LaunchPad.Events | Error | EventDiagnostics
LPAD4041 | LaunchPad.Events | Error | EventDiagnostics
LPAD5001 | LaunchPad.EntityFramework | Warning | DesignTimeFactoryAnalyzer, a design-time factory makes a DbContext without what the application's joints add to it
LPAD6001 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, a request says nothing about who may send it
LPAD6002 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, the response of a request with an access rule can't carry a refusal
LPAD6003 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, an access rule names a scope or policy that can't exist
LPAD6004 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, an access rule is where nothing asks it
LPAD6005 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, a patch request has fewer access rules than its full request
LPAD6006 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, the application excludes the authorization check
LPAD6007 | LaunchPad.Authorization | Warning | AuthorizationAnalyzer, a behavior is ordered before the authorization check
LPAD6008 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, a host without the authorization package has requests with access rules
LPAD6009 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, a request says [AllowAnonymousRequest] and has an access rule
LPAD6010 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, an event host with an access rule in a project without the package that asks it
LPAD6011 | LaunchPad.Authorization | Warning | AuthorizationAnalyzer, a web application has the authorization package without the one for ASP.NET Core
LPAD6012 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, an event host that says nothing about who may connect
LPAD6013 | LaunchPad.Authorization | Warning | AuthorizationAnalyzer, the access rules of a request make more sets of scopes than the documents list
LPAD6014 | LaunchPad.Authorization | Error | AuthorizationAnalyzer, an authorization attribute that no access rule of LaunchPad reads
LPAD7001 | LaunchPad.Features | Error | FeatureAnalyzer, a feature that is used and turned off
