using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.BusinessLayer
{
    /// <summary>
    /// Nghiệp vụ MƯỢN SÁCH.
    /// Quy tắc cho mượn (kiểm tra theo thứ tự):
    ///   R1. Độc giả phải tồn tại.
    ///   R2. Thẻ ở trạng thái Hoạt động (Active).
    ///   R3. Thẻ chưa hết hạn (ExpiredAt rỗng hoặc >= hôm nay).
    ///   R4. Loại độc giả còn áp dụng (MemberTypes.IsActive).
    ///   R5. Không giữ sách quá hạn.
    ///   R6. Số sách đang mượn + số sách mượn thêm &lt;= MaxActiveLoans của loại độc giả.
    ///   R7. Mã vạch phải tồn tại.
    ///   R8. Bản sao phải ở trạng thái Sẵn sàng (Available).
    ///   R9. Đầu sách còn phục vụ (Books.IsActive).
    ///   R10. Không mượn 2 bản của cùng một đầu sách (trong phiếu, hoặc đang mượn từ trước).
    /// Hạn trả = ngày mượn + LoanPeriodDays của loại độc giả (áp dụng cho từng cuốn).
    /// </summary>
    public class LoanService
    {
        public const int MaxNotesLength = 250;
        public const int MaxCancelReasonLength = 200;
        public const int PageSize = 15;

        /// <summary>Các giá trị lọc trạng thái phiếu hợp lệ ("Overdue" = phiếu còn sách quá hạn).</summary>
        public static readonly string[] LoanStatusFilters = { "Active", "Overdue", "Completed", "Cancelled" };

        private readonly ILoanRepository _repository;

        public LoanService(ILoanRepository repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// Tra cứu độc giả để lập phiếu: thông tin thẻ, sách đang mượn và các lý do không được mượn (R2–R6).
        /// Trả về null nếu không tìm thấy (R1).
        /// </summary>
        public async Task<MemberLoanInfoDTO?> GetMemberLoanInfoAsync(string? memberCode)
        {
            if (string.IsNullOrWhiteSpace(memberCode)) return null;

            var member = await _repository.GetMemberAsync(memberCode.Trim());
            if (member == null) return null;

            member.CurrentItems = (await _repository.ListBorrowingByMemberAsync(member.MemberId)).ToList();
            member.Blockers = CheckEligibility(member);
            return member;
        }

        /// <summary>Lập một phiếu mượn gồm một hoặc nhiều bản sao. Trả về LoanId của phiếu mới.</summary>
        public async Task<int> BorrowAsync(string? memberCode, string? barcodesText, string? notes)
        {
            // --- Kiểm tra dữ liệu nhập ---
            if (string.IsNullOrWhiteSpace(memberCode))
                throw new BusinessRuleException("Vui lòng nhập mã độc giả.");

            var barcodes = ParseBarcodes(barcodesText);
            if (barcodes.Count == 0)
                throw new BusinessRuleException("Vui lòng nhập ít nhất một mã vạch sách.");

            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (notes != null && notes.Length > MaxNotesLength)
                throw new BusinessRuleException($"Ghi chú không được vượt quá {MaxNotesLength} ký tự.");

            // --- R1–R6: điều kiện của độc giả ---
            var member = await GetMemberLoanInfoAsync(memberCode)
                         ?? throw new BusinessRuleException($"Không tìm thấy độc giả có mã \"{memberCode.Trim()}\".");

            if (!member.CanBorrow)
                throw new BusinessRuleException("Độc giả không đủ điều kiện mượn sách.", member.Blockers);

            if (barcodes.Count > member.RemainingSlots)
                throw new BusinessRuleException(
                    $"Độc giả đang mượn {member.BorrowingCount}/{member.MaxActiveLoans} cuốn, chỉ được mượn thêm " +
                    $"{member.RemainingSlots} cuốn nhưng phiếu có {barcodes.Count} mã vạch.");

            // --- R7–R10: điều kiện của từng bản sao ---
            var copies = (await _repository.GetCopiesByBarcodesAsync(barcodes))
                .ToDictionary(c => c.Barcode, StringComparer.OrdinalIgnoreCase);
            var borrowingBookIds = member.CurrentItems.Select(x => x.BookId).ToHashSet();
            var bookInSlip = new Dictionary<int, string>();
            var errors = new List<string>();

            foreach (var code in barcodes)
            {
                if (!copies.TryGetValue(code, out var copy))
                {
                    errors.Add($"{code}: mã vạch không tồn tại.");
                    continue;
                }
                if (copy.CopyStatus != "Available")
                {
                    errors.Add($"{code}: bản sao \"{copy.Title}\" đang ở trạng thái \"{DisplayText.CopyStatus(copy.CopyStatus)}\".");
                    continue;
                }
                if (!copy.BookIsActive)
                {
                    errors.Add($"{code}: đầu sách \"{copy.Title}\" đã ngừng phục vụ.");
                    continue;
                }
                if (borrowingBookIds.Contains(copy.BookId))
                {
                    errors.Add($"{code}: độc giả đang mượn một bản khác của \"{copy.Title}\".");
                    continue;
                }
                if (bookInSlip.TryGetValue(copy.BookId, out var other))
                {
                    errors.Add($"{code}: trùng đầu sách \"{copy.Title}\" với mã {other} trong cùng phiếu.");
                    continue;
                }
                bookInSlip[copy.BookId] = code;
            }

            if (errors.Count > 0)
                throw new BusinessRuleException("Không thể lập phiếu mượn.", errors);

            // --- Ghi phiếu (repository khóa dữ liệu và kiểm tra lại trong transaction) ---
            var dueAt = DateTime.Today.AddDays(member.LoanPeriodDays);
            var copyIds = barcodes.Select(b => copies[b].BookCopyId).ToList();
            return await _repository.CreateLoanAsync(member.MemberId, member.MaxActiveLoans, copyIds, dueAt, notes);
        }

        /// <summary>Tìm đầu sách (tên / tác giả / ISBN / mã vạch) để chọn nhanh khi lập phiếu. Cần tối thiểu 2 ký tự.</summary>
        public async Task<List<BookForLoanDTO>> SearchBooksAsync(string? keyword)
        {
            keyword = keyword?.Trim();
            if (string.IsNullOrEmpty(keyword) || keyword.Length < 2) return new List<BookForLoanDTO>();
            return (await _repository.SearchBooksForLoanAsync(keyword, 10)).ToList();
        }

        /// <summary>Kiểm tra nhanh một mã vạch vừa quét: có tồn tại không, có cho mượn được không (R7–R9).</summary>
        public async Task<CopyLookupDTO> LookupCopyAsync(string? barcode)
        {
            barcode = barcode?.Trim() ?? "";
            if (barcode.Length == 0)
                return new CopyLookupDTO { Message = "Vui lòng nhập mã vạch." };

            var copy = (await _repository.GetCopiesByBarcodesAsync(new[] { barcode })).FirstOrDefault();
            if (copy == null)
                return new CopyLookupDTO { Barcode = barcode, Message = $"Mã vạch \"{barcode}\" không tồn tại." };

            var result = new CopyLookupDTO
            {
                Found = true,
                Barcode = copy.Barcode,
                BookId = copy.BookId,
                Title = copy.Title,
                LocationName = copy.LocationName
            };
            if (copy.CopyStatus != "Available")
                result.Message = $"Bản sao đang ở trạng thái \"{DisplayText.CopyStatus(copy.CopyStatus)}\".";
            else if (!copy.BookIsActive)
                result.Message = "Đầu sách đã ngừng phục vụ.";
            else
                result.CanLend = true;
            return result;
        }

        public Task<LoanListDTO> ListLoansAsync(string? keyword, string? status, int page)
        {
            if (!LoanStatusFilters.Contains(status)) status = null;
            if (page < 1) page = 1;
            return _repository.ListLoansAsync(keyword?.Trim(), status, page, PageSize);
        }

        public Task<LoanDetailDTO?> GetLoanAsync(int loanId)
        {
            if (loanId <= 0) return Task.FromResult<LoanDetailDTO?>(null);
            return _repository.GetLoanAsync(loanId);
        }

        /// <summary>Hủy phiếu lập nhầm (chỉ phiếu trong ngày, chưa trả cuốn nào). Bắt buộc nhập lý do.</summary>
        public Task CancelLoanAsync(int loanId, string? reason)
        {
            if (loanId <= 0)
                throw new BusinessRuleException("Phiếu mượn không hợp lệ.");

            reason = reason?.Trim();
            if (string.IsNullOrEmpty(reason))
                throw new BusinessRuleException("Vui lòng nhập lý do hủy phiếu.");
            if (reason.Length > MaxCancelReasonLength)
                throw new BusinessRuleException($"Lý do hủy không được vượt quá {MaxCancelReasonLength} ký tự.");

            return _repository.CancelLoanAsync(loanId, reason);
        }

        /// <summary>Các lý do khiến độc giả KHÔNG được mượn thêm (R2–R6). Danh sách rỗng = được mượn.</summary>
        private static List<string> CheckEligibility(MemberLoanInfoDTO m)
        {
            var blockers = new List<string>();

            if (m.MemberStatus != "Active")
                blockers.Add($"Thẻ độc giả đang ở trạng thái \"{DisplayText.MemberStatus(m.MemberStatus)}\".");
            if (m.ExpiredAt.HasValue && m.ExpiredAt.Value.Date < DateTime.Today)
                blockers.Add($"Thẻ độc giả đã hết hạn từ ngày {m.ExpiredAt.Value:dd/MM/yyyy}.");
            if (!m.TypeIsActive)
                blockers.Add($"Loại độc giả \"{m.TypeName}\" đã ngừng áp dụng.");
            if (m.OverdueCount > 0)
                blockers.Add($"Độc giả đang giữ {m.OverdueCount} cuốn quá hạn, cần trả trước khi mượn thêm.");
            if (m.RemainingSlots <= 0)
                blockers.Add($"Độc giả đã mượn đủ {m.MaxActiveLoans} cuốn theo quy định của loại thẻ.");

            return blockers;
        }

        /// <summary>Tách danh sách mã vạch (xuống dòng / dấu phẩy / chấm phẩy / tab), bỏ trống và bỏ trùng.</summary>
        private static List<string> ParseBarcodes(string? text) =>
            (text ?? "")
                .Split(new[] { '\r', '\n', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
    }
}
