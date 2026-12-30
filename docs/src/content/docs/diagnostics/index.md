---
title: Diagnostics
description: Every error, warning and suggestion LaunchPad reports while you build, with what is wrong and how to fix it.
---

LaunchPad reports what it can't generate, and what would go wrong when the application runs, while you build it. Each ID has an entry here with
what is wrong, how to fix it and its severity. The link on an ID in your editor opens its entry.

| IDs                       | About                                                                |
| ------------------------- | -------------------------------------------------------------------- |
| LPAD0001 to LPAD0009      | [Copied and tracked members](members/)                               |
| LPAD1001 to LPAD1060      | [Operations](operations/): hosts, requests, responses and their JSON |
| LPAD2001 to LPAD2105      | [Domain primitives](domain-primitives/)                              |
| LPAD3001 to LPAD3113      | [Validation](validation/)                                            |
| LPAD4001 to LPAD4041      | [Events](events/)                                                    |
| LPAD5001                  | [Entity Framework Core](entity-framework/)                           |
| LPAD6001 to LPAD6014      | [Authorization](authorization/)                                      |
| LPADSDK0001, LPADAUTH0001 | [Build errors](build/) of LaunchPad's packages                       |

## Turning one off

Add the ID to `NoWarn` in the project, or set its severity in a `.globalconfig` file:

```xml
<NoWarn>$(NoWarn);LPAD2013</NoWarn>
```

`#pragma warning disable` works for what an analyzer reports, and not for what a source generator does. An **error** of a generator says that
something was left out of the generated code. It stays left out when you turn the error off. The [build errors](build/) can't be turned off.
