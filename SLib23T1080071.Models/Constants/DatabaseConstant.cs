namespace SLib23T1080001.Models.Constants
{
    /// <summary>
    /// Tập trung khai báo các giá trị hằng được quy định hoặc sử dụng trong
    /// cơ sở dữ liệu LibraryManagementDB, bao gồm các giá trị thuộc CHECK
    /// constraint và các giá trị mặc định quan trọng.
    /// Tên hằng tuân theo quy tắc TENBANG_TENCOT_GIATRI.
    /// </summary>
    public static class DatabaseConstant
    {
        /// <summary>
        /// Chứa các giá trị hợp lệ cho cột CopyCondition của bảng BookCopies
        /// và cột ReturnCondition của bảng LoanItems.
        /// </summary>
        public static class BookCondition
        {
            /// <summary>Bản sao sách còn mới.</summary>
            public const string BOOKCOPIES_COPYCONDITION_NEW = "New";

            /// <summary>Bản sao sách ở tình trạng tốt.</summary>
            public const string BOOKCOPIES_COPYCONDITION_GOOD = "Good";

            /// <summary>Bản sao sách ở tình trạng chấp nhận được, có dấu hiệu đã qua sử dụng.</summary>
            public const string BOOKCOPIES_COPYCONDITION_FAIR = "Fair";

            /// <summary>Bản sao sách bị hư hỏng.</summary>
            public const string BOOKCOPIES_COPYCONDITION_DAMAGED = "Damaged";

            /// <summary>Sách được trả trong tình trạng mới.</summary>
            public const string LOANITEMS_RETURNCONDITION_NEW = "New";

            /// <summary>Sách được trả trong tình trạng tốt.</summary>
            public const string LOANITEMS_RETURNCONDITION_GOOD = "Good";

            /// <summary>Sách được trả trong tình trạng chấp nhận được.</summary>
            public const string LOANITEMS_RETURNCONDITION_FAIR = "Fair";

            /// <summary>Sách được trả trong tình trạng hư hỏng.</summary>
            public const string LOANITEMS_RETURNCONDITION_DAMAGED = "Damaged";
        }

        /// <summary>
        /// Chứa các giá trị trạng thái hợp lệ của bản sao sách trong bảng BookCopies.
        /// </summary>
        public static class BookCopyStatus
        {
            /// <summary>Bản sao sách hiện có sẵn để cho mượn.</summary>
            public const string BOOKCOPIES_COPYSTATUS_AVAILABLE = "Available";

            /// <summary>Bản sao sách hiện đang được mượn.</summary>
            public const string BOOKCOPIES_COPYSTATUS_ONLOAN = "OnLoan";

            /// <summary>Bản sao sách đang được giữ chỗ.</summary>
            public const string BOOKCOPIES_COPYSTATUS_RESERVED = "Reserved";

            /// <summary>Bản sao sách được ghi nhận là đã mất.</summary>
            public const string BOOKCOPIES_COPYSTATUS_LOST = "Lost";

            /// <summary>Bản sao sách đã bị loại khỏi lưu thông.</summary>
            public const string BOOKCOPIES_COPYSTATUS_WITHDRAWN = "Withdrawn";

            /// <summary>Trạng thái mặc định của bản sao sách khi tạo mới.</summary>
            public const string BOOKCOPIES_COPYSTATUS_DEFAULT = BOOKCOPIES_COPYSTATUS_AVAILABLE;
        }

        /// <summary>
        /// Chứa các giá trị giới tính hợp lệ cho cột Gender của bảng Members.
        /// </summary>
        public static class MemberGender
        {
            /// <summary>Giới tính nam.</summary>
            public const string MEMBERS_GENDER_MALE = "Male";

            /// <summary>Giới tính nữ.</summary>
            public const string MEMBERS_GENDER_FEMALE = "Female";

            /// <summary>Giới tính khác.</summary>
            public const string MEMBERS_GENDER_OTHER = "Other";
        }

        /// <summary>
        /// Chứa các trạng thái hợp lệ của độc giả trong bảng Members.
        /// </summary>
        public static class MemberStatus
        {
            /// <summary>Độc giả đang hoạt động và có thể sử dụng dịch vụ theo quy định.</summary>
            public const string MEMBERS_MEMBERSTATUS_ACTIVE = "Active";

            /// <summary>Độc giả đang bị tạm đình chỉ quyền sử dụng dịch vụ.</summary>
            public const string MEMBERS_MEMBERSTATUS_SUSPENDED = "Suspended";

            /// <summary>Thẻ độc giả đã hết hạn.</summary>
            public const string MEMBERS_MEMBERSTATUS_EXPIRED = "Expired";

            /// <summary>Hồ sơ độc giả đã đóng.</summary>
            public const string MEMBERS_MEMBERSTATUS_CLOSED = "Closed";

            /// <summary>Trạng thái mặc định của độc giả khi tạo mới.</summary>
            public const string MEMBERS_MEMBERSTATUS_DEFAULT = MEMBERS_MEMBERSTATUS_ACTIVE;
        }

        /// <summary>
        /// Chứa các trạng thái hợp lệ của phiếu mượn trong bảng Loans.
        /// </summary>
        public static class LoanStatus
        {
            /// <summary>Phiếu mượn đang được xử lý hoặc còn sách chưa trả.</summary>
            public const string LOANS_LOANSTATUS_ACTIVE = "Active";

            /// <summary>Phiếu mượn đã hoàn tất.</summary>
            public const string LOANS_LOANSTATUS_COMPLETED = "Completed";

            /// <summary>Phiếu mượn đã bị hủy.</summary>
            public const string LOANS_LOANSTATUS_CANCELLED = "Cancelled";

            /// <summary>Trạng thái mặc định của phiếu mượn khi tạo mới.</summary>
            public const string LOANS_LOANSTATUS_DEFAULT = LOANS_LOANSTATUS_ACTIVE;
        }

        /// <summary>
        /// Chứa các trạng thái hợp lệ của chi tiết mượn sách trong bảng LoanItems.
        /// </summary>
        public static class LoanItemStatus
        {
            /// <summary>Bản sao sách đã được mượn và chưa được trả.</summary>
            public const string LOANITEMS_ITEMSTATUS_BORROWED = "Borrowed";

            /// <summary>Bản sao sách đã được trả lại thư viện.</summary>
            public const string LOANITEMS_ITEMSTATUS_RETURNED = "Returned";

            /// <summary>Bản sao sách được ghi nhận là đã mất trong quá trình mượn.</summary>
            public const string LOANITEMS_ITEMSTATUS_LOST = "Lost";

            /// <summary>Trạng thái mặc định của chi tiết mượn sách khi tạo mới.</summary>
            public const string LOANITEMS_ITEMSTATUS_DEFAULT = LOANITEMS_ITEMSTATUS_BORROWED;
        }

        /// <summary>
        /// Chứa các giá trị mặc định được khai báo trực tiếp trong cơ sở dữ liệu.
        /// Các hằng số số học này giúp mã ứng dụng sử dụng cùng giá trị với CSDL.
        /// </summary>
        
    }
}
