using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.DTOs;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{
    public class MemberService
    {
        private readonly IMemberRepository _memberRepository;

        public MemberService(IMemberRepository memberRepository)
        {
            _memberRepository = memberRepository;
        }

        public async Task<(IEnumerable<MemberDTO> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            int? memberTypeId = null,
            bool? isActive = null,
            int page = 1,
            int pageSize = 10)
        {
            return await _memberRepository.SearchAsync(searchTerm, memberTypeId, isActive, page, pageSize);
        }

        public async Task<MemberDTO?> GetAsync(int id)
        {
            return await _memberRepository.GetAsync(id);
        }

        public async Task<bool> IsCodeExistsAsync(string memberCode, int excludeMemberId = 0)
        {
            return await _memberRepository.IsCodeExistsAsync(memberCode, excludeMemberId);
        }

        public async Task<int> AddAsync(Member entity)
        {
            entity.RegisteredAt = DateTime.Now;
            // Ngày hết hạn mặc định tính từ ngày hiện tại + 1 năm
            entity.ExpiredAt = DateTime.Today.AddYears(1);
            entity.MemberStatus = "Active";
            return await _memberRepository.AddAsync(entity);
        }

        public async Task<bool> UpdateInfoAsync(Member entity)
        {
            return await _memberRepository.UpdateInfoAsync(entity);
        }

        /// <summary>Đảo trạng thái khóa/mở khóa (bool isActive).</summary>
        public async Task<bool> SetActiveStatusAsync(int id, bool isActive)
        {
            string status = isActive ? "Active" : "Suspended";
            return await _memberRepository.UpdateStatusAsync(id, status);
        }

        /// <summary>Gia hạn thẻ thêm số năm (mặc định +1 năm tính từ ngày hết hạn hiện tại hoặc hôm nay nếu đã quá hạn).</summary>
        public async Task<bool> ExtendCardAsync(int id, int yearsToAdd = 1)
        {
            var member = await _memberRepository.GetAsync(id);
            if (member == null) return false;

            DateTime baseDate = (member.ExpiredAt.HasValue && member.ExpiredAt.Value.Date > DateTime.Today)
                ? member.ExpiredAt.Value.Date
                : DateTime.Today;

            DateTime newExpiredAt = baseDate.AddYears(yearsToAdd);
            return await _memberRepository.ExtendExpirationAsync(id, newExpiredAt);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (await _memberRepository.InUsedAsync(id))
            {
                throw new InvalidOperationException("Độc giả này đang có lịch sử mượn/trả sách nên không thể xóa.");
            }
            return await _memberRepository.DeleteAsync(id);
        }
    }
}