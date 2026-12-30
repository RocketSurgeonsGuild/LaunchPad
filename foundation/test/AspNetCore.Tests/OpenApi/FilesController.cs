using System.IO.Pipelines;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace AspNetCore.Tests.OpenApi;

/// <summary>Uploads and files, each action in an OpenAPI document of its own: one that can't be described fails its whole document.</summary>
[ApiController, Route("files/[action]")]
public class FilesController : ControllerBase
{
    [HttpPost, Document] public async Task<string> UploadFile(IFormFile file) => await new StreamReader(file.OpenReadStream()).ReadToEndAsync();
    [HttpPost, Document] public IActionResult UploadOptionalFile(IFormFile? file) => Ok(file?.Length);
    [HttpPost, Document] public IActionResult UploadFileCollection(IFormFileCollection files) => Ok(files.Count);
    [HttpPost, Document] public IActionResult UploadArray(IFormFile[] files) => Ok(files.Length);
    [HttpPost, Document] public IActionResult UploadList(List<IFormFile> files) => Ok(files.Count);
    [HttpPost, Document] public IActionResult UploadIList(IList<IFormFile> files) => Ok(files.Count);
    [HttpPost, Document] public IActionResult UploadICollection(ICollection<IFormFile> files) => Ok(files.Count);
    [HttpPost, Document] public IActionResult UploadIEnumerable(IEnumerable<IFormFile> files) => Ok(files.Count());
    [HttpPost, Document] public IActionResult UploadIReadOnlyList(IReadOnlyList<IFormFile> files) => Ok(files.Count);
    [HttpPost, Document] public IActionResult UploadIReadOnlyCollection(IReadOnlyCollection<IFormFile> files) => Ok(files.Count);
    [HttpPost, Document] public IActionResult UploadWithTitle(IFormFile file, [FromForm] string title) => Ok(title + file.Length);
    [HttpPost, Document] public IActionResult UploadForm([FromForm] Upload upload) => Ok(upload.Title);
    [HttpPost, Document, Consumes("multipart/form-data")] public IActionResult UploadConsumedForm([FromForm] Upload upload) => Ok(upload.Title);
    [HttpPost, Document] public IActionResult FormWithoutFile([FromForm] Titled form) => Ok(form.Title);
    [HttpPost, Document] public IActionResult FormCollection(IFormCollection form) => Ok(form.Count);

    [HttpGet, Document] public Stream ReturnStream() => new MemoryStream([1, 2, 3]);
    [HttpGet, Document, Produces("image/png")] public ActionResult<Stream> ReturnStreamResult() => new MemoryStream([1, 2, 3]);
    [HttpGet, Document, Produces("image/png")] public MemoryStream ReturnMemoryStream() => new([1, 2, 3]);
    [HttpGet, Document] public FileResult ReturnFileResult() => File([1, 2, 3], "image/png");
    [HttpGet, Document] public Task<FileStreamResult> ReturnFileStreamResult() => Task.FromResult(File(new MemoryStream([1, 2, 3]), "image/png"));
    [HttpGet, Document] public FileContentHttpResult ReturnFileContentHttpResult() => TypedResults.File([1, 2, 3], "image/png");

    [HttpGet, Document, ProducesResponseType<Stream>(200, "image/png")] public IActionResult DeclareStream() => Image();
    [HttpGet, Document, ProducesResponseType<MemoryStream>(200, "image/png")] public IActionResult DeclareMemoryStream() => Image();
    [HttpGet, Document, ProducesResponseType<FileStream>(200, "image/png")] public IActionResult DeclareFileStream() => Image();
    [HttpGet, Document, ProducesResponseType<PipeReader>(200, "image/png")] public IActionResult DeclarePipeReader() => Image();
    [HttpGet, Document, ProducesResponseType<IFormFile>(200, "image/png")] public IActionResult DeclareFormFile() => Image();
    [HttpGet, Document, ProducesResponseType<FileResult>(200, "image/png")] public IActionResult DeclareFileResult() => Image();
    [HttpGet, Document, ProducesResponseType<FileContentResult>(200, "image/png")] public IActionResult DeclareFileContentResult() => Image();
    [HttpGet, Document, ProducesResponseType<FileStreamResult>(200, "image/png")] public IActionResult DeclareFileStreamResult() => Image();
    [HttpGet, Document, ProducesResponseType<PhysicalFileResult>(200, "image/png")] public IActionResult DeclarePhysicalFileResult() => Image();
    [HttpGet, Document, ProducesResponseType<VirtualFileResult>(200, "image/png")] public IActionResult DeclareVirtualFileResult() => Image();
    [HttpGet, Document, ProducesResponseType<FileContentHttpResult>(200, "image/png")] public IActionResult DeclareFileContentHttpResult() => Image();
    [HttpGet, Document, ProducesResponseType<FileStreamHttpResult>(200, "image/png")] public IActionResult DeclareFileStreamHttpResult() => Image();
    [HttpGet, Document, ProducesResponseType<PhysicalFileHttpResult>(200, "image/png")] public IActionResult DeclarePhysicalFileHttpResult() => Image();
    [HttpGet, Document, ProducesResponseType<VirtualFileHttpResult>(200, "image/png")] public IActionResult DeclareVirtualFileHttpResult() => Image();

    // What LaunchPad has no metadata for is what LPAD1055 reports.
#pragma warning disable LPAD1055
    [HttpPost, Document] public IActionResult UploadUnknownCollection(HashSet<IFormFile> files) => Ok(files.Count);
    [HttpGet, Document] public BufferedStream ReturnUnknownStream() => new(new MemoryStream([1, 2, 3]));
    [HttpGet, Document, ProducesResponseType<JsonResult>(200)] public IActionResult DeclareUnknownResult() => Image();
#pragma warning restore LPAD1055

    private FileContentResult Image() => File([1, 2, 3], "image/png");

    public class Upload
    {
        public string? Title { get; set; }
        public IFormFile? File { get; set; }
        public List<IFormFile>? Others { get; set; }
    }

    public class Titled
    {
        public string? Title { get; set; }
    }

    /// <summary>Puts an action in the document of its name.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class DocumentAttribute : ApiExplorerSettingsAttribute
    {
        public DocumentAttribute([System.Runtime.CompilerServices.CallerMemberName] string name = "") => GroupName = name;
    }
}
