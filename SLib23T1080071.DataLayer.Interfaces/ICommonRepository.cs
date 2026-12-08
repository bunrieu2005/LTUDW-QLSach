using System.Collections.Generic;
using System.Threading.Tasks;

namespace SLib23T1080001.DataLayer.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu dùng chung
    /// cho một loại Entity.
    /// </summary>
    /// <typeparam name="T">Kiểu Entity cần thao tác.</typeparam>
    public interface ICommonRepository<T> where T : class
    {
        /// <summary>
        /// Lấy danh sách toàn bộ bản ghi.
        /// </summary>
        Task<IEnumerable<T>> ListAsync();

        /// <summary>
        /// Lấy một bản ghi theo mã định danh.
        /// </summary>
        /// <param name="id">Mã định danh của bản ghi.</param>
        /// <returns>
        /// Bản ghi nếu tìm thấy; null nếu không tồn tại.
        /// </returns>
        Task<T?> GetAsync(int id);

        /// <summary>
        /// Thêm một bản ghi mới vào cơ sở dữ liệu.
        /// </summary>
        /// <param name="entity">Đối tượng chứa dữ liệu cần thêm.</param>
        /// <returns>Mã định danh của bản ghi vừa thêm.</returns>
        Task<int> AddAsync(T entity);

        /// <summary>
        /// Cập nhật một bản ghi đã tồn tại.
        /// </summary>
        /// <param name="entity">Đối tượng chứa dữ liệu cập nhật.</param>
        /// <returns>
        /// True nếu cập nhật thành công; ngược lại là false.
        Task<bool> UpdateAsync(T entity);

        /// <summary>
        /// Xóa một bản ghi theo mã định danh.
        /// </summary>
        /// <param name="id">Mã định danh của bản ghi cần xóa.</param>
        /// <returns>
        /// True nếu xóa thành công; ngược lại là false.
        /// </returns>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Kiểm tra bản ghi có được dữ liệu khác tham chiếu hay không.
        /// </summary>
        /// <param name="id">Mã định danh của bản ghi cần kiểm tra.</param>
        /// <returns>
        /// True nếu đang được tham chiếu; ngược lại là false.
        /// </returns>
        Task<bool> InUsedAsync(int id);
    }
}