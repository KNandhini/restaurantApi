using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace RestaurantManagement.Application.Dtos
{
    public class InventoryDto
    {
        /// <summary>
        /// Gets or sets the unique identifier for the menu item.
        /// </summary>
        [JsonPropertyName("id")]
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the unique code for the menu item.
        /// </summary>
        [JsonPropertyName("itemCode")]
        public string ItemCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category of the menu item.
        /// </summary>
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the subcategory of the menu item.
        /// </summary>
        [JsonPropertyName("subCategory")]
        public string SubCategory { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the menu item.
        /// </summary>
        [JsonPropertyName("itemName")]
        public string ItemName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the item is vegetarian.
        /// </summary>
        [JsonPropertyName("isVeg")]
        public bool IsVeg { get; set; } = true;
        

        /// <summary>
        /// Gets or sets the description of the menu item.
        /// </summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("Quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("uom")]
        public string Uom { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the user who created the record.
        /// </summary>
        [JsonPropertyName("createdBy")]
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date and time the record was created.
        /// </summary>
        [JsonPropertyName("createdDate")]
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the user who last modified the record.
        /// </summary>
        [JsonPropertyName("modifiedBy")]
        public string? ModifiedBy { get; set; } = null;

        /// <summary>
        /// Gets or sets the date and time the record was last modified.
        /// </summary>
        [JsonPropertyName("modifiedDate")]
        public DateTime? ModifiedDate { get; set; } = null;

    }


    public class InventoryCostReportDto
    {
        /// <summary>
        /// Gets or sets the unique code for the inventory item.
        /// </summary>
        [JsonPropertyName("itemCode")]
        public string ItemCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category of the inventory item.
        /// </summary>
        [JsonPropertyName("category")]
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the subcategory of the inventory item.
        /// </summary>
        [JsonPropertyName("subCategory")]
        public string SubCategory { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the inventory item.
        /// </summary>
        [JsonPropertyName("itemName")]
        public string ItemName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the type of the inventory item.
        /// </summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the cost of the inventory item.
        /// </summary>
        [JsonPropertyName("itemCost")]
        public decimal ItemCost { get; set; }

        /// <summary>
        /// Gets or sets the quantity of the inventory item.
        /// </summary>
        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        /// <summary>
        /// Gets or sets the unit of measurement.
        /// </summary>
        [JsonPropertyName("uom")]
        public string? UOM { get; set; } = string.Empty;
    }

    public class InventoryBulkUploadErrorDto
    {
        /// <summary>
        /// Gets or sets the CSV row number containing the error.
        /// </summary>
        [JsonPropertyName("rowNumber")]
        public int RowNumber { get; set; }

        /// <summary>
        /// Gets or sets the CSV column name containing the error.
        /// </summary>
        [JsonPropertyName("columnName")]
        public string ColumnName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the validation error message.
        /// </summary>
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }
}
