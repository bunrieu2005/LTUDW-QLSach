using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class LocationRepository : ILocationRepository
    {
        private readonly DbHelper _dbHelper;

        public LocationRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Location>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Locations ORDER BY LocationName;";
            string sql = "SELECT * FROM Locations ORDER BY LocationName;";
            return await connection.QueryAsync<Location>(sql);
        }

        public async Task<Location?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Locations WHERE LocationId = @Id;";
            string sql = "SELECT * FROM Locations WHERE LocationId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<Location>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Location entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.Locations (LocationCode, LocationName, Floor, Room, Shelf, Description, IsActive)
            //     VALUES (@LocationCode, @LocationName, @Floor, @Room, @Shelf, @Description, @IsActive);
            //     SELECT CAST(SCOPE_IDENTITY() as INT);";
            string sql = @"
                INSERT INTO Locations (LocationCode, LocationName, Floor, Room, Shelf, Description, IsActive)
                VALUES (@LocationCode, @LocationName, @Floor, @Room, @Shelf, @Description, @IsActive);
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Location entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.Locations
            //     SET LocationCode = @LocationCode,
            //         LocationName = @LocationName,
            //         Floor = @Floor,
            //         Room = @Room,
            //         Shelf = @Shelf,
            //         Description = @Description,
            //         IsActive = @IsActive
            //     WHERE LocationId = @LocationId;";
            string sql = @"
                UPDATE Locations
                SET LocationCode = @LocationCode,
                    LocationName = @LocationName,
                    Floor = @Floor,
                    Room = @Room,
                    Shelf = @Shelf,
                    Description = @Description,
                    IsActive = @IsActive
                WHERE LocationId = @LocationId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "DELETE FROM dbo.Locations WHERE LocationId = @Id;";
            string sql = "DELETE FROM Locations WHERE LocationId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.BookCopies WHERE LocationId = @Id) THEN 1 ELSE 0 END;";
            string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM BookCopies WHERE LocationId = @Id) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
        }
    }
}