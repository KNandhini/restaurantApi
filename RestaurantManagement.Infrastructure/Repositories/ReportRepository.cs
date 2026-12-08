using RestaurantManagement.Infrastructure.Constants;
using RestaurantManagement.Infrastructure.DatabaseConnection;
using RestaurantManagement.Infrastructure.Interfaces;
using System.Data;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using ClosedXML.Excel;

namespace RestaurantManagement.Infrastructure.Repositories
{
    /// <summary>
    /// Repository class for sold item / sales / bill wise reports.
    /// </summary>
    public class ReportRepository : IReportRepository
    {
        private readonly IDataBaseConnection _db;
        private readonly string _connectionString;

        public ReportRepository(IDataBaseConnection db, IConfiguration configuration)
        {
            _db = db;
            _connectionString = configuration.GetConnectionString("DbConnection");
        }

        /// <inheritdoc/>
        public async Task<object> GetReportsDetails(string reportType, DateTime? startDate, DateTime? endDate,
            string category, string subCategory, string itemName, bool? isVeg)
        {
            try
            {
                string spName = SPNames.SP_GETSOLDITEMWITHPRICEREPORT;

                await using (var connection = new SqlConnection(_connectionString))
                await using (var command = new SqlCommand(spName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@ReportType",
                        string.IsNullOrWhiteSpace(reportType) ? DBNull.Value : reportType.Trim());
                    command.Parameters.AddWithValue("@StartDate", (object)startDate ?? DBNull.Value);
                    command.Parameters.AddWithValue("@EndDate", (object)endDate ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Category",
                        string.IsNullOrWhiteSpace(category) ? DBNull.Value : category.Trim());
                    command.Parameters.AddWithValue("@SubCategory",
                        string.IsNullOrWhiteSpace(subCategory) ? DBNull.Value : subCategory.Trim());
                    command.Parameters.AddWithValue("@ItemName",
                        string.IsNullOrWhiteSpace(itemName) ? DBNull.Value : itemName.Trim());
                    command.Parameters.AddWithValue("@Isveg", (object)isVeg ?? DBNull.Value);

                    using (var adapter = new SqlDataAdapter(command))
                    using (var ds = new DataSet())
                    {
                        adapter.Fill(ds);
                        DataTable table = ds.Tables[0];

                        var type = reportType?.Trim().ToLower();

                        // JSON for the on-screen view
                        if (type == "view")
                        {
                            var list = table.AsEnumerable()
                                .Select(row => table.Columns.Cast<DataColumn>()
                                    .ToDictionary(
                                        col => col.ColumnName,
                                        col => row[col] == DBNull.Value ? null : row[col]))
                                .ToList();

                            return list;
                        }

                        // Bill wise Excel
                        if (type == "billwise")
                        {
                            return GenerateBillwiseExcel(table);
                        }

                        // item / sales Excel
                        return GenerateExcelusingDatatable(table, reportType);
                    }
                }
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        // ------------------------------------------------------------------
        // BILL WISE EXCEL
        // ------------------------------------------------------------------
        private static string GenerateBillwiseExcel(DataTable dt)
        {
            try
            {
                string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "Data");
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string filePath = Path.Combine(folderPath, "BillWiseReport.xlsx");

                string[] headers =
                {
                    "Bill No", "Order No", "Bill Date", "Dish Name",
                    "Food Type", "Qty", "Price", "Total Price"
                };
                int colMax = headers.Length;

                static decimal ToDec(object o) =>
                    o == null || o == DBNull.Value ? 0 : Convert.ToDecimal(o);

                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Bill Wise");

                    // Title
                    var titleRange = ws.Range(1, 1, 1, colMax);
                    titleRange.Merge();
                    titleRange.Value = "AVINYA & INDUS SPICES";
                    titleRange.Style.Font.Bold = true;
                    titleRange.Style.Font.FontSize = 16;
                    titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                    // Subtitle
                    var subtitleRange = ws.Range(2, 1, 2, colMax);
                    subtitleRange.Merge();
                    subtitleRange.Value = "Bill Wise Report";
                    subtitleRange.Style.Font.Bold = true;
                    subtitleRange.Style.Font.FontSize = 14;
                    subtitleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    subtitleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                    // Headers
                    int headerRow = 3;
                    for (int i = 0; i < headers.Length; i++)
                        ws.Cell(headerRow, i + 1).Value = headers[i];

                    var headerRange = ws.Range(headerRow, 1, headerRow, colMax);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    int row = headerRow + 1;
                    decimal grandTotal = 0;

                    // Group by bill (keeps the order from the stored procedure)
                    var bills = dt.AsEnumerable().GroupBy(r => r["Bill No"].ToString());

                    foreach (var bill in bills)
                    {
                        bool first = true;
                        decimal billTotal = 0;

                        foreach (var r in bill)
                        {
                            if (first)
                            {
                                // Bill No / Order No as numbers (removes the green triangle)
                                if (long.TryParse(r["Bill No"]?.ToString(), out long billNo))
                                    ws.Cell(row, 1).Value = billNo;
                                else
                                    ws.Cell(row, 1).Value = r["Bill No"]?.ToString();

                                if (long.TryParse(r["Order No"]?.ToString(), out long orderNo))
                                    ws.Cell(row, 2).Value = orderNo;
                                else
                                    ws.Cell(row, 2).Value = r["Order No"]?.ToString();

                                // Bill date: DATE ONLY, no time
                                if (DateTime.TryParse(r["Bill Date"]?.ToString(), out DateTime billDate))
                                {
                                    ws.Cell(row, 3).Value = billDate.Date;
                                    ws.Cell(row, 3).Style.DateFormat.Format = "dd-MM-yyyy";
                                }

                                first = false;
                            }

                            decimal qty = ToDec(r["Qty"]);
                            decimal price = ToDec(r["Price"]);
                            decimal lineTotal = ToDec(r["Total Price"]);

                            ws.Cell(row, 4).Value = r["Dish Name"]?.ToString();
                            ws.Cell(row, 5).Value = r["Food Type"]?.ToString();

                            // Qty: whole number without any dot
                            var qtyCell = ws.Cell(row, 6);
                            if (qty == decimal.Truncate(qty))
                            {
                                qtyCell.Value = (long)qty;
                                qtyCell.Style.NumberFormat.Format = "0";
                            }
                            else
                            {
                                qtyCell.Value = qty;
                                qtyCell.Style.NumberFormat.Format = "General";
                            }

                            ws.Cell(row, 7).Value = price;
                            ws.Cell(row, 8).Value = lineTotal;

                            billTotal += lineTotal;
                            row++;
                        }

                        // Bill total row
                        var billTotalLabel = ws.Range(row, 1, row, colMax - 1);
                        billTotalLabel.Merge();
                        billTotalLabel.Value = "Bill Total";
                        billTotalLabel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        ws.Cell(row, colMax).Value = billTotal;

                        var billTotalRow = ws.Range(row, 1, row, colMax);
                        billTotalRow.Style.Font.Bold = true;
                        billTotalRow.Style.Fill.BackgroundColor = XLColor.LightGray;

                        grandTotal += billTotal;
                        row++;
                    }

                    // Grand total row
                    var grandLabel = ws.Range(row, 1, row, colMax - 1);
                    grandLabel.Merge();
                    grandLabel.Value = "GRAND TOTAL";
                    grandLabel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    ws.Cell(row, colMax).Value = grandTotal;

                    var grandRow = ws.Range(row, 1, row, colMax);
                    grandRow.Style.Font.Bold = true;
                    grandRow.Style.Fill.BackgroundColor = XLColor.LightSteelBlue;

                    // Price / Total formats and alignment
                    ws.Range(headerRow + 1, 7, row, 8).Style.NumberFormat.Format = "#,##0.00";
                    ws.Range(headerRow + 1, 1, row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Range(headerRow + 1, 6, row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    // Borders and sizing
                    ws.Columns().AdjustToContents();
                    var used = ws.RangeUsed();
                    used.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                    used.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                    used.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                    used.Style.Border.RightBorder = XLBorderStyleValues.Thin;

                    wb.SaveAs(filePath);
                    return filePath;
                }
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        // ------------------------------------------------------------------
        // ITEM / SALES EXCEL
        // ------------------------------------------------------------------
        private static string GenerateExcelusingDatatable(DataTable dt, string reportType)
        {
            try
            {
                string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "Data");
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string filePath = Path.Combine(folderPath, "Report.xlsx");

                using (XLWorkbook wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Sold Items");

                    int colCount = 1, rowCount = 1;
                    int colmaxLength = 0;

                    // "Mode of Payment" expands into 3 columns (Cash, Card, UPI)
                    foreach (DataColumn column in dt.Columns)
                    {
                        if (column.ColumnName == "Mode of Payment")
                            colmaxLength += 3;
                        else
                            colmaxLength += 1;
                    }

                    // Title
                    var titleRange = ws.Range(rowCount, colCount, rowCount, colmaxLength);
                    titleRange.Merge();
                    titleRange.Value = "AVINYA & INDUS SPICES";
                    titleRange.Style.Font.Bold = true;
                    titleRange.Style.Font.FontSize = 16;
                    titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    titleRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;

                    rowCount++;

                    // Subtitle
                    string subtitleText = "Report";
                    if (!string.IsNullOrWhiteSpace(reportType))
                    {
                        if (reportType.Trim().ToLower() == "item")
                            subtitleText = "Sold Item Report";
                        else if (reportType.Trim().ToLower() == "sales")
                            subtitleText = "Sold Sales Report";
                    }

                    var subtitleRange = ws.Range(rowCount, colCount, rowCount, colmaxLength);
                    subtitleRange.Merge();
                    subtitleRange.Value = subtitleText;
                    subtitleRange.Style.Font.Bold = true;
                    subtitleRange.Style.Font.FontSize = 16;
                    subtitleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    subtitleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    subtitleRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;

                    rowCount++;

                    // Column headers
                    int rowStart = 3;
                    int excelCol = 1;

                    foreach (DataColumn column in dt.Columns)
                    {
                        if (column.ColumnName == "Mode of Payment")
                        {
                            ws.Cell(rowStart, excelCol).Value = "Cash";
                            ws.Cell(rowStart, excelCol + 1).Value = "Card";
                            ws.Cell(rowStart, excelCol + 2).Value = "UPI";
                            excelCol += 3;
                        }
                        else
                        {
                            ws.Cell(rowStart, excelCol).Value = column.ColumnName;
                            excelCol++;
                        }
                    }

                    // Rows
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        excelCol = 1;

                        foreach (DataColumn column in dt.Columns)
                        {
                            if (column.ColumnName == "Mode of Payment")
                            {
                                string cashVal = "-", cardVal = "-", upiVal = "-";
                                string paymentValue = dt.Rows[i][column]?.ToString()?.Trim();

                                double.TryParse(dt.Rows[i]["Sub Total"]?.ToString(), out double subTotal);

                                if (!string.IsNullOrWhiteSpace(paymentValue))
                                {
                                    if (paymentValue.Contains(":")) // "Cash:100, Upi:58, Card:50"
                                    {
                                        var parts = paymentValue.Split(',');
                                        foreach (var part in parts)
                                        {
                                            var keyValue = part.Split(':');
                                            if (keyValue.Length == 2)
                                            {
                                                string key = keyValue[0].Trim().ToLower();
                                                string rawVal = keyValue[1].Replace("'", "").Trim();
                                                if (double.TryParse(rawVal, out double val))
                                                {
                                                    if (key == "cash") cashVal = val.ToString();
                                                    else if (key == "card") cardVal = val.ToString();
                                                    else if (key == "upi") upiVal = val.ToString();
                                                }
                                            }
                                        }
                                    }
                                    else // only "Cash" or "Card" or "UPI"
                                    {
                                        string key = paymentValue.ToLower();
                                        if (key == "cash") cashVal = subTotal.ToString();
                                        else if (key == "card") cardVal = subTotal.ToString();
                                        else if (key == "upi") upiVal = subTotal.ToString();
                                    }
                                }

                                ws.Cell(rowStart + i + 1, excelCol).Value = cashVal;
                                ws.Cell(rowStart + i + 1, excelCol + 1).Value = cardVal;
                                ws.Cell(rowStart + i + 1, excelCol + 2).Value = upiVal;

                                excelCol += 3;
                            }
                            else
                            {
                                var cell = ws.Cell(rowStart + i + 1, excelCol);

                                if (column.ColumnName.Equals("Bill Date", StringComparison.OrdinalIgnoreCase))
                                {
                                    // Date only (no time)
                                    var rawValue = dt.Rows[i][column]?.ToString();
                                    if (DateTime.TryParse(rawValue, out DateTime billDate))
                                    {
                                        cell.Value = billDate.Date;
                                        cell.Style.DateFormat.Format = "dd-MM-yyyy";
                                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                    }
                                    else
                                    {
                                        cell.Value = rawValue;
                                    }
                                }
                                else
                                {
                                    cell.Value = dt.Rows[i][column]?.ToString();
                                }
                                excelCol++;
                            }
                        }
                    }

                    // Totals for Sales report
                    if (reportType?.Trim().ToLower() == "sales")
                    {
                        string[] columnsToTotal = new[]
                        {
                            "No of Person", "Parcel Amount", "Sub Total", "Discount Amount",
                            "Net Amount", "CGST", "SGST", "Grand Total", "Cash", "Card", "UPI"
                        };

                        int totalRowIndex = dt.Rows.Count + rowStart + 1;
                        ws.Cell(totalRowIndex, 1).Value = "TOTAL";
                        ws.Cell(totalRowIndex, 1).Style.Font.Bold = true;
                        ws.Cell(totalRowIndex, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                        foreach (IXLCell headerCell in ws.Row(rowStart).CellsUsed())
                        {
                            string colName = headerCell.Value.ToString();
                            if (columnsToTotal.Contains(colName))
                            {
                                int colIndex = headerCell.Address.ColumnNumber;
                                double total = 0;

                                for (int r = rowStart + 1; r <= rowStart + dt.Rows.Count; r++)
                                {
                                    double.TryParse(ws.Cell(r, colIndex).Value.ToString(), out double val);
                                    total += val;
                                }

                                ws.Cell(totalRowIndex, colIndex).Value = total;
                                ws.Cell(totalRowIndex, colIndex).Style.Font.Bold = true;
                            }
                        }

                        var totalRow = ws.Range(totalRowIndex, 1, totalRowIndex, colmaxLength);
                        totalRow.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        totalRow.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
                        totalRow.Style.Fill.BackgroundColor = XLColor.LightGray;
                    }

                    // Formatting
                    ws.Columns().AdjustToContents();
                    var usedRange = ws.RangeUsed();
                    usedRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                    usedRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                    usedRange.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                    usedRange.Style.Border.RightBorder = XLBorderStyleValues.Thin;

                    wb.SaveAs(filePath);
                    return filePath;
                }
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }
    }
}