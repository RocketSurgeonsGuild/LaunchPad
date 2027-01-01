---
title: Entity Framework Core
description: What LPAD5001 means, which is about a design-time factory that leaves out what the joints configure.
---

This one is about what `dotnet ef` makes migrations from.

## LPAD5001

**Warning.** An `IDesignTimeDbContextFactory` makes a `DbContext` without the application's Joints, so its migrations leave out what they add: the outbox and inbox of an event host, the conversions of domain primitives, or what a Joint of the project sets with `ConfigureDbContext`.

**To fix it:** remove the factory if nothing needs it, as `dotnet ef` then takes the `DbContext` from the application. Otherwise make its options with a `JointDbContextOptionsBuilder`. A factory in a class library can't, so call `modelBuilder.AddLaunchPadEvents()` in the `DbContext` there if an event host sends events, and `modelBuilder.AddLaunchPadInbox()` if one receives them. A code fix is offered for each where it can be done safely. See [a design-time factory](../../concepts/events/#a-design-time-factory).
