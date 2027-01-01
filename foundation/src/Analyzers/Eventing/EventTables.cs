namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>What a DbContext has for the events of its event hosts.</summary>
[Flags]
internal enum EventTables
{
    None = 0,
    Outbox = 1,
    Inbox = 2,
}
