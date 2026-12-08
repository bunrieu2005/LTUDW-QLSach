using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize]
    public class MemberTypeController : Controller
    {
        private readonly MemberTypeService _memberTypeService;
        private readonly ILogger<MemberTypeController> _logger;

        public MemberTypeController(MemberTypeService memberTypeService, ILogger<MemberTypeController> logger)
        {
            _memberTypeService = memberTypeService;
            _logger = logger;
        }

        // GET: MemberType
        public async Task<IActionResult> Index(string? searchTerm)
        {
            try
            {
                var memberTypes = await _memberTypeService.ListAsync();

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();
                    memberTypes = memberTypes.Where(m =>
                        !string.IsNullOrEmpty(m.TypeName) && m.TypeName.ToLower().Contains(searchTerm)
                    );
                }

                return View(memberTypes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách phân loại độc giả. Từ khóa tìm kiếm: {SearchTerm}", searchTerm);
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return View(Enumerable.Empty<MemberType>());
            }
        }

        // GET: MemberType/Create
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung phân loại độc giả mới";
            var model = new MemberType()
            {
                MemberTypeId = 0,
                MaxActiveLoans = 3,
                LoanPeriodDays = 14,
                MaxRenewals = 0,
                IsActive = true
            };
            return View("Edit", model);
        }

        // GET: MemberType/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin phân loại độc giả";
                var model = await _memberTypeService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lấy thông tin phân loại độc giả có ID = {MemberTypeId} để chỉnh sửa.", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin phân loại độc giả. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        // POST: MemberType/SaveData
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(MemberType data)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(data.TypeName))
                ModelState.AddModelError(nameof(data.TypeName), "Tên phân loại độc giả không được để trống");

            if (data.MaxActiveLoans <= 0)
                ModelState.AddModelError(nameof(data.MaxActiveLoans), "Số sách mượn tối đa phải lớn hơn 0");

            if (data.LoanPeriodDays <= 0)
                ModelState.AddModelError(nameof(data.LoanPeriodDays), "Thời hạn mượn (số ngày) phải lớn hơn 0");

            if (data.MaxRenewals < 0)
                ModelState.AddModelError(nameof(data.MaxRenewals), "Số lần gia hạn tối đa không được âm");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.MemberTypeId == 0 ? "Bổ sung phân loại độc giả mới" : "Cập nhật thông tin phân loại độc giả";
                return View("Edit", data);
            }

            // 2. Lưu dữ liệu xuống DB
            try
            {
                if (data.MemberTypeId == 0)
                {
                    await _memberTypeService.AddAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung phân loại độc giả mới thành công!";
                }
                else
                {
                    await _memberTypeService.UpdateAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thông tin phân loại độc giả thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu dữ liệu phân loại độc giả. MemberTypeId = {MemberTypeId}, TypeName = {TypeName}", data.MemberTypeId, data.TypeName);
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");
                ViewBag.Title = data.MemberTypeId == 0 ? "Bổ sung phân loại độc giả mới" : "Cập nhật thông tin phân loại độc giả";
                return View("Edit", data);
            }
        }

        // GET & POST: MemberType/Delete/5
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (HttpMethods.IsPost(Request.Method))
                {
                    await _memberTypeService.DeleteAsync(id);
                    TempData["SuccessMessage"] = "Xóa phân loại độc giả thành công!";
                    return RedirectToAction("Index");
                }

                var model = await _memberTypeService.GetAsync(id);
                if (model == null)
                {
                    return RedirectToAction("Index");
                }

                return View("Delete", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi xóa phân loại độc giả có ID = {MemberTypeId}", id);
                TempData["ErrorMessage"] = "Không thể xóa phân loại độc giả này (dữ liệu có thể đang được sử dụng ở mục khác hoặc hệ thống đang bận).";
                return RedirectToAction("Index");
            }
        }
    }
}