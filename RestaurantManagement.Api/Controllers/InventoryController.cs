using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantManagement.Application.Dtos;
using RestaurantManagement.Application.Interfaces;
using RestaurantManagement.Domain.Entities;
using System.Data.SqlClient;
using System.Net;

namespace RestaurantManagement.Api.Controllers
{
    /// <summary>
    /// Controller for handling CRUD operations on inventoryDto.
    /// </summary>
    [Route("api/inventoryDto")]
    [ApiController]
    [Authorize]
    public class InventoryController : RestaurantManagementControllerBase
    {


        private readonly IInventoryService _inventoryService;
        /// <summary>
        /// Initializes a new instance of the <see cref="inventoryController"/> class.
        /// </summary>
        /// <param name="logger">The logger instance used for logging.</param>
        /// <param name="inventoryService">The inventoryDto service instance used for CRUD operations on inventoryDto.</param>
        public InventoryController(ILogger<InventoryController> logger, IInventoryService inventoryService) : base(logger)
        {
            _inventoryService = inventoryService;
        }

        /// <summary>
        /// Retrieves all inventoryDto.
        /// </summary>
        /// <returns>
        /// The response with a collection of inventoryDto DTOs if successful, or a problem 
        /// details object indicating the error if the operation fails.
        /// </returns>
        [HttpGet]
        [ProducesResponseType(200, Type = typeof(IEnumerable<InventoryDto>))]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.ServiceUnavailable)]
        public async Task<IActionResult> GetAllInventorys()
        {
            _logger.LogInformation("{MethodName} method is called", nameof(GetAllInventorys));
            try
            {
                var result = await _inventoryService.GetInventorysDetails(null);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }


        /// <summary>
        /// Retrieves a inventoryDto by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the inventoryDto.</param>
        /// <returns>
        /// The response with the inventoryDto DTO if successful, or a problem details 
        /// object indicating the error if the operation fails.
        /// </returns>
        [HttpGet("{id}")]
        [ProducesResponseType(200, Type = typeof(InventoryDto))]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.ServiceUnavailable)]

        public async Task<IActionResult> GetInventoryById(int id)
        {
            _logger.LogInformation("{MethodName} method is called for the id: {id}", nameof(GetInventoryById), id);
            if (id < 1)
            {
                return StatusCode(StatusCodes.Status400BadRequest);
            }
            try
            {
                var inventoryDto = await _inventoryService.GetInventorysDetails(id);
                return inventoryDto.Count() == 1 ? Ok(inventoryDto) : StatusCode(StatusCodes.Status404NotFound);
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }
        /// <summary>
        /// Inserts a new inventoryDto.
        /// </summary>
        /// <param name="inventoryDto">The DTO representing the inventoryDto to insert.</param>
        /// <returns>
        /// The response with the created inventoryDto DTO if successful, or a problem details 
        /// object indicating the error if the operation fails.
        /// </returns>
        [HttpPost]
        [ProducesResponseType(201)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.ServiceUnavailable)]
        public async Task<IActionResult> InsertInventory([FromBody] InventoryDto inventoryDto)
        {
            _logger.LogInformation("{MethodName} method is called", nameof(InsertInventory));
            try
            {
                // Insert the inventoryDto and retrieve the data
                var InventoryDetail = await _inventoryService.InsertInventoryDetails(inventoryDto);


                return CreatedAtAction(nameof(GetAllInventorys), new { id = inventoryDto.Id }, InventoryDetail);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SQL Error occurred: {Message}", ex.Message);
                return StatusCode((int)HttpStatusCode.InternalServerError, new ProblemDetails
                {
                    Title = "Database Error",
                    Detail = "An error occurred while processing your request. Please try again later.",
                    Status = (int)HttpStatusCode.InternalServerError
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred: {Message}", ex.Message);
                return StatusCode((int)HttpStatusCode.InternalServerError, new ProblemDetails
                {
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred. Please try again later.",
                    Status = (int)HttpStatusCode.InternalServerError
                });
            }
        }

        /// <summary>
        /// Updates an existing inventoryDto.
        /// </summary>
        /// <param name="inventoryDto">The DTO representing the updated inventoryDto.</param>
        /// <returns>
        /// The response with no content if the update is successful, or a problem details 
        /// object indicating the error if the operation fails.
        /// </returns>
        [HttpPut]
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.ServiceUnavailable)]
        public async Task<IActionResult> UpdateInventory([FromBody] InventoryDto inventoryDto)
        {
            _logger.LogInformation("{MethodName} method is called", nameof(UpdateInventory));
            var inventoryDetails = await _inventoryService.GetInventorysDetails((int?)inventoryDto.Id);
            if (inventoryDetails == null)
            {
                return NotFound();
            }

            try
            {
                await _inventoryService.UpdateInventoryDetails(inventoryDto);
                return NoContent();
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SQL Error occurred: {Message}", ex.Message);
                return StatusCode((int)HttpStatusCode.InternalServerError, new ProblemDetails
                {
                    Title = "Database Error",
                    Detail = "An error occurred while processing your request. Please try again later.",
                    Status = (int)HttpStatusCode.InternalServerError
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred: {Message}", ex.Message);
                return StatusCode((int)HttpStatusCode.InternalServerError, new ProblemDetails
                {
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred. Please try again later.",
                    Status = (int)HttpStatusCode.InternalServerError
                });
            }
        }

        /// <summary>
        /// Deletes a inventoryDto by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the inventoryDto to delete.</param>
        /// <returns>
        /// The response with no content if the deletion is successful, or a problem details 
        /// object indicating the error if the operation fails.
        /// </returns>
        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), (int)HttpStatusCode.ServiceUnavailable)]
        public async Task<IActionResult> DeleteInventory(int id)
        {
            _logger.LogInformation("{MethodName} method is called for the id: {id}", nameof(DeleteInventory), id);
            var inventoryDto = await _inventoryService.GetInventorysDetails(id);
            if (inventoryDto == null)
            {
                return NotFound();
            }

            try
            {
                await _inventoryService.DeleteInventoryDetails(id);
                return NoContent();
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "SQL Error occurred: {Message}", ex.Message);
                return StatusCode((int)HttpStatusCode.InternalServerError, new ProblemDetails
                {
                    Title = "Database Error",
                    Detail = "An error occurred while processing your request. Please try again later.",
                    Status = (int)HttpStatusCode.InternalServerError
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred: {Message}", ex.Message);
                return StatusCode((int)HttpStatusCode.InternalServerError, new ProblemDetails
                {
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred. Please try again later.",
                    Status = (int)HttpStatusCode.InternalServerError
                });
            }
        }


        [HttpGet("download-report")]
        [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
        public async Task<IActionResult> DownloadInventoryCostReport()
        {
            _logger.LogInformation(
                "{MethodName} method is called",
                nameof(DownloadInventoryCostReport));

            try
            {
                var inventoryData =
                    await _inventoryService.GetInventoryCostReport();

                using var workbook = new XLWorkbook();

                var worksheet =
                    workbook.Worksheets.Add("Inventory Report");

                // ==========================================
                // TITLE - ROW 1
                // ==========================================

                worksheet.Cell(1, 1)
                    .Value = "Inventory Cost Report";

                worksheet.Range(1, 1, 1, 9)
                    .Merge();

                worksheet.Cell(1, 1)
                    .Style.Font.Bold = true;

                worksheet.Cell(1, 1)
                    .Style.Font.FontSize = 16;

                worksheet.Cell(1, 1)
                    .Style.Alignment.Horizontal =
                        XLAlignmentHorizontalValues.Center;

                worksheet.Cell(1, 1)
                    .Style.Alignment.Vertical =
                        XLAlignmentVerticalValues.Center;

                // ==========================================
                // HEADERS - ROW 2
                // ==========================================

                worksheet.Cell(2, 1).Value = "S.No";
                worksheet.Cell(2, 2).Value = "Item Code";
                worksheet.Cell(2, 3).Value = "Category";
                worksheet.Cell(2, 4).Value = "Sub Category";
                worksheet.Cell(2, 5).Value = "Item Name";
                worksheet.Cell(2, 6).Value = "Type";
                worksheet.Cell(2, 7).Value = "Item Cost";
                worksheet.Cell(2, 8).Value = "Quantity";
                worksheet.Cell(2, 9).Value = "UOM";

                // ==========================================
                // HEADER STYLE
                // ==========================================

                var headerRange =
                    worksheet.Range(2, 1, 2, 9);

                headerRange.Style.Font.Bold = true;

                headerRange.Style.Alignment.Horizontal =
                    XLAlignmentHorizontalValues.Center;

                headerRange.Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Center;

                // ==========================================
                // DATA - START FROM ROW 3
                // ==========================================

                var row = 3;
                var serialNumber = 1;

                foreach (var item in inventoryData)
                {
                    // S.No
                    worksheet.Cell(row, 1)
                        .Value = serialNumber;

                    // Item Code
                    worksheet.Cell(row, 2)
                        .Value = item.ItemCode ?? "";

                    // Category
                    worksheet.Cell(row, 3)
                        .Value = item.Category ?? "";

                    // Sub Category
                    worksheet.Cell(row, 4)
                        .Value = item.SubCategory ?? "";

                    // Item Name
                    worksheet.Cell(row, 5)
                        .Value = item.ItemName ?? "";

                    // Type
                    worksheet.Cell(row, 6)
                        .Value = item.Type ?? "";

                    // Item Cost
                    worksheet.Cell(row, 7)
                        .Value = item.ItemCost;

                    // Quantity
                    worksheet.Cell(row, 8)
                        .Value = item.Quantity;

                    // UOM
                    worksheet.Cell(row, 9)
                        .Value = item.Uom ?? "";

                    row++;
                    serialNumber++;
                }

                // ==========================================
                // ITEM COST FORMAT
                // ==========================================

                if (row > 3)
                {
                    worksheet.Range(
                            3,
                            7,
                            row - 1,
                            7)
                        .Style.NumberFormat.Format =
                            "#,##0.00";
                }

                // ==========================================
                // QUANTITY FORMAT - INTEGER
                // ==========================================

                if (row > 3)
                {
                    worksheet.Range(
                            3,
                            8,
                            row - 1,
                            8)
                        .Style.NumberFormat.Format =
                            "#,##0";
                }

                // ==========================================
                // ALIGNMENT
                // ==========================================

                // S.No
                worksheet.Column(1)
                    .Style.Alignment.Horizontal =
                        XLAlignmentHorizontalValues.Center;

                // Item Code
                worksheet.Column(2)
                    .Style.Alignment.Horizontal =
                        XLAlignmentHorizontalValues.Center;

                // Type
                worksheet.Column(6)
                    .Style.Alignment.Horizontal =
                        XLAlignmentHorizontalValues.Center;

                // Item Cost
                worksheet.Column(7)
                    .Style.Alignment.Horizontal =
                        XLAlignmentHorizontalValues.Right;

                // Quantity
                worksheet.Column(8)
                    .Style.Alignment.Horizontal =
                        XLAlignmentHorizontalValues.Right;

                // UOM
                worksheet.Column(9)
                    .Style.Alignment.Horizontal =
                        XLAlignmentHorizontalValues.Center;

                // ==========================================
                // AUTO WIDTH
                // ==========================================

                worksheet.Columns()
                    .AdjustToContents();

                // ==========================================
                // COLUMN WIDTH
                // ==========================================

                worksheet.Column(1).Width = 8;
                worksheet.Column(2).Width = 15;
                worksheet.Column(3).Width = 20;
                worksheet.Column(4).Width = 20;
                worksheet.Column(5).Width = 30;
                worksheet.Column(6).Width = 15;
                worksheet.Column(7).Width = 15;
                worksheet.Column(8).Width = 12;
                worksheet.Column(9).Width = 10;

                // ==========================================
                // FREEZE HEADER
                // ==========================================

                // Freeze title + header
                worksheet.SheetView.FreezeRows(2);

                // ==========================================
                // FILTER
                // ==========================================

                if (row > 3)
                {
                    worksheet.Range(
                            2,
                            1,
                            row - 1,
                            9)
                        .SetAutoFilter();
                }

                // ==========================================
                // CREATE FILE
                // ==========================================

                using var stream =
                    new MemoryStream();

                workbook.SaveAs(stream);

                stream.Position = 0;

                var fileName =
                    $"Inventory_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(
                    stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while generating inventory cost report");

                return InternalServerError(ex);
            }
        }
        /// <summary>
        /// Uploads inventory master and cost data from an Excel file.
        /// </summary>
        /// <param name="file">Inventory bulk upload Excel file.</param>
        [HttpPost("bulk-upload")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> BulkUpload(IFormFile file)
        {
            try
            {
                var result =
                    await _inventoryService
                        .BulkUploadInventoryAsync(file);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        success = false,
                        message =
                            "An error occurred during inventory CSV upload.",
                        error = ex.Message
                    });
            }
        }
    }
}
