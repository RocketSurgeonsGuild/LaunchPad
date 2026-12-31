using HotChocolate;
using HotChocolate.Configuration;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Authorization;

using Sample.Core;
using Sample.Graphql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpLogging(_ => { });
// In Development the tokens of `dotnet user-jwts` (appsettings.Development.json). Elsewhere no token is accepted until an issuer is configured.
builder.Services.AddAuthentication().AddJwtBearer();
// The rule of the queries that read the database without a request, the same as the requests that list the same have.
builder.Services.AddAuthorizationBuilder().AddPolicy(
    QueryType.ReadsDatabase,
    static policy => policy.AddRequirements([.. new RequireScopeAttribute(Scopes.ReadRockets, Scopes.ReadLaunchRecords).GetRequirements()])
);

builder
   .Services
   .AddGraphQLServer()
   .AddSorting()
   .AddFiltering()
   .AddProjections()
   // HotChocolate's spatial types with a GeoJSON Geometry scalar that covers every geometry, GeometryCollection included
   .AddGeoJsonSpatialTypes()
   .AddSpatialFiltering()
   .AddSpatialProjections()
   .AddExecutableTypes()
   .AddAuthorization()
   .AddQueryType()
   .AddMutationType()
   // The generated mutations, with their input and response types named.
   .AddRocketMutation()
   .AddLaunchRecordMutation()
   .ModifyOptions(
        options =>
        {
            options.RemoveUnreachableTypes = false;
            options.EnableDirectiveIntrospection = true;
            //            options.EnableTrueNullability = true;
            options.DefaultDirectiveVisibility = DirectiveVisibility.Public;
            options.RemoveUnusedTypeSystemDirectives = false;
        }
    )
   .ModifyRequestOptions(
        options => options.IncludeExceptionDetails = builder.Environment.IsDevelopment()
    );

var app = await builder.ConfigureDovetail();

app.UseHttpLogging();
app.UseLaunchPadRequestLogging();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapGraphQL();

app.Run();

namespace Sample.Graphql
{
    public partial class Program;
}
