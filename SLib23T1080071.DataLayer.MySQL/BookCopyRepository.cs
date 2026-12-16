using System;
using System.Collections.Generic;
using System.Linq;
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

        public async Task<BookCopyBulkResultDTO> AddManyAsync(BookCopyInputDTO input, IReadOnlyCollection<string> barcodes)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            // Mã vạch đã có trong CSDL thì bỏ qua, chỉ thêm các mã còn lại.
            var existing = (await connection.QueryAsync<string>(
                "SELECT Barcode FROM BookCopies WHERE Barcode IN @barcodes ORDER BY Barcode;",
                new { barcodes }, transaction)).ToList();
            var existingSet = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

            var rows = barcodes
                .Where(b => !existingSet.Contains(b))
                .Select(b => new
                {
                    input.BookId,
                    Barcode = b,
                    input.LocationId,
                    input.AcquisitionDate,
                    input.AcquisitionPrice,
                    input.CopyCondition,
                    input.Notes
                })
                .ToList();

            try
            {
                if (rows.Count > 0)
                {
                    await connection.ExecuteAsync(@"
                        INSERT INTO BookCopies
                            (BookId, Barcode, LocationId, AcquisitionDate, AcquisitionPrice, CopyCondition, Notes)
                        VALUES
                            (@BookId, @Barcode, @LocationId, @AcquisitionDate, @AcquisitionPrice, @CopyCondition, @Notes);",
                        rows, transaction);
                }
                await transaction.CommitAsync();
            }
            catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
            {
                // Có người khác vừa thêm trùng mã trong lúc xử lý: transaction bị hủy, không thêm bản nào.
                throw new Exception("Có mã vạch vừa bị trùng trong lúc thêm, chưa có bản sao nào được thêm. Vui lòng thử lại.");
            }

            return new BookCopyBulkResultDTO { Affected = rows.Count, Skipped = existing };
        }

        public async Task<BookCopyBulkResultDTO> DeleteManyAsync(int bookId, IReadOnlyCollection<int> copyIds)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            // Bản sao đang mượn hoặc đã có lịch sử mượn thì không được xóa.
            var skipped = (await connection.QueryAsync<string>(@"
                SELECT c.Barcode
                FROM BookCopies c
                WHERE c.BookId = @bookId
                  AND c.BookCopyId IN @copyIds
                  AND (c.CopyStatus = 'OnLoan'
                       OR EXISTS (SELECT 1 FROM LoanItems li WHERE li.BookCopyId = c.BookCopyId))
                ORDER BY c.Barcode;", new { bookId, copyIds }, transaction)).ToList();

            int deleted = await connection.ExecuteAsync(@"
                DELETE FROM BookCopies
                WHERE BookId = @bookId
                  AND BookCopyId IN @copyIds
                  AND CopyStatus <> 'OnLoan'
                  AND NOT EXISTS (SELECT 1 FROM LoanItems li WHERE li.BookCopyId = BookCopies.BookCopyId);",
                new { bookId, copyIds }, transaction);

            await transaction.CommitAsync();
            return new BookCopyBulkResultDTO { Affected = deleted, Skipped = skipped };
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