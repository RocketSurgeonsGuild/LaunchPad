using System.Reflection;
using System.Runtime.Serialization;
using Api.Functional.Keryx.Contracts;
using HotChocolate.Types;
using Keryx;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;
namespace Api.Functional.Tests;

// Requests in the project of their hosts whose members a generator writes. The generator of the hosts fills them as any other.

/// <summary>A server of the requests below.</summary>
public static class WrittenSeatsApp
{
    /// <summary>The site of the application.</summary>
    public const string Site = "Florida";

    /// <summary>Starts the controller, the code-first gRPC service or the mutations.</summary>
    public static async Task<WebApplication> StartAsync(string transport)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(new LaunchSite(Site));
        builder.Services.AddKeryx();
        switch (transport)
        {
            // MVC reads a body through reflection, which sees every member. It finds no controller that isn't public by itself, so the other
            // servers of these tests don't have this one.
            case "Controller":
                builder.Services.AddControllers()
                       .AddApplicationPart(typeof(WrittenSeatsApp).Assembly)
                       .ConfigureApplicationPartManager(parts => parts.FeatureProviders.Add(new OnlyWrittenSeats()));
                break;
            case "Grpc": ProtoBuf.Grpc.Server.ServicesExtensions.AddCodeFirstGrpc(builder.Services); break;
            default: builder.Services.AddGraphQLServer().AddQueryType(d => d.Name("Query").Field("ping").Resolve("pong")).AddMutationType().AddWrittenSeatsMutations(); break;
        }

        var app = builder.Build();
        switch (transport)
        {
            case "Controller": app.MapControllers(); break;
            case "Grpc": app.MapWrittenSeatsService(); break;
            default: app.MapGraphQL(); break;
        }

        await app.StartAsync();
        return app;
    }

    private sealed class OnlyWrittenSeats : IApplicationFeatureProvider<ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
        {
            feature.Controllers.Clear();
            feature.Controllers.Add(typeof(WrittenSeatsController).GetTypeInfo());
        }
    }
}

[OperationHost(Group = "seats")]
[Operation<CopySeat.Request>(Route = "copy", Verb = "POST")]
[Operation<TrackSeat.Request>(Route = "track", Verb = "POST")]
internal partial class WrittenSeatsController;

[Operation<CopySeat.Request>]
public partial class WrittenSeatsService;

[Operation<CopySeat.Request>]
public partial class WrittenSeatsMutations;

/// <summary>What the requests below have their members from.</summary>
[DataContract]
public class SeatOrder
{
    [DataMember(Order = 1)] public string Name { get; set; } = "";
    [DataMember(Order = 2), ApiIgnore] public string Cabin { get; set; } = "economy";
    [DataMember(Order = 3), ApiIgnore] public int Bags { get; set; } = 1;
    [DataMember(Order = 4), ApiIgnore] public bool IsCrew { get; set; }
    [DataMember(Order = 5), ApiService] public LaunchSite Site { get; set; } = null!;
}

/// <summary>A base class with a member the copies of <see cref="SeatOrder" /> hide.</summary>
[DataContract]
public abstract class SeatCabin
{
    /// <summary>The cabin, which a caller may say here.</summary>
    public string? Cabin { get; set; }
}

public static partial class CopySeat
{
    [DataContract, InheritFrom(typeof(SeatOrder))]
    public sealed partial class Request : SeatCabin, IRequest<SeatRead>;

    public sealed partial class Handler
    {
        private ValueTask<SeatRead> Handle(Request request, CancellationToken cancellationToken) => new(SeatRead.Of(request.Name, request.Cabin, request.Bags, request.IsCrew, request.Site));
    }
}

public static partial class TrackSeat
{
    public sealed partial class Request(string name) : IRequest<SeatRead>, IPropertyTracking<SeatOrder>
    {
        public string Name { get; } = name;
    }

    public sealed partial class Handler
    {
        private ValueTask<SeatRead> Handle(Request request, CancellationToken cancellationToken)
        {
            var order = request.ApplyChanges(new() { Name = request.Name, Cabin = "first", Bags = 2, Site = new("stored") });
            return new(SeatRead.Of(order.Name, order.Cabin, order.Bags, order.IsCrew, order.Site));
        }
    }
}
