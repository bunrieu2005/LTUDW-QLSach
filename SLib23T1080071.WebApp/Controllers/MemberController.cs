using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.DTOs;
using SLib23T1080001.Models.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SLib23T1080001.WebApp.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "admin")]
    public class MemberController : Controller
    {
        private readonly MemberService _memberService;
        private readonly MemberTypeService _memberTypeService;
        private readonly ILogger<MemberController> _logger;

        public MemberController(
            MemberService memberService,
            MemberTypeService memberTypeService,
            ILogger<MemberController> logger)
        {
            _memberService = memberService;
            _memberTypeService = memberTypeService;
            _logger = logger;
        }

        // Nạp danh sách loại độc giả cho Dropdown
        private async Task LoadMemberTypesAsync(int? selectedId = null)
        {
            var types = await _memberTypeService.ListAsync();
            ViewBag.MemberTypes = new SelectList(types.Where(t => t.IsActive), "MemberTypeId", "TypeName", selectedId);
        }

        // GET: Member (Hiển thị, Lọc theo loại, trạng thái, tìm kiếm tên, Phân trang)
        public async Task<IActionResult> Index(string? searchTerm, int? memberTypeId, bool? isActive, int page = 1)
        {
            try
            {
                int pageSize = 10;
                var (members, totalCount) = await _memberService.SearchAsync(searchTerm, memberTypeId, isActive, page, pageSize);

                await LoadMemberTypesAsync(memberTypeId);

                ViewBag.SearchTerm = searchTerm;
                ViewBag.MemberTypeId = memberTypeId;
                ViewBag.IsActive = isActive;
                ViewBag.CurrentPage = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalCount = totalCount;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                return View(members);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách độc giả.");
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                await LoadMemberTypesAsync();
                return View(Enumerable.Empty<MemberDTO>());
            }
        }

        // GET: Member/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung độc giả mới";
            await LoadMemberTypesAsync();

            var model = new MemberDTO()
            {
                MemberId = 0,
                RegisteredAt = DateTime.Today,
                ExpiredAt = DateTime.Today.AddYears(1),
                MemberStatus = "Active"
            };
            return View("Edit", model);
        }

        // GET: Member/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin độc giả";
                var model = await _memberService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                await LoadMemberTypesAsync(model.MemberTypeId);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lấy thông tin độc giả ID = {MemberId}", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin độc giả. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        // POST: Member/SaveData
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(MemberDTO data)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(data.MemberCode))
                ModelState.AddModelError(nameof(data.MemberCode), "Mã độc giả không được để trống");
            else if (await _memberService.IsCodeExistsAsync(data.MemberCode.Trim(), data.MemberId))
                ModelState.AddModelError(nameof(data.MemberCode), "Mã độc giả này đã tồn tại trong hệ thống");

            if (string.IsNullOrWhiteSpace(data.FullName))
                ModelState.AddModelError(nameof(data.FullName), "Họ và tên độc giả không được để trống");

            if (data.MemberTypeId <= 0)
                ModelState.AddModelError(nameof(data.MemberTypeId), "Vui lòng chọn phân loại độc giả");

            if (data.DateOfBirth.HasValue && data.DateOfBirth.Value > DateTime.Today)
                ModelState.AddModelError(nameof(data.DateOfBirth), "Ngày sinh phải trước ngày hôm nay");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.MemberId == 0 ? "Bổ sung độc giả mới" : "Cập nhật thông tin độc giả";
                await LoadMemberTypesAsync(data.MemberTypeId);
                return View("Edit", data);
            }

            // 2. Lưu dữ liệu xuống DB
            try
            {
                data.MemberCode = data.MemberCode.Trim();
                data.FullName = data.FullName.Trim();

                if (data.MemberId == 0)
                {
                    await _memberService.AddAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung độc giả mới thành công!";
                }
                else
                {
                    await _memberService.UpdateInfoAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thông tin độc giả thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu dữ liệu độc giả. MemberId = {MemberId}, MemberCode = {MemberCode}", data.MemberId, data.MemberCode);
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");
                ViewBag.Title = data.MemberId == 0 ? "Bổ sung độc giả mới" : "Cập nhật thông tin độc giả";
                await LoadMemberTypesAsync(data.MemberTypeId);
                return View("Edit", data);
            }
        }

        // POST: Member/ToggleStatus (Khóa / Mở khóa độc giả)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id, bool isActive)
        {
            try
            {
                await _memberService.SetActiveStatusAsync(id, isActive);
                TempData["SuccessMessage"] = isActive ? "Đã mở khóa tài khoản độc giả!" : "Đã khóa tài khoản độc giả!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi thay đổi trạng thái độc giả ID = {MemberId}", id);
                TempData["ErrorMessage"] = "Không thể cập nhật trạng thái độc giả. Vui lòng thử lại sau!";
            }
            return RedirectToAction("Index");
        }

        // POST: Member/ExtendCard (Gia hạn thẻ +1 năm)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExtendCard(int id)
        {
            try
            {
                await _memberService.ExtendCardAsync(id, 1);
                TempData["SuccessMessage"] = "Gia hạn thẻ độc giả thêm 1 năm thành công!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi gia hạn thẻ độc giả ID = {MemberId}", id);
                TempData["ErrorMessage"] = "Không thể gia hạn thẻ độc giả. Vui lòng thử lại sau!";
            }
            return RedirectToAction("Index");
        }

        // GET & POST: Member/Delete/5
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (HttpMethods.IsPost(Request.Method))
                {
                    await _memberService.DeleteAsync(id);
                    TempData["SuccessMessage"] = "Xóa độc giả thành công!";
                    return RedirectToAction("Index");
                }

                var model = await _memberService.GetAsync(id);
                if (model == null)
                {
                    return RedirectToAction("Index");
                }

                return View("Delete", model);
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi xóa độc giả ID = {MemberId}", id);
                TempData["ErrorMessage"] = "Không thể xóa độc giả này (dữ liệu có thể đang được sử dụng ở mục khác hoặc hệ thống đang bận).";
                return RedirectToAction("Index");
            }
        }
    }
}