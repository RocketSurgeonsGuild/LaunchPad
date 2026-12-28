using Testcontainers.ServiceBus;

using TUnit.Core.Interfaces;

namespace AzureServiceBus.Tests;

/// <summary>
///     Microsoft's Service Bus emulator in a container, one for the whole run, with the SQL Server it needs in another.
/// </summary>
/// <remarks>
///     Both images start only when Microsoft's licence terms for them are accepted, which is for whoever runs the tests to do and not for the
///     tests: set <see cref="AcceptLicences" /> to <c>Y</c>. Without it nothing is started and the tests are skipped. CI takes it from the
///     repository variable of the same name.
/// </remarks>
public sealed class ServiceBusEmulator : IAsyncInitializer, IAsyncDisposable
{
    /// <summary>
    ///     The environment variable that accepts the licence terms of the Service Bus emulator
    ///     (https://github.com/Azure/azure-service-bus-emulator-installer/blob/main/EMULATOR_EULA.txt) and of SQL Server.
    /// </summary>
    public const string AcceptLicences = "LAUNCHPAD_ACCEPT_SERVICEBUS_EMULATOR_EULA";

    private ServiceBusContainer? _container;

    public static bool LicencesAccepted => Environment.GetEnvironmentVariable(AcceptLicences) == "Y";

    public string ConnectionString => Container.GetConnectionString();

    public string AdministrationConnectionString => Container.GetHttpConnectionString();

    private ServiceBusContainer Container => _container ?? throw new InvalidOperationException($"The emulator is not started: {AcceptLicences} is not Y.");

    public async Task InitializeAsync()
    {
        if (!LicencesAccepted) return;
        _container = new ServiceBusBuilder("mcr.microsoft.com/azure-messaging/servicebus-emulator:2.0.1").WithAcceptLicenseAgreement(true).Build();
        await _container.StartAsync();
    }

    public ValueTask DisposeAsync() => _container?.DisposeAsync() ?? ValueTask.CompletedTask;
}

/// <summary>Skips what runs on the emulator until its licence is accepted.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class NeedsServiceBusEmulatorAttribute() : SkipAttribute($"Microsoft's licence terms are not accepted: {ServiceBusEmulator.AcceptLicences} is not Y")
{
    public override Task<bool> ShouldSkip(TestRegisteredContext context) => Task.FromResult(!ServiceBusEmulator.LicencesAccepted);
}
