using AutoMapper;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Http;
using RestaurantManagement.Application.Dtos;
using RestaurantManagement.Application.Interfaces;
using RestaurantManagement.Domain.Entities;
using RestaurantManagement.Infrastructure.Interfaces;
using System;
using System.Collections.Generic;
using System.Formats.Asn1;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RestaurantManagement.Application.Services
{
    /// <summary>
    /// Service class for performing CRUD operations on inventorys.
    /// </summary>
    public class InventoryService : IInventoryService
    {
        private readonly IInventoryRepository _inventoryRepository;
        private readonly IMapper _mapper;

        /// <summary>
        /// Initializes a new instance of the <see cref="InventoryService"/> class.
        /// </summary>
        /// <param name="InventoryRepository">The repository for accessing InventoryDto data.</param>
        /// <param name="mapper">The AutoMapper instance for mapping between entity and DTO.</param>
        public InventoryService(IInventoryRepository inventoryRepository, IMapper mapper)
        {
            _inventoryRepository = inventoryRepository;
            _mapper = mapper;
        }
        /// <inheritdoc/>
        public async Task<IEnumerable<InventoryDto>> GetInventorysDetails(int? id)
        {
            var Inventorys = await _inventoryRepository.GetInventorysDetails(id);

            var InventoryDetails = _mapper.Map<IEnumerable<InventoryDto>>(Inventorys);
            return InventoryDetails;
        }
        /// <inheritdoc/>
        public async Task<InventoryDto> InsertInventoryDetails(InventoryDto inventoryDto)
        {

            var Inventory = _mapper.Map<Inventorys>(inventoryDto);
            var insertedData = await _inventoryRepository.InsertInventoryDetails(Inventory);
            if (insertedData == null)
            {
                // Handle the case where the insertion was not successful
                throw new Exception("Inventory insertion failed.");
            }
            return _mapper.Map<InventoryDto>(insertedData);

        }
        /// <inheritdoc/>
        public async Task UpdateInventoryDetails(InventoryDto inventoryDto)
        {
            var Inventory = _mapper.Map<Inventorys>(inventoryDto);
            await _inventoryRepository.UpdateInventoryDetails(Inventory);
        }
        /// <inheritdoc/>
        public async Task<bool> DeleteInventoryDetails(int id)
        {
            return await _inventoryRepository.DeleteInventoryDetails(id);
        }

        public async Task<IEnumerable<InventoryCostReport>> GetInventoryCostReport()
        {
            return await _inventoryRepository
                .GetInventoryCostReport();
        }

        /// <summary>
        /// Uploads inventory master and cost data from an Excel file.
        /// </summary>
        /// <summary>
        /// Uploads inventory master and cost data from a CSV file.
        /// </summary>
        public async Task<object> BulkUploadInventoryAsync(
            IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return new
                {
                    success = false,
                    message = "Please select a CSV file.",
                    errors = new List<InventoryBulkUploadError>()
                };
            }

            var extension = Path.GetExtension(file.FileName);

            if (!extension.Equals(
                    ".csv",
                    StringComparison.OrdinalIgnoreCase))
            {
                return new
                {
                    success = false,
                    message = "Only .csv files are allowed.",
                    errors = new List<InventoryBulkUploadError>()
                };
            }

            var inventoryRows =
                new List<InventoryBulkUploadRow>();

            var validationErrors =
                new List<InventoryBulkUploadError>();

            try
            {
                using var stream = file.OpenReadStream();

                using var reader = new StreamReader(
                    stream);

                var config = new CsvConfiguration(
                    CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = true,
                    TrimOptions = TrimOptions.Trim,
                    IgnoreBlankLines = true,
                    MissingFieldFound = null,
                    HeaderValidated = null,
                    BadDataFound = null
                };

                using var csv = new CsvReader(
                    reader,
                    config);

                // Read CSV header
                if (!await csv.ReadAsync())
                {
                    return new
                    {
                        success = false,
                        message = "CSV file is empty.",
                        errors = new List<InventoryBulkUploadError>()
                    };
                }

                csv.ReadHeader();

                var headers = csv.HeaderRecord?
                    .Select(x => x.Trim())
                    .ToList()
                    ?? new List<string>();

                // ==========================================
                // REQUIRED COLUMNS
                // ==========================================

                var requiredHeaders = new[]
                {
                "Category",
                "SubCategory",
                "ItemName",
                "IsVeg",
                "Description",
                "Quantity",
                "UOM",
                "CreatedBy",
                "Cost"
            };

                var missingHeaders =
                    requiredHeaders
                        .Where(required =>
                            !headers.Any(header =>
                                header.Equals(
                                    required,
                                    StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                if (missingHeaders.Any())
                {
                    return new
                    {
                        success = false,
                        message = "Required columns are missing.",
                        missingColumns = missingHeaders,
                        errors = new List<InventoryBulkUploadError>()
                    };
                }

                // ==========================================
                // READ EACH CSV ROW
                // ==========================================

                while (await csv.ReadAsync())
                {
                    var rowNumber =
                        csv.Context.Parser.Row;

                    var rowHasError = false;

                    // --------------------------------------
                    // CATEGORY
                    // --------------------------------------

                    var category =
                        csv.GetField("Category")?.Trim();

                    if (string.IsNullOrWhiteSpace(category))
                    {
                        validationErrors.Add(
                            new InventoryBulkUploadError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "Category",
                                Message = "Category is required."
                            });

                        rowHasError = true;
                    }

                    // --------------------------------------
                    // SUB CATEGORY
                    // --------------------------------------

                    var subCategory =
                        csv.GetField("SubCategory")?.Trim();

                    if (string.IsNullOrWhiteSpace(subCategory))
                    {
                        validationErrors.Add(
                            new InventoryBulkUploadError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "SubCategory",
                                Message = "SubCategory is required."
                            });

                        rowHasError = true;
                    }

                    // --------------------------------------
                    // ITEM NAME
                    // --------------------------------------

                    var itemName =
                        csv.GetField("ItemName")?.Trim();

                    if (string.IsNullOrWhiteSpace(itemName))
                    {
                        validationErrors.Add(
                            new InventoryBulkUploadError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "ItemName",
                                Message = "ItemName is required."
                            });

                        rowHasError = true;
                    }

                    // --------------------------------------
                    // IS VEG
                    // --------------------------------------

                    var isVegValue =
                        csv.GetField("IsVeg")?.Trim();

                    bool isVeg = false;

                    if (isVegValue == "1" ||
                        isVegValue?.Equals(
                            "true",
                            StringComparison.OrdinalIgnoreCase) == true)
                    {
                        isVeg = true;
                    }
                    else if (isVegValue == "0" ||
                             isVegValue?.Equals(
                                 "false",
                                 StringComparison.OrdinalIgnoreCase) == true)
                    {
                        isVeg = false;
                    }
                    else
                    {
                        validationErrors.Add(
                            new InventoryBulkUploadError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "IsVeg",
                                Message =
                                    "IsVeg must be 0, 1, true or false."
                            });

                        rowHasError = true;
                    }

                    // --------------------------------------
                    // DESCRIPTION
                    // --------------------------------------

                    var description =
                        csv.GetField("Description")?.Trim()
                        ?? string.Empty;

                    // --------------------------------------
                    // QUANTITY
                    // --------------------------------------

                    var quantityValue =
                        csv.GetField("Quantity")?.Trim();

                    int? quantity = null;

                    if (!string.IsNullOrWhiteSpace(quantityValue))
                    {
                        if (int.TryParse(
                                quantityValue,
                                NumberStyles.Integer,
                                CultureInfo.InvariantCulture,
                                out var parsedQuantity))
                        {
                            quantity = parsedQuantity;
                        }
                        else
                        {
                            validationErrors.Add(
                                new InventoryBulkUploadError
                                {
                                    RowNumber = rowNumber,
                                    ColumnName = "Quantity",
                                    Message =
                                        "Quantity must be a valid integer."
                                });

                            rowHasError = true;
                        }
                    }

                    // --------------------------------------
                    // UOM
                    // --------------------------------------

                    var uom =
                        csv.GetField("UOM")?.Trim()
                        ?? string.Empty;

                    // --------------------------------------
                    // CREATED BY
                    // --------------------------------------

                    var createdBy =
                        csv.GetField("CreatedBy")?.Trim();

                    if (string.IsNullOrWhiteSpace(createdBy))
                    {
                        validationErrors.Add(
                            new InventoryBulkUploadError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "CreatedBy",
                                Message = "CreatedBy is required."
                            });

                        rowHasError = true;
                    }

                    // --------------------------------------
                    // COST
                    // --------------------------------------

                    var costValue =
                        csv.GetField("Cost")?.Trim();

                    decimal cost = 0;

                    if (string.IsNullOrWhiteSpace(costValue))
                    {
                        validationErrors.Add(
                            new InventoryBulkUploadError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "Cost",
                                Message = "Cost is required."
                            });

                        rowHasError = true;
                    }
                    else if (!decimal.TryParse(
                                 costValue,
                                 NumberStyles.Number,
                                 CultureInfo.InvariantCulture,
                                 out cost))
                    {
                        validationErrors.Add(
                            new InventoryBulkUploadError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "Cost",
                                Message =
                                    "Cost must be a valid decimal value."
                            });

                        rowHasError = true;
                    }
                    else if (cost < 0)
                    {
                        validationErrors.Add(
                            new InventoryBulkUploadError
                            {
                                RowNumber = rowNumber,
                                ColumnName = "Cost",
                                Message =
                                    "Cost cannot be negative."
                            });

                        rowHasError = true;
                    }

                    // --------------------------------------
                    // ADD ONLY VALID ROW
                    // --------------------------------------

                    if (!rowHasError)
                    {
                        inventoryRows.Add(
                            new InventoryBulkUploadRow
                            {
                                Category = category!,
                                SubCategory = subCategory!,
                                ItemName = itemName!,
                                IsVeg = isVeg,
                                Description = description,
                                Quantity = quantity,
                                UOM = uom,
                                CreatedBy = createdBy!,
                                Cost = cost
                            });
                    }
                }

                // ==========================================
                // RETURN ALL VALIDATION ERRORS
                // BEFORE DATABASE INSERT
                // ==========================================

                if (validationErrors.Any())
                {
                    return new
                    {
                        success = false,
                        message =
                            "CSV validation failed. No records were inserted.",
                        errors = validationErrors
                    };
                }

                if (!inventoryRows.Any())
                {
                    return new
                    {
                        success = false,
                        message =
                            "No inventory records found in CSV.",
                        errors = validationErrors
                    };
                }

                // ==========================================
                // DATABASE INSERT
                // ==========================================

                return await _inventoryRepository
                    .BulkInsertInventoryAsync(
                        inventoryRows);
            }
            catch (Exception ex)
            {
                return new
                {
                    success = false,
                    message =
                        "Error while processing CSV file.",
                    error = ex.Message,
                    errors = validationErrors
                };
            }
        }
    }
}
