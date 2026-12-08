using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.DTOs;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class MemberRepository : IMemberRepository
    {
        private readonly DbHelper _dbHelper;

        public MemberRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<(IEnumerable<MemberDTO> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            int? memberTypeId = null,
            bool? isActive = null,
            int page = 1,
            int pageSize = 10)
        {
            using var connection = _dbHelper.GetConnection();

            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            int offset = (page - 1) * pageSize;

            var parameters = new DynamicParameters();
            var whereClauses = new List<string> { "1 = 1" };

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                whereClauses.Add("(m.FullName LIKE @SearchTerm OR m.MemberCode LIKE @SearchTerm OR m.Phone LIKE @SearchTerm)");
                parameters.Add("SearchTerm", $"%{searchTerm.Trim()}%");
            }

            if (memberTypeId.HasValue && memberTypeId.Value > 0)
            {
                whereClauses.Add("m.MemberTypeId = @MemberTypeId");
                parameters.Add("MemberTypeId", memberTypeId.Value);
            }

            if (isActive.HasValue)
            {
                if (isActive.Value)
                    whereClauses.Add("m.MemberStatus = 'Active'");
                else
                    whereClauses.Add("m.MemberStatus <> 'Active'");
            }

            string whereSql = string.Join(" AND ", whereClauses);

            // string countSql = $@"
            //     SELECT COUNT(*)
            //     FROM dbo.Members m
            //     WHERE {whereSql};";
            string countSql = $@"
                SELECT COUNT(*)
                FROM Members m
                WHERE {whereSql};";

            // string dataSql = $@"
            //     SELECT m.*, mt.TypeName
            //     FROM dbo.Members m
            //     INNER JOIN dbo.MemberTypes mt ON m.MemberTypeId = mt.MemberTypeId
            //     WHERE {whereSql}
            //     ORDER BY m.MemberId DESC
            //     OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            string dataSql = $@"
                SELECT m.*, mt.TypeName
                FROM Members m
                INNER JOIN MemberTypes mt ON m.MemberTypeId = mt.MemberTypeId
                WHERE {whereSql}
                ORDER BY m.MemberId DESC
                LIMIT @PageSize OFFSET @Offset;";

            parameters.Add("Offset", offset);
            parameters.Add("PageSize", pageSize);

            int totalCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);
            var data = await connection.QueryAsync<MemberDTO>(dataSql, parameters);

            return (data, totalCount);
        }

        public async Task<MemberDTO?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     SELECT m.*, mt.TypeName
            //     FROM dbo.Members m
            //     INNER JOIN dbo.MemberTypes mt ON m.MemberTypeId = mt.MemberTypeId
            //     WHERE m.MemberId = @Id;";
            string sql = @"
                SELECT m.*, mt.TypeName
                FROM Members m
                INNER JOIN MemberTypes mt ON m.MemberTypeId = mt.MemberTypeId
                WHERE m.MemberId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<MemberDTO>(sql, new { Id = id });
        }

        public async Task<bool> IsCodeExistsAsync(string memberCode, int excludeMemberId = 0)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     SELECT CASE WHEN EXISTS (
            //         SELECT 1 FROM dbo.Members
            //         WHERE MemberCode = @MemberCode AND MemberId <> @ExcludeMemberId
            //     ) THEN 1 ELSE 0 END;";
            string sql = @"
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM Members
                    WHERE MemberCode = @MemberCode AND MemberId <> @ExcludeMemberId
                ) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { MemberCode = memberCode, ExcludeMemberId = excludeMemberId });
        }

        public async Task<int> AddAsync(Member entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.Members (
            //         MemberCode, MemberTypeId, FullName, DateOfBirth, Gender, Email, Phone,
            //         Address, Organization, RegisteredAt, ExpiredAt, MemberStatus, Notes
            //     )
            //     VALUES (
            //         @MemberCode, @MemberTypeId, @FullName, @DateOfBirth, @Gender, @Email, @Phone,
            //         @Address, @Organization, SYSDATETIME(), @ExpiredAt, @MemberStatus, @Notes
            //     );
            //     SELECT CAST(SCOPE_IDENTITY() AS INT);";
            string sql = @"
                INSERT INTO Members (
                    MemberCode, MemberTypeId, FullName, DateOfBirth, Gender, Email, Phone,
                    Address, Organization, RegisteredAt, ExpiredAt, MemberStatus, Notes
                )
                VALUES (
                    @MemberCode, @MemberTypeId, @FullName, @DateOfBirth, @Gender, @Email, @Phone,
                    @Address, @Organization, NOW(), @ExpiredAt, @MemberStatus, @Notes
                );
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateInfoAsync(Member entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.Members
            //     SET MemberCode = @MemberCode,
            //         MemberTypeId = @MemberTypeId,
            //         FullName = @FullName,
            //         DateOfBirth = @DateOfBirth,
            //         Gender = @Gender,
            //         Email = @Email,
            //         Phone = @Phone,
            //         Address = @Address,
            //         Organization = @Organization,
            //         ExpiredAt = @ExpiredAt,
            //         MemberStatus = @MemberStatus,
            //         Notes = @Notes
            //     WHERE MemberId = @MemberId;";
            string sql = @"
                UPDATE Members
                SET MemberCode = @MemberCode,
                    MemberTypeId = @MemberTypeId,
                    FullName = @FullName,
                    DateOfBirth = @DateOfBirth,
                    Gender = @Gender,
                    Email = @Email,
                    Phone = @Phone,
                    Address = @Address,
                    Organization = @Organization,
                    ExpiredAt = @ExpiredAt,
                    MemberStatus = @MemberStatus,
                    Notes = @Notes
                WHERE MemberId = @MemberId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> UpdateStatusAsync(int id, string memberStatus)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "UPDATE dbo.Members SET MemberStatus = @MemberStatus WHERE MemberId = @Id;";
            string sql = "UPDATE Members SET MemberStatus = @MemberStatus WHERE MemberId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id, MemberStatus = memberStatus });
            return rowsAffected > 0;
        }

        public async Task<bool> ExtendExpirationAsync(int id, DateTime newExpiredAt)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "UPDATE dbo.Members SET ExpiredAt = @ExpiredAt WHERE MemberId = @Id;";
            string sql = "UPDATE Members SET ExpiredAt = @ExpiredAt WHERE MemberId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id, ExpiredAt = newExpiredAt });
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "DELETE FROM dbo.Members WHERE MemberId = @Id;";
            string sql = "DELETE FROM Members WHERE MemberId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Loans WHERE MemberId = @Id) THEN 1 ELSE 0 END;";
            string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM Loans WHERE MemberId = @Id) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
        }
    }
}