using System.Text;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace OpenApi.Tests;

/// <summary>What <see cref="HandWrittenEndpointTests" /> maps as Minimal APIs, as the actions of a controller.</summary>
[ApiController, Route("controller")]
public class HandWrittenController : ControllerBase
{
    [HttpGet("parameters/{Rocket_Id}")] public string Parameters(string Rocket_Id, string user_id, [FromHeader(Name = "X-Trace_Id")] string trace) => $"{Rocket_Id} {user_id} {trace}";
    [HttpPost("text"), Consumes("text/plain"), Produces("text/plain")] public string Text([FromBody] string text) => text;
    [HttpPatch("patch"), Consumes("application/merge-patch+json"), Produces("application/merge-patch+json")] public string Patch([FromBody] string patch) => patch;
    [HttpPatch("both"), Consumes("application/json", "application/merge-patch+json"), Produces("application/json", "text/plain")] public string Both([FromBody] string patch) => patch;
    [HttpPost("unusual"), Consumes("text/plain", "application/merge-patch+json"), Produces("text/plain", "application/merge-patch+json")] public string Unusual([FromBody] string text) => text;

    // routing ignores case, and MVC names the parameter after the C# one
    [HttpGet("cased/{Rocket_Id}")] public string Cased([FromRoute] string rocket_id) => rocket_id;
    [HttpGet("member/{id}")] public string Member([FromRoute] Routed routed) => routed.Id;
    [HttpGet("unbound/{tenant}/{id:int}")] public int Unbound(int id) => id;
    [AcceptVerbs("GET", "PUT", Route = "verbs", Name = "ActionVerbs")] public string Verbs() => "verbs";
    [AcceptVerbs("GET", "PUT", Route = "unnamed")] public string Unnamed() => "unnamed";
    [HttpGet("renamed")] public string List() => "renamed";

    [HttpPost("answers"), ProducesResponseType(StatusCodes.Status201Created), ProducesResponseType(StatusCodes.Status401Unauthorized), ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult Answers() => Created("/controller/answers/1", null);
}

public class Routed
{
    public string Id { get; set; } = "";
}

[ApiController, Route("first")]
public class FirstController : ControllerBase
{
    [HttpGet] public string List() => "first";
    [HttpGet("other")] public string Other() => "other";
}

[ApiController, Route("second")]
public class SecondController : ControllerBase
{
    [HttpGet] public string List() => "second";
    [HttpGet("{id}")] public string Find(string id) => id;
    [HttpGet("{id}/{part}")] public string Find(string id, string part) => id + part;
    [HttpGet("other")] public string Other() => "other";
    [HttpGet("named", Name = "FirstOther")] public string Named() => "named";
}

/// <summary>Leaves out the other controllers of the tests.</summary>
internal sealed class OnlyHandWritten : IApplicationFeatureProvider<ControllerFeature>
{
    private static readonly System.Reflection.TypeInfo[] _controllers = [System.Reflection.IntrospectionExtensions.GetTypeInfo(typeof(HandWrittenController)), System.Reflection.IntrospectionExtensions.GetTypeInfo(typeof(FirstController)), System.Reflection.IntrospectionExtensions.GetTypeInfo(typeof(SecondController))];

    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        feature.Controllers.Clear();
        foreach (var controller in _controllers) feature.Controllers.Add(controller);
    }
}

/// <summary>What an application adds to MVC for a body that is text or a patch.</summary>
internal sealed class TextFormatter : TextInputFormatter
{
    public TextFormatter()
    {
        SupportedMediaTypes.Add("text/plain");
        SupportedMediaTypes.Add("application/merge-patch+json");
        SupportedEncodings.Add(Encoding.UTF8);
    }

    public override async Task<InputFormatterResult> ReadRequestBodyAsync(InputFormatterContext context, Encoding encoding)
    {
        using var reader = new StreamReader(context.HttpContext.Request.Body, encoding);
        return await InputFormatterResult.SuccessAsync(await reader.ReadToEndAsync());
    }
}
