using System;

namespace SLib23T1080001.DataLayer.SQLServer
{
    /// <summary>Các đoạn SQL / hàm tiện ích dùng chung cho LoanRepository và ReturnRepository.</summary>
    internal static class LoanSql
    {
        /// <summary>
        /// SELECT một dòng mượn (LoanItems) kèm phiếu, độc giả, bản sao, đầu sách -> map sang LoanItemRowDTO.
        /// Nối thêm WHERE / ORDER BY phía sau.
        /// </summary>
        public const string ItemSelect = @"
            SELECT li.LoanItemId, li.LoanId, l.LoanCode,
                   m.MemberId, m.MemberCode, m.FullName,
                   c.BookCopyId, c.Barcode, c.CopyCondition, b.BookId, b.Title,
                   l.BorrowedAt, li.DueAt, li.ReturnedAt, li.ItemStatus, li.ReturnCondition, li.Notes" + ItemFrom;

        /// <summary>Phần FROM / JOIN của ItemSelect, dùng riêng khi chỉ cần đếm.</summary>
        public const string ItemFrom = @"
            FROM LoanItems li
            JOIN Loans l      ON l.LoanId = li.LoanId
            JOIN Members m    ON m.MemberId = l.MemberId
            JOIN BookCopies c ON c.BookCopyId = li.BookCopyId
            JOIN Books b      ON b.BookId = c.BookId ";

        /// <summary>
        /// Câu lệnh đóng phiếu: phiếu nào còn Active mà không còn cuốn nào đang mượn thì chuyển sang Completed.
        /// Tham số: @loanIds.
        /// </summary>
        public const string CompleteFinishedLoans = @"
            UPDATE Loans l
            SET l.LoanStatus = 'Completed'
            WHERE l.LoanId IN @loanIds
              AND l.LoanStatus = 'Active'
              AND NOT EXISTS (SELECT 1 FROM LoanItems li
                              WHERE li.LoanId = l.LoanId AND li.ItemStatus = 'Borrowed');";

        /// <summary>Thời điểm hiện tại, bỏ phần lẻ dưới giây (cột DATETIME(0) chỉ lưu đến giây).</summary>
        public static DateTime Now()
        {
            var now = DateTime.Now;
            return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        }

        /// <summary>Chuẩn hóa từ khóa tìm kiếm thành mẫu LIKE; null nếu rỗng.</summary>
        public static string? LikePattern(string? keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword)) return null;
            var escaped = keyword.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            return "%" + escaped + "%";
        }
    }
}
