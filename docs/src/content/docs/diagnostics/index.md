---
title: Diagnostics
description: Every error, warning and suggestion LaunchPad reports while you build, with what is wrong and how to fix it.
---

LaunchPad reports what it can't generate, and what would go wrong when the application runs, while you build it. Each ID has an entry here with
what is wrong, how to fix it and its severity. The link on an ID in your editor opens its entry.

| IDs                       | About                                                                |
| ------------------------- | -------------------------------------------------------------------- |
| LPAD0001 to LPAD0009      | [Copied and tracked members](members/)                               |
| LPAD1001 to LPAD1065      | [Operations](operations/): hosts, requests, responses and their JSON |
| LPAD2001 to LPAD2105      | [Domain primitives](domain-primitives/)                              |
| LPAD3001 to LPAD3113      | [Validation](validation/)                                            |
| LPAD4001 to LPAD4041      | [Events](events/)                                                    |
| LPAD5001                  | [Entity Framework Core](entity-framework/)                           |
| LPAD6001 to LPAD6014      | [Authorization](authorization/)                                      |
| LPAD7001                  | [Features](features/) that are used and turned off                   |
| LPADSDK0001, LPADAUTH0001 | [Build errors](build/) of LaunchPad's packages                       |

LPAD0003, LPAD0004, LPAD0006, LPAD0007, LPAD0008, LPAD1011, LPAD1012, LPAD1013, LPAD1016, LPAD1018 and LPAD1022 are retired. Nothing reports
them, and they aren't used again.

## Turning one off

Add the ID to `NoWarn` in the project, or set its severity in a `.globalconfig` file:

```xml
<NoWarn>$(NoWarn);LPAD2013</NoWarn>
```

`#pragma warning disable` works for what an analyzer reports, and not for all that a source generator does. Turning an **error** off doesn't
repair what it is about: what a generator left out stays out, and what clashes does so when the application runs. The [build errors](build/)
can't be turned off.
