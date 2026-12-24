// Module Name: CLFileController.cs
// Purpose: Basic multipart/form-data file upload, list, and download demo controller for Swagger UI.
// Description: Demonstrates safe file handling in ASP.NET Web API 2 (.NET Framework 4.8):
//              MultipartMemoryStreamProvider, extension whitelist, 5 MB size cap, GUID filenames
//              to prevent path traversal, and streaming download responses.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web.Http;
using TrainingTrackerApiFramework.Filters;
using TrainingTrackerApiFramework.Models;

namespace TrainingTrackerApiFramework.Controllers
{
    /// <summary>
    /// Demonstrates basic file upload, listing, and download operations with Swagger UI support.
    /// </summary>
    [RoutePrefix("api/v1/files")]
    [RoleAuthorize]
    public class CLFileController : ApiController
    {
        private const int MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        private static readonly HashSet<string> AllowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".txt"
        };

        private static string UploadFolder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads");

        /// <summary>
        /// Uploads a single file using multipart/form-data (interactive file picker in Swagger UI).
        /// </summary>
        /// <remarks>
        /// Called from: Swagger UI, Postman (form-data key 'file')
        /// Process Logic:
        /// 1. Validates Content-Type is multipart/form-data.
        /// 2. Reads uploaded parts with MultipartMemoryStreamProvider.
        /// 3. Validates non-empty file, allowed extension whitelist, and 5 MB limit.
        /// 4. Saves file under a GUID-based safe filename inside the local Uploads folder.
        /// </remarks>
        /// <returns>HTTP 201 Created with uploaded file metadata and download URL.</returns>
        [HttpPost]
        [Route("upload")]
        [SwaggerFileUpload(FieldName = "file", IncludeDescription = true)]
        public async Task<IHttpActionResult> Upload()
        {
            if (!Request.Content.IsMimeMultipartContent())
            {
                return Content(HttpStatusCode.UnsupportedMediaType,
                    Response.Error("Request must use Content-Type: multipart/form-data."));
            }

            var provider = new MultipartMemoryStreamProvider();
            await Request.Content.ReadAsMultipartAsync(provider);

            HttpContent? fileContent = provider.Contents.FirstOrDefault(c =>
                c.Headers.ContentDisposition != null &&
                !string.IsNullOrWhiteSpace(c.Headers.ContentDisposition.FileName));

            if (fileContent == null)
            {
                return Content(HttpStatusCode.BadRequest,
                    Response.Error("Please attach a file using the 'file' form-data field."));
            }

            string rawFileName = fileContent.Headers.ContentDisposition.FileName.Trim('"');
            string originalFileName = Path.GetFileName(rawFileName);
            string extension = Path.GetExtension(originalFileName);

            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            {
                return Content(HttpStatusCode.BadRequest,
                    Response.Error($"File type '{extension}' is not allowed. Allowed: {string.Join(", ", AllowedExtensions)}."));
            }

            byte[] fileBytes = await fileContent.ReadAsByteArrayAsync();
            if (fileBytes.Length == 0)
            {
                return Content(HttpStatusCode.BadRequest, Response.Error("Uploaded file is empty."));
            }

            if (fileBytes.Length > MaxFileSizeBytes)
            {
                return Content(HttpStatusCode.BadRequest, Response.Error("File exceeds the 5 MB upload limit."));
            }

            string? description = null;
            HttpContent? descContent = provider.Contents.FirstOrDefault(c =>
                c.Headers.ContentDisposition != null &&
                string.Equals(c.Headers.ContentDisposition.Name?.Trim('"'), "description", StringComparison.OrdinalIgnoreCase));
            if (descContent != null)
            {
                description = (await descContent.ReadAsStringAsync())?.Trim();
            }

            Directory.CreateDirectory(UploadFolder);
            string storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            string fullPath = Path.Combine(UploadFolder, storedFileName);
            File.WriteAllBytes(fullPath, fileBytes);

            var identity = User.Identity as ClaimsIdentity;
            string uploadedBy = identity?.FindFirst(ClaimTypes.Name)?.Value ?? "Unknown";

            var result = new
            {
                StoredFileName = storedFileName,
                OriginalFileName = originalFileName,
                ContentType = fileContent.Headers.ContentType?.MediaType ?? "application/octet-stream",
                SizeBytes = fileBytes.Length,
                Description = description,
                UploadedBy = uploadedBy,
                UploadedAtUtc = DateTime.UtcNow,
                DownloadUrl = $"/api/v1/files/download/{storedFileName}"
            };

            return Content(HttpStatusCode.Created, Response.Success(result, "File uploaded successfully."));
        }

        /// <summary>
        /// Lists all files currently saved in the demo Uploads folder.
        /// </summary>
        /// <returns>HTTP 200 OK with uploaded file summaries.</returns>
        [HttpGet]
        [Route("")]
        public IHttpActionResult ListFiles()
        {
            if (!Directory.Exists(UploadFolder))
            {
                return Ok(Response.Success(new List<object>(), "No files uploaded yet."));
            }

            var files = new DirectoryInfo(UploadFolder)
                .GetFiles()
                .OrderByDescending(f => f.CreationTimeUtc)
                .Select(f => new
                {
                    StoredFileName = f.Name,
                    SizeBytes = f.Length,
                    UploadedAtUtc = f.CreationTimeUtc,
                    DownloadUrl = $"/api/v1/files/download/{f.Name}"
                })
                .ToList();

            return Ok(Response.Success(files, $"Found {files.Count} uploaded file(s)."));
        }

        /// <summary>
        /// Downloads a previously uploaded file by its stored filename (safe against path traversal).
        /// </summary>
        /// <param name="fileName">Stored GUID filename returned by the upload endpoint.</param>
        /// <returns>Binary file stream with Content-Disposition attachment header.</returns>
        [HttpGet]
        [Route("download/{fileName}")]
        public HttpResponseMessage Download(string fileName)
        {
            string safeName = Path.GetFileName(fileName);
            string fullPath = Path.Combine(UploadFolder, safeName);

            if (string.IsNullOrWhiteSpace(safeName) || !File.Exists(fullPath))
            {
                return Request.CreateResponse(HttpStatusCode.NotFound, Response.Error($"File '{safeName}' was not found."));
            }

            var response = Request.CreateResponse(HttpStatusCode.OK);
            response.Content = new StreamContent(new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read));
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = safeName
            };
            return response;
        }
    }
}
