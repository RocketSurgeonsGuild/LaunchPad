using System.Collections.Concurrent;
using Api.Aot.Contracts;
using Api.Aot.Server;
using Rocket.Surgery.LaunchPad.Api;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddKeryx();
builder.Services.AddSingleton(new ConcurrentDictionary<Guid, RocketModel>());
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.TypeInfoResolverChain.Insert(0, RocketsJsonContext.Default));
var app = builder.Build();
app.MapRocketsEndpoints();
app.Run();

namespace Api.Aot.Server
{
    [Operation<GetRocket.Request>]
    [Operation<ListRockets.Request>]
    [Operation<CreateRocket.Request>]
    [Operation<EditRocket.Request>]
    [Operation<DeleteRocket.Request>]
    public static partial class RocketsEndpoints;
}
