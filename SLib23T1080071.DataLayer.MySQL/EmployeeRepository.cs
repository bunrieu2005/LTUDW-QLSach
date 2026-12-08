using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly DbHelper _dbHelper;

        public EmployeeRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<Employee>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Employees ORDER BY FirstName, LastName;";
            string sql = "SELECT * FROM Employees ORDER BY FirstName, LastName;";
            return await connection.QueryAsync<Employee>(sql);
        }

        public async Task<(IEnumerable<Employee> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            bool? isWorking = null,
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
                // whereClauses.Add("((LastName + ' ' + FirstName) LIKE @SearchTerm OR Email LIKE @SearchTerm OR Phone LIKE @SearchTerm)");
                whereClauses.Add("(CONCAT(LastName, ' ', FirstName) LIKE @SearchTerm OR Email LIKE @SearchTerm OR Phone LIKE @SearchTerm)");
                parameters.Add("SearchTerm", $"%{searchTerm.Trim()}%");
            }

            if (isWorking.HasValue)
            {
                whereClauses.Add("IsWorking = @IsWorking");
                parameters.Add("IsWorking", isWorking.Value);
            }

            string whereSql = string.Join(" AND ", whereClauses);

            // string countSql = $"SELECT COUNT(*) FROM dbo.Employees WHERE {whereSql};";
            string countSql = $"SELECT COUNT(*) FROM Employees WHERE {whereSql};";
            // string dataSql = $@"
            //     SELECT * FROM dbo.Employees
            //     WHERE {whereSql}
            //     ORDER BY EmployeeId DESC
            //     OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            string dataSql = $@"
                SELECT * FROM Employees
                WHERE {whereSql}
                ORDER BY EmployeeId DESC
                LIMIT @PageSize OFFSET @Offset;";

            parameters.Add("Offset", offset);
            parameters.Add("PageSize", pageSize);

            int totalCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);
            var data = await connection.QueryAsync<Employee>(dataSql, parameters);

            return (data, totalCount);
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT * FROM dbo.Employees WHERE EmployeeId = @Id;";
            string sql = "SELECT * FROM Employees WHERE EmployeeId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { Id = id });
        }

        public async Task<bool> IsEmailExistsAsync(string email, int excludeEmployeeId = 0)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     SELECT CASE WHEN EXISTS (
            //         SELECT 1 FROM dbo.Employees
            //         WHERE Email = @Email AND EmployeeId <> @ExcludeEmployeeId
            //     ) THEN 1 ELSE 0 END;";
            string sql = @"
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM Employees
                    WHERE Email = @Email AND EmployeeId <> @ExcludeEmployeeId
                ) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Email = email, ExcludeEmployeeId = excludeEmployeeId });
        }

        public async Task<int> AddAsync(Employee entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.Employees (FirstName, LastName, DateOfBirth, Email, Phone, Address, Password, IsWorking)
            //     VALUES (@FirstName, @LastName, @DateOfBirth, @Email, @Phone, @Address, @Password, @IsWorking);
            //     SELECT CAST(SCOPE_IDENTITY() AS INT);";
            string sql = @"
                INSERT INTO Employees (FirstName, LastName, DateOfBirth, Email, Phone, Address, Password, IsWorking)
                VALUES (@FirstName, @LastName, @DateOfBirth, @Email, @Phone, @Address, @Password, @IsWorking);
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Employee entity)
        {
            using var connection = _dbHelper.GetConnection();
            // Không ghi đè cột Password tại hàm cập nhật thông tin chung
            // string sql = @"
            //     UPDATE dbo.Employees
            //     SET FirstName = @FirstName,
            //         LastName = @LastName,
            //         DateOfBirth = @DateOfBirth,
            //         Email = @Email,
            //         Phone = @Phone,
            //         Address = @Address,
            //         IsWorking = @IsWorking
            //     WHERE EmployeeId = @EmployeeId;";
            string sql = @"
                UPDATE Employees
                SET FirstName = @FirstName,
                    LastName = @LastName,
                    DateOfBirth = @DateOfBirth,
                    Email = @Email,
                    Phone = @Phone,
                    Address = @Address,
                    IsWorking = @IsWorking
                WHERE EmployeeId = @EmployeeId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> UpdatePasswordAsync(int id, string newPassword)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "UPDATE dbo.Employees SET Password = @Password WHERE EmployeeId = @Id;";
            string sql = "UPDATE Employees SET Password = @Password WHERE EmployeeId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id, Password = newPassword });
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "DELETE FROM dbo.Employees WHERE EmployeeId = @Id;";
            string sql = "DELETE FROM Employees WHERE EmployeeId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // Kiểm tra xem nhân viên đã từng lập phiếu mượn/trả sách chưa (đổi tên bảng nếu DB bạn đặt khác)
            // string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Loans WHERE EmployeeId = @Id) THEN 1 ELSE 0 END;";
            string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM Loans WHERE EmployeeId = @Id) THEN 1 ELSE 0 END;";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Id = id });
        }
    }
}