using RestaurantManagement.Domain.Entities;
using RestaurantManagement.Infrastructure.Constants;
using RestaurantManagement.Infrastructure.DatabaseConnection;
using RestaurantManagement.Infrastructure.Interfaces;
using System.Data;
using Dapper;

namespace RestaurantManagement.Infrastructure.Repositories
{
    /// <summary>
    /// Repository class for performing CRUD operations on bill.
    /// </summary>
    public class InventoryRepository : IInventoryRepository
    {
        private readonly IDataBaseConnection _db;

        /// <summary>
        /// Initializes a new instance of the <see cref="InventoryRepository"/> class.
        /// </summary>
        /// <param name="_db">The database connection for accessing billing data.</param>
        public InventoryRepository(IDataBaseConnection db)
        {
            this._db = db;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<Inventorys>> GetInventorysDetails(int? id)
        {
            var spName = SPNames.SP_GETAllINVENTORYDETAIL; // Update the stored procedure name if necessary
            return await Task.Factory.StartNew(() => _db.Connection.Query<Inventorys>(spName,
                new { Id = id }, commandType: CommandType.StoredProcedure).ToList());
        }

        public async Task<Inventorys> InsertInventoryDetails(Inventorys inventorys)
        {
            var spName = SPNames.SP_INSERTINVENTORYDETAIL; // Name of your stored procedure
                                                                 // Define parameters for the stored procedure
            
            

            var parameters = new
            {
               // ItemCode = inventorys.ItemCode,
                Category = inventorys.Category,
                SubCategory = inventorys.SubCategory,
                ItemName = inventorys.ItemName,
                IsVeg = inventorys.IsVeg,
                Description = inventorys.Description,
                Quantity = inventorys.Quantity,
                Uom = inventorys.Uom,
                CreatedBy = inventorys.CreatedBy,

            };

            // Execute the stored procedure and retrieve the inserted data
            var insertedData = await _db.Connection.QuerySingleOrDefaultAsync<Inventorys>(
                spName,
                parameters,
                commandType: CommandType.StoredProcedure
            );

            return insertedData;


        }
        /// <inheritdoc/>
        public async Task UpdateInventoryDetails(Inventorys inventorys)
        {
            var spName = SPNames.SP_UPDATEINVENTORYDETAIL; // Update the stored procedure name if necessary
            

            var parameters = new
            {
                Id = inventorys.Id,
                ItemCode = inventorys.ItemCode,
                Category = inventorys.Category,
                SubCategory = inventorys.SubCategory,
                ItemName = inventorys.ItemName,
                IsVeg = inventorys.IsVeg,
                Description = inventorys.Description,
                Quantity = inventorys.Quantity,
                Uom = inventorys.Uom,
                ModifiedBy = inventorys.ModifiedBy,

            };
            await Task.Factory.StartNew(() =>
                _db.Connection.Execute(spName, parameters, commandType: CommandType.StoredProcedure));
        }

        public async Task<bool> DeleteInventoryDetails(int id)
        {
            var spName = SPNames.SP_DELETEINVENTORYDETAIL; // Update the stored procedure name if necessary
            await Task.Factory.StartNew(() =>
                _db.Connection.Execute(spName, new { Id = id }, commandType: CommandType.StoredProcedure));
            return true;
        }
        public async Task<IEnumerable<InventoryCostReport>> GetInventoryCostReport()
        {
            var spName =
                SPNames.SP_GETINVENTORYCOSTREPORT;

            return await _db.Connection.QueryAsync<InventoryCostReport>(
                spName,
                commandType: CommandType.StoredProcedure
            );
        }
        public async Task<object> BulkInsertInventoryAsync(
     List<InventoryBulkUploadRow> rows)
        {
            var results = new List<object>();

            if (_db.Connection.State != ConnectionState.Open)
                _db.Connection.Open();

            using var transaction =
                _db.Connection.BeginTransaction();

            try
            {
                foreach (var row in rows)
                {
                    // Insert Master
                    var masterResult =
                        await _db.Connection.QueryFirstAsync<dynamic>(
                            "sp_InsertInventoryMaster",
                            new
                            {
                                Category = row.Category,
                                SubCategory = row.SubCategory,
                                ItemName = row.ItemName,
                                IsVeg = row.IsVeg,
                                Description = row.Description,
                                CreatedBy = row.CreatedBy,
                                Quantity = row.Quantity,
                                UOM = row.UOM
                            },
                            transaction,
                            commandType:
                                CommandType.StoredProcedure);

                    int itemId = masterResult.Id;
                    string itemCode = masterResult.ItemCode;

                    // Insert Cost
                    await _db.Connection.ExecuteAsync(
                        "sp_InsertInventoryCost",
                        new
                        {
                            ItemId = itemId,
                            Cost = row.Cost,
                            CreatedBy = row.CreatedBy
                        },
                        transaction,
                        commandType:
                            CommandType.StoredProcedure);

                    results.Add(new
                    {
                        itemId,
                        itemCode,
                        itemName = row.ItemName,
                        cost = row.Cost,
                        status = "Success"
                    });
                }

                transaction.Commit();

                return new
                {
                    success = true,
                    message =
                        "Inventory CSV uploaded successfully.",
                    totalRecords = rows.Count,
                    records = results
                };
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
