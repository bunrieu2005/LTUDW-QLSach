using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly DbHelper _dbHelper;

        public CategoryRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Category>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Categories ORDER BY CategoryName;";
            string sql = "SELECT * FROM Categories ORDER BY CategoryName;";
            return await connection.QueryAsync<Category>(sql);
        }

        public async Task<Category?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Categories WHERE CategoryId = @Id;";
            string sql = "SELECT * FROM Categories WHERE CategoryId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Category entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.Categories (CategoryName, ParentCategoryId, Description, IsActive)
            //     VALUES (@CategoryName, @ParentCategoryId, @Description, @IsActive);
            //     SELECT CAST(SCOPE_IDENTITY() as INT);";
            string sql = @"
                INSERT INTO Categories (CategoryName, ParentCategoryId, Description, IsActive)
                VALUES (@CategoryName, @ParentCategoryId, @Description, @IsActive);
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Category entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.Categories
            //     SET CategoryName = @CategoryName,
            //         ParentCategoryId = @ParentCategoryId,
            //         Description = @Description,
            //         IsActive = @IsActive
            //     WHERE CategoryId = @CategoryId;";
            string sql = @"
                UPDATE Categories
                SET CategoryName = @CategoryName,
                    ParentCategoryId = @ParentCategoryId,
                    Description = @Description,
                    IsActive = @IsActive
                WHERE CategoryId = @CategoryId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "DELETE FROM dbo.Categories WHERE CategoryId = @Id;";
            string sql = "DELETE FROM Categories WHERE CategoryId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     SELECT CASE
            //         WHEN EXISTS (SELECT 1 FROM dbo.BookCategories WHERE CategoryId = @Id)
            //           OR EXISTS (SELECT 1 FROM dbo.Categories WHERE ParentCategoryId = @Id)
            //         THEN 1 ELSE 0 END;";
            string sql = @"
                SELECT CASE
                    WHEN EXISTS (SELECT 1 FROM BookCategories WHERE CategoryId = @Id)
                      OR EXISTS (SELECT 1 FROM Categories WHERE ParentCategoryId = @Id)
                    THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
        }
    }
}