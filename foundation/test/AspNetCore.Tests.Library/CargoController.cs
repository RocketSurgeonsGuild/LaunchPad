using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Rocket.Surgery.LaunchPad.AspNetCore;

namespace AspNetCore.Tests.Library;

/// <summary>Takes uploads and answers with files and streams.</summary>
[ApiController, Route("cargo/[action]")]
public class CargoController : ControllerBase
{
    [HttpGet] public string Document() => CargoDocuments.Cargo.Title;

    [HttpPost] public async Task<string> Upload(IFormFile file) => await new StreamReader(file.OpenReadStream()).ReadToEndAsync();
    [HttpPost] public string UploadForm([FromForm] Manifest manifest) => $"{manifest.Title}: {manifest.File!.FileName}";
    [HttpGet] public Stream ReturnStream() => new MemoryStream([1, 2, 3]);
    [HttpGet] public FileResult ReturnFile() => File([1, 2, 3], "image/png");
    [HttpGet] public FileStreamResult ReturnFileStream() => File(new MemoryStream([1, 2, 3]), "image/png");

    /// <summary>A form with a file.</summary>
    public class Manifest
    {
        /// <summary>The title.</summary>
        public string? Title { get; set; }

        /// <summary>The file.</summary>
        public IFormFile? File { get; set; }
    }
}

/// <summary>
///     What the library uses of LaunchPad's package. It is public because the compiler reads a referenced project from its reference assembly,
///     which has no method bodies: MVC's scan would not see a reference that only they need.
/// </summary>
public static class CargoDocuments
{
    /// <summary>The document of the cargo.</summary>
    public static ApiDocument Cargo { get; } = new("cargo", "/cargo.json");
}
