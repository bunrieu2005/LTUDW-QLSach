using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class PublisherRepository : IPublisherRepository
    {
        private readonly DbHelper _dbHelper;

        public PublisherRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Publisher>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Publishers ORDER BY PublisherName;";
            string sql = "SELECT * FROM Publishers ORDER BY PublisherName;";
            return await connection.QueryAsync<Publisher>(sql);
        }

        public async Task<Publisher?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Publishers WHERE PublisherId = @Id;";
            string sql = "SELECT * FROM Publishers WHERE PublisherId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<Publisher>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Publisher entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.Publishers (PublisherName, Address, Phone, Email, Website, IsActive, CreatedAt)
            //     VALUES (@PublisherName, @Address, @Phone, @Email, @Website, @IsActive, SYSDATETIME());
            //     SELECT CAST(SCOPE_IDENTITY() as INT);";
            string sql = @"
                INSERT INTO Publishers (PublisherName, Address, Phone, Email, Website, IsActive, CreatedAt)
                VALUES (@PublisherName, @Address, @Phone, @Email, @Website, @IsActive, NOW());
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Publisher entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.Publishers
            //     SET PublisherName = @PublisherName,
            //         Address = @Address,
            //         Phone = @Phone,
            //         Email = @Email,
            //         Website = @Website,
            //         IsActive = @IsActive
            //     WHERE PublisherId = @PublisherId;";
            string sql = @"
                UPDATE Publishers
                SET PublisherName = @PublisherName,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    Website = @Website,
                    IsActive = @IsActive
                WHERE PublisherId = @PublisherId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "DELETE FROM dbo.Publishers WHERE PublisherId = @Id;";
            string sql = "DELETE FROM Publishers WHERE PublisherId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Books WHERE PublisherId = @Id) THEN 1 ELSE 0 END;";
            string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM Books WHERE PublisherId = @Id) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
        }
    }
}