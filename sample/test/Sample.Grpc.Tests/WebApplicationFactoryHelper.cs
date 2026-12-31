using Alba;
using Grpc.Net.Client;

using Sample.Core;
using Sample.Testing;

namespace Sample.Grpc.Tests;

public static class WebApplicationFactoryHelper
{
    /// <summary>A channel whose user may do everything.</summary>
    public static GrpcChannel CreateGrpcChannel(this IAlbaHost factory) => factory.CreateGrpcChannel(factory.CreateHandler(Scopes.All));

    /// <summary>A channel that calls through <paramref name="handler" />, which says who the user is.</summary>
    public static GrpcChannel CreateGrpcChannel(this IAlbaHost factory, HttpMessageHandler handler)
    {
        var client = new HttpClient(new ResponseVersionHandler { InnerHandler = handler });
        return GrpcChannel.ForAddress(factory.Server.BaseAddress, new GrpcChannelOptions { HttpClient = client });
    }

    public class CustomMessageHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => await base.SendAsync(request, cancellationToken);
    }

    private sealed class ResponseVersionHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            var response = await base.SendAsync(request, cancellationToken);
            response.Version = request.Version;

            return response;
        }
    }
}
