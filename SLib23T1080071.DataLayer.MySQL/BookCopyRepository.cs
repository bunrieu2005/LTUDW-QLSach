using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using MySqlConnector;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class BookCopyRepository : IBookCopyRepository
    {
        private readonly DbHelper _dbHelper;

        public BookCopyRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<string?> GetBookTitleAsync(int bookId)
        {
            using var connection = _dbHelper.GetConnection();
            return await connection.QueryFirstOrDefaultAsync<string?>(
                "SELECT Title FROM Books WHERE BookId = @bookId;", new { bookId });
        }

        public async Task<IEnumerable<BookCopyRowDTO>> ListByBookAsync(int bookId)
        {
            using var connection = _dbHelper.GetConnection();
            return await connection.QueryAsync<BookCopyRowDTO>(@"
                SELECT c.BookCopyId, c.Barcode, l.LocationName, c.AcquisitionDate,
                       c.AcquisitionPrice, c.CopyCondition, c.CopyStatus, c.Notes
                FROM BookCopies c
                LEFT JOIN Locations l ON l.LocationId = c.LocationId
                WHERE c.BookId = @bookId
                ORDER BY c.Barcode;", new { bookId });
        }

        public async Task<IEnumerable<LocationOptionDTO>> ListLocationsAsync()
        {
            using var connection = _dbHelper.GetConnection();
            return await connection.QueryAsync<LocationOptionDTO>(
                "SELECT LocationId, LocationName FROM Locations WHERE IsActive = 1 ORDER BY LocationName;");
        }

        public async Task AddAsync(BookCopyInputDTO input)
        {
            using var connection = _dbHelper.GetConnection();
            try
            {
                await connection.ExecuteAsync(@"
                    INSERT INTO BookCopies
                        (BookId, Barcode, LocationId, AcquisitionDate, AcquisitionPrice, CopyCondition, Notes)
                    VALUES
                        (@BookId, @Barcode, @LocationId, @AcquisitionDate, @AcquisitionPrice, @CopyCondition, @Notes);",
                    input);
            }
            catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
            {
                throw new Exception("Mã vạch này đã tồn tại.");
            }
        }

        public async Task DeleteAsync(int copyId)
        {
            using var connection = _dbHelper.GetConnection();
            bool used = await connection.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM LoanItems WHERE BookCopyId = @copyId);", new { copyId });
            if (used)
                throw new Exception("Bản sao đã có lịch sử mượn nên không xóa được. Hãy chuyển sang trạng thái Thanh lý.");

            int rows = await connection.ExecuteAsync(
                "DELETE FROM BookCopies WHERE BookCopyId = @copyId AND CopyStatus <> 'OnLoan';", new { copyId });
            if (rows == 0)
                throw new Exception("Không xóa được: bản sao không tồn tại hoặc đang được mượn.");
        }

        public async Task SetStatusAsync(int copyId, string status)
        {
            using var connection = _dbHelper.GetConnection();
            int rows = await connection.ExecuteAsync(@"
                UPDATE BookCopies SET CopyStatus = @status
                WHERE BookCopyId = @copyId AND CopyStatus <> 'OnLoan';", new { copyId, status });
            if (rows == 0)
                throw new Exception("Không đổi được trạng thái: bản sao không tồn tại hoặc đang được mượn.");
        }
    }
}