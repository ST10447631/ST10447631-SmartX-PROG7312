using Microsoft.AspNetCore.Mvc;
using SmartX.Application.DTOs;
using SmartX.Application.Exceptions;
using SmartX.Application.Interfaces;
using SmartX.Application.Services;

namespace SmartX.Api.Controllers
{
    [ApiController]
    [Route("api/sensors")]
    public class SensorsController(ISensorService sensorService) : ControllerBase
    {
        [HttpGet]
        public ActionResult<IReadOnlyList<SensorResponseDto>> GetAll() =>
            Ok(sensorService.GetAll());

        [HttpPost]
        public ActionResult<SensorResponseDto> Register(SensorRegistrationDto dto)
        {
            try
            {
                return Ok(sensorService.Register(dto));
            }
            catch (InvalidZoneChainException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (ArgumentException ex)
            {
                // Bad MAC format, missing zone, or a zone set as its own parent.
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("{deviceMac}/files")]
        [RequestSizeLimit(20_000_000)] // 20MB cap — config files/photos/logs not for videos
        public async Task<ActionResult<SensorResponseDto>> AttachFile(
            string deviceMac, IFormFile file, CancellationToken ct)
        {
            if (file.Length == 0)
                return BadRequest("No file content received.");

            try
            {
                return Ok(await sensorService.AttachFileAsync(deviceMac, file, ct));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpGet("{deviceMac}/files/{fileName}")]
        public IActionResult DownloadFile(string deviceMac, string fileName, [FromServices] IFileStorageService fileStorage)
        {
            string path;
            try
            {
                path = fileStorage.GetFilePath(deviceMac, fileName);
            }
            catch (ArgumentException)
            {
                // The storage service refused a path that escapes the upload folder.
                return BadRequest("Invalid file name.");
            }

            if (!System.IO.File.Exists(path))
                return NotFound();

            string contentType = "application/octet-stream";
            return PhysicalFile(path, contentType, fileName);
        }
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//