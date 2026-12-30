using System.Reflection;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     A route, query, header or form parameter of a type no JSON context declares, with a <see cref="ApiParameterDescription.Type" /> the HTTP
///     JSON options have metadata for in its place. <see cref="UndeclaredParameterFilter" /> describes what the parameter really is.
/// </summary>
internal sealed class UndeclaredParameter : ApiParameterDescription
{
    /// <summary>Copies a parameter's description, but for its type.</summary>
    /// <param name="parameter">The description ASP.NET Core made.</param>
    /// <param name="type">The type that takes the place of the parameter's own.</param>
    /// <param name="isParsed">Whether a Minimal API endpoint parses the parameter, rather than MVC.</param>
    public UndeclaredParameter(ApiParameterDescription parameter, Type type, bool isParsed)
    {
        DeclaredType = parameter.Type;
        IsParsed = isParsed;
        Type = type;
        Name = parameter.Name;
        ModelMetadata = parameter.ModelMetadata;
        Source = parameter.Source;
        BindingInfo = parameter.BindingInfo;
        RouteInfo = parameter.RouteInfo;
        ParameterDescriptor = parameter.ParameterDescriptor;
        IsRequired = parameter.IsRequired;
        DefaultValue = parameter.DefaultValue;
    }

    /// <summary>The type the endpoint declares.</summary>
    public Type DeclaredType { get; }

    /// <summary>Whether a Minimal API endpoint parses the parameter with the type's <c>TryParse</c>, rather than MVC with a model binder.</summary>
    public bool IsParsed { get; }
}

/// <summary>
///     Finds the parameters whose type the HTTP JSON options have no metadata for. They are never JSON, but ASP.NET Core asks those options for the
///     metadata of every type it describes in an OpenAPI document, and one type without it makes the whole document answer 500.
/// </summary>
/// <remarks>
///     <para>
///         The parameter's type is replaced instead of getting metadata of its own: without a JSON context, metadata of an enum or a type of the
///         application takes dynamic code, and it would describe a body or a response of that type too, which does need a context.
///         <see cref="ApiParameterDescription.ParameterDescriptor" /> keeps the type for whatever else reads the API explorer.
///     </para>
///     <para>
///         A parameter ASP.NET Core describes without metadata of its type is left alone: it takes a type with a <c>TryParse</c> method for a string
///         where no attribute says where the parameter comes from, and LaunchPad.Primitives describes a domain primitive by the type it finds here.
///     </para>
///     <para>
///         A form a Minimal API endpoint maps to an object is left alone: only a JSON context can say what is in it, and <c>LPAD1030</c> asks for one.
///     </para>
/// </remarks>
internal sealed class UndeclaredParameterProvider(IOptions<HttpJsonOptions> options) : IApiDescriptionProvider
{
    /// <summary>The last one executed, so it sees the parameters every other provider added.</summary>
    public int Order => int.MinValue;

    public void OnProvidersExecuting(ApiDescriptionProviderContext context) { }

    public void OnProvidersExecuted(ApiDescriptionProviderContext context)
    {
        foreach (var description in context.Results)
        {
            for (var i = 0; i < description.ParameterDescriptions.Count; i++)
            {
                if (Replace(description, description.ParameterDescriptions[i]) is { } replacement) description.ParameterDescriptions[i] = replacement;
            }
        }
    }

    private UndeclaredParameter? Replace(ApiDescription description, ApiParameterDescription parameter)
    {
        // LPAD1055 reports the collections of uploads LaunchPad has no metadata for.
        if (parameter.Type is not { } type || parameter.Source == BindingSource.Body || IsDeclared(type) || FileTypes.IsUpload(type)) return null;

        if (parameter.Source == BindingSource.Form || parameter.Source == BindingSource.FormFile)
        {
            // A parameter's binding has its name in C#, its description the one in the request.
            var info = ( parameter.ParameterDescriptor as IParameterInfoParameterDescriptor )?.ParameterInfo;
            if (Binding(description, z => z.ParameterInfo == info) is { Metadata.HasTryParse: false }) return null;
        }
        else if (Binding(description, z => z.Name == parameter.Name) is { Index: var index, Metadata: { HasTryParse: true } metadata })
        {
            // ASP.NET Core finds the binding by the name in the request, and takes the type of one that is parsed from the model metadata.
            if (!( Nullable.GetUnderlyingType(type) ?? type ).IsEnum && IsDeclared(parameter.ModelMetadata.ModelType)) return null;
            description.ActionDescriptor.EndpointMetadata[index] = new DescribedBinding(metadata);
        }

        // null is never sent, so what is declared for the value says it all.
        return new(
            parameter,
            Nullable.GetUnderlyingType(type) is { } value && IsDeclared(value) ? value : UndeclaredParameterTypes.For(type, IsDeclared),
            description.ActionDescriptor is not ControllerActionDescriptor
        );
    }

    private bool IsDeclared(Type type) => options.Value.SerializerOptions.TryGetTypeInfo(type, out _);

    private static (int Index, IParameterBindingMetadata Metadata)? Binding(ApiDescription description, Func<IParameterBindingMetadata, bool> isOf)
    {
        if (description.ActionDescriptor is ControllerActionDescriptor) return null;
        for (var i = 0; i < description.ActionDescriptor.EndpointMetadata.Count; i++)
        {
            if (description.ActionDescriptor.EndpointMetadata[i] is IParameterBindingMetadata metadata && isOf(metadata)) return (i, metadata);
        }

        return null;
    }

    // The copy of an endpoint's metadata an API description has, in which the parameter's description says what its type is.
    private sealed class DescribedBinding(IParameterBindingMetadata binding) : IParameterBindingMetadata
    {
        public string Name => binding.Name;
        public bool HasTryParse => false;
        public bool HasBindAsync => binding.HasBindAsync;
        public ParameterInfo ParameterInfo => binding.ParameterInfo;
        public bool IsOptional => binding.IsOptional;
    }
}
