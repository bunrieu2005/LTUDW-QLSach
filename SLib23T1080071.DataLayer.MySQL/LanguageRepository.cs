using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class LanguageRepository : ILanguageRepository
    {
        private readonly DbHelper _dbHelper;

        public LanguageRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Language>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Languages ORDER BY LanguageName;";
            string sql = "SELECT * FROM Languages ORDER BY LanguageName;";
            return await connection.QueryAsync<Language>(sql);
        }

        public async Task<Language?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Languages WHERE LanguageId = @Id;";
            string sql = "SELECT * FROM Languages WHERE LanguageId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<Language>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Language entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.Languages (LanguageCode, LanguageName, IsActive)
            //     VALUES (@LanguageCode, @LanguageName, @IsActive);
            //     SELECT CAST(SCOPE_IDENTITY() as INT);";
            string sql = @"
                INSERT INTO Languages (LanguageCode, LanguageName, IsActive)
                VALUES (@LanguageCode, @LanguageName, @IsActive);
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Language entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.Languages
            //     SET LanguageCode = @LanguageCode,
            //         LanguageName = @LanguageName,
            //         IsActive = @IsActive
            //     WHERE LanguageId = @LanguageId;";
            string sql = @"
                UPDATE Languages
                SET LanguageCode = @LanguageCode,
                    LanguageName = @LanguageName,
                    IsActive = @IsActive
                WHERE LanguageId = @LanguageId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "DELETE FROM dbo.Languages WHERE LanguageId = @Id;";
            string sql = "DELETE FROM Languages WHERE LanguageId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Books WHERE LanguageId = @Id) THEN 1 ELSE 0 END;";
            string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM Books WHERE LanguageId = @Id) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
        }
    }
}