using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class AuthorRepository : IAuthorRepository
    {
        private readonly DbHelper _dbHelper;

        public AuthorRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Author>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Authors ORDER BY AuthorName;";
            string sql = "SELECT * FROM Authors ORDER BY AuthorName;";
            return await connection.QueryAsync<Author>(sql);
        }

        public async Task<Author?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Authors WHERE AuthorId = @Id;";
            string sql = "SELECT * FROM Authors WHERE AuthorId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<Author>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Author entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.Authors (AuthorName, Biography, BirthDate, DeathDate, IsActive)
            //     VALUES (@AuthorName, @Biography, @BirthDate, @DeathDate, @IsActive);
            //     SELECT CAST(SCOPE_IDENTITY() as INT);";
            string sql = @"
                INSERT INTO Authors (AuthorName, Biography, BirthDate, DeathDate, IsActive)
                VALUES (@AuthorName, @Biography, @BirthDate, @DeathDate, @IsActive);
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Author entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.Authors
            //     SET AuthorName = @AuthorName,
            //         Biography = @Biography,
            //         BirthDate = @BirthDate,
            //         DeathDate = @DeathDate,
            //         IsActive = @IsActive
            //     WHERE AuthorId = @AuthorId;";
            string sql = @"
                UPDATE Authors
                SET AuthorName = @AuthorName,
                    Biography = @Biography,
                    BirthDate = @BirthDate,
                    DeathDate = @DeathDate,
                    IsActive = @IsActive
                WHERE AuthorId = @AuthorId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "DELETE FROM dbo.Authors WHERE AuthorId = @Id;";
            string sql = "DELETE FROM Authors WHERE AuthorId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.BookAuthors WHERE AuthorId = @Id) THEN 1 ELSE 0 END;";
            string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM BookAuthors WHERE AuthorId = @Id) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
        }
    }
}