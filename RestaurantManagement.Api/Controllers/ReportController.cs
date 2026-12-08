using RestaurantManagement.Application.Dtos;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using RestaurantManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace RestaurantManagement.Api.Controllers
{
    /// <summary>
    /// Controller for handling report operations.
    /// </summary>
    [Route("api/reportDto")]
    [ApiController]
    [Authorize]
    public class ReportController : RestaurantManagementControllerBase
    {
        private readonly IReportService _reportService;

        public ReportController(ILogger<ReportController> logger, IReportService reportService) : base(logger)
        {
            _reportService = reportService;
        }

        /// <summary>
        /// reportType: view -> JSON, item / sales / billwise -> Excel download
        /// </summary>
        [HttpGet]
        [Route("sold-report")]
        [ProducesResponseType(200)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.ServiceUnavailable)]
        public async Task<IActionResult> GenerateSoldItemReports(
            [FromQuery] string reportType,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] string category = null,
            [FromQuery] string subCategory = null,
            [FromQuery] string itemName = null,
            [FromQuery] bool? isVeg = null)
        {
            _logger.LogInformation("{MethodName} method is called", nameof(GenerateSoldItemReports));
            try
            {
                var result = await _reportService.GetReportsDetails(
                    reportType, startDate, endDate, category, subCategory, itemName, isVeg);

                // Only "view" returns JSON
                if (reportType?.Trim().ToLower() == "view")
                {
                    return Ok(result);
                }

                // item / sales / billwise -> Excel file
                return await PrepareFileForDownload(result.ToString(), "Excel");
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        private async Task<IActionResult> PrepareFileForDownload(string filePath, string type)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath) || !System.IO.File.Exists(filePath))
                {
                    _logger.LogWarning("File not found at path: {FilePath}", filePath);
                    return NotFound(new ProblemDetails
                    {
                        Title = "Report file not found",
                        Detail = filePath
                    });
                }

                byte[] fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                string contentType = type.ToLower() switch
                {
                    "word" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    "excel" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "pdf" => "application/pdf",
                    _ => "application/octet-stream"
                };

                return File(fileBytes, contentType, Path.GetFileName(filePath));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to prepare file for download from path: {FilePath}", filePath);
                throw;
            }
        }
    }
}