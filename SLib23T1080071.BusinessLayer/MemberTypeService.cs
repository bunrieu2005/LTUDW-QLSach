using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{
    public class MemberTypeService
    {
        private readonly IMemberTypeRepository _memberTypeRepository;

        public MemberTypeService(IMemberTypeRepository memberTypeRepository)
        {
            _memberTypeRepository = memberTypeRepository
                ?? throw new Exception("MemberTypeRepository không được để trống.");
        }

        public async Task<IEnumerable<MemberType>> ListAsync()
        {
            return await _memberTypeRepository.ListAsync();
        }

        public async Task<MemberType> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã loại độc giả không hợp lệ.");

            var memberType = await _memberTypeRepository.GetAsync(id);
            if (memberType == null)
                throw new Exception("Không tìm thấy loại độc giả.");

            return memberType;
        }

        public async Task<int> AddAsync(MemberType memberType)
        {
            ValidateMemberType(memberType);

            memberType.TypeName = memberType.TypeName.Trim();

            return await _memberTypeRepository.AddAsync(memberType);
        }

        public async Task<bool> UpdateAsync(MemberType memberType)
        {
            ValidateMemberType(memberType);

            if (memberType.MemberTypeId <= 0)
                throw new Exception("Mã loại độc giả không hợp lệ.");

            memberType.TypeName = memberType.TypeName.Trim();

            var existingMemberType = await _memberTypeRepository.GetAsync(memberType.MemberTypeId);
            if (existingMemberType == null)
                throw new Exception("Không tìm thấy loại độc giả cần cập nhật.");

            bool result = await _memberTypeRepository.UpdateAsync(memberType);
            if (!result)
                throw new Exception("Cập nhật loại độc giả thất bại.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã loại độc giả không hợp lệ.");

            var memberType = await _memberTypeRepository.GetAsync(id);
            if (memberType == null)
                throw new Exception("Không tìm thấy loại độc giả cần xóa.");

            bool inUsed = await _memberTypeRepository.InUsedAsync(id);
            if (inUsed)
                throw new Exception("Không thể xóa loại độc giả vì đang có độc giả thuộc loại này.");

            bool result = await _memberTypeRepository.DeleteAsync(id);
            if (!result)
                throw new Exception("Xóa loại độc giả thất bại.");

            return true;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã loại độc giả không hợp lệ.");

            var memberType = await _memberTypeRepository.GetAsync(id);
            if (memberType == null)
                throw new Exception("Không tìm thấy loại độc giả.");

            return await _memberTypeRepository.InUsedAsync(id);
        }

        private static void ValidateMemberType(MemberType memberType)
        {
            if (memberType == null)
                throw new Exception("Thông tin loại độc giả không được để trống.");

            if (string.IsNullOrWhiteSpace(memberType.TypeName))
                throw new Exception("Tên loại độc giả không được để trống.");

            if (memberType.TypeName.Trim().Length > 100)
                throw new Exception("Tên loại độc giả không được vượt quá 100 ký tự.");

            if (memberType.MaxActiveLoans < 0)
                throw new Exception("Số lượng sách mượn tối đa không được âm.");

            if (memberType.LoanPeriodDays <= 0)
                throw new Exception("Thời hạn mượn sách phải lớn hơn 0 ngày.");

            if (memberType.MaxRenewals < 0)
                throw new Exception("Số lần gia hạn tối đa không được âm.");
        }
    }
}