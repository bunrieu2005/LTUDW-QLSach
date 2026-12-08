using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.Interfaces
{
    public interface IEmployeeRepository : ICommonRepository<Employee>
    {
        /// <summary>Tìm kiếm, lọc theo trạng thái làm việc và phân trang nhân viên.</summary>
        Task<(IEnumerable<Employee> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            bool? isWorking = null,
            int page = 1,
            int pageSize = 10);

        /// <summary>Kiểm tra trùng Email.</summary>
        Task<bool> IsEmailExistsAsync(string email, int excludeEmployeeId = 0);

        /// <summary>Cập nhật mật khẩu nhân viên.</summary>
        Task<bool> UpdatePasswordAsync(int id, string newPassword);
    }
}