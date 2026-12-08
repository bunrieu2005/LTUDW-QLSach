using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class MemberTypeRepository : IMemberTypeRepository
    {
        private readonly DbHelper _dbHelper;

        public MemberTypeRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<MemberType>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.MemberTypes ORDER BY TypeName;";
            string sql = "SELECT * FROM MemberTypes ORDER BY TypeName;";
            return await connection.QueryAsync<MemberType>(sql);
        }

        public async Task<MemberType?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.MemberTypes WHERE MemberTypeId = @Id;";
            string sql = "SELECT * FROM MemberTypes WHERE MemberTypeId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<MemberType>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(MemberType entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.MemberTypes (TypeName, MaxActiveLoans, LoanPeriodDays, MaxRenewals, IsActive)
            //     VALUES (@TypeName, @MaxActiveLoans, @LoanPeriodDays, @MaxRenewals, @IsActive);
            //     SELECT CAST(SCOPE_IDENTITY() as INT);";
            string sql = @"
                INSERT INTO MemberTypes (TypeName, MaxActiveLoans, LoanPeriodDays, MaxRenewals, IsActive)
                VALUES (@TypeName, @MaxActiveLoans, @LoanPeriodDays, @MaxRenewals, @IsActive);
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(MemberType entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.MemberTypes
            //     SET TypeName = @TypeName,
            //         MaxActiveLoans = @MaxActiveLoans,
            //         LoanPeriodDays = @LoanPeriodDays,
            //         MaxRenewals = @MaxRenewals,
            //         IsActive = @IsActive
            //     WHERE MemberTypeId = @MemberTypeId;";
            string sql = @"
                UPDATE MemberTypes
                SET TypeName = @TypeName,
                    MaxActiveLoans = @MaxActiveLoans,
                    LoanPeriodDays = @LoanPeriodDays,
                    MaxRenewals = @MaxRenewals,
                    IsActive = @IsActive
                WHERE MemberTypeId = @MemberTypeId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "DELETE FROM dbo.MemberTypes WHERE MemberTypeId = @Id;";
            string sql = "DELETE FROM MemberTypes WHERE MemberTypeId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Members WHERE MemberTypeId = @Id) THEN 1 ELSE 0 END;";
            string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM Members WHERE MemberTypeId = @Id) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
        }
    }
}