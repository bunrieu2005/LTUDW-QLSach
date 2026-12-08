using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{
    public class EmployeeService
    {
        private readonly IEmployeeRepository _employeeRepository;

        public EmployeeService(IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public async Task<IEnumerable<Employee>> ListAsync()
        {
            return await _employeeRepository.ListAsync();
        }

        public async Task<(IEnumerable<Employee> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            bool? isWorking = null,
            int page = 1,
            int pageSize = 10)
        {
            return await _employeeRepository.SearchAsync(searchTerm, isWorking, page, pageSize);
        }

        public async Task<Employee?> GetAsync(int id)
        {
            return await _employeeRepository.GetAsync(id);
        }

        public async Task<bool> IsEmailExistsAsync(string email, int excludeEmployeeId = 0)
        {
            return await _employeeRepository.IsEmailExistsAsync(email, excludeEmployeeId);
        }

        public async Task<int> AddAsync(Employee entity)
        {
            return await _employeeRepository.AddAsync(entity);
        }

        public async Task<bool> UpdateAsync(Employee entity)
        {
            bool updated = await _employeeRepository.UpdateAsync(entity);
            // Nếu người dùng nhập mật khẩu mới lúc cập nhật thì đổi luôn mật khẩu
            if (updated && !string.IsNullOrWhiteSpace(entity.Password))
            {
                await _employeeRepository.UpdatePasswordAsync(entity.EmployeeId, entity.Password);
            }
            return updated;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (await _employeeRepository.InUsedAsync(id))
            {
                throw new InvalidOperationException("Nhân viên này đang có dữ liệu giao dịch trong hệ thống nên không thể xóa.");
            }
            return await _employeeRepository.DeleteAsync(id);
        }
    }
}