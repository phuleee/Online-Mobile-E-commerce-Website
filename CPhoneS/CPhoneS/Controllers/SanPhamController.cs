using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CPhoneS.Models;

namespace CPhoneS.Controllers
{
    public class SanPhamController : Controller
    {
        private readonly CPhoneSContext _context;

        public SanPhamController(CPhoneSContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index()
        {
            var CPhoneSContext = _context.SanPhams.Include(s => s.MaDmNavigation);
            return View(await CPhoneSContext.ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var sanPham = await _context.SanPhams
                .Include(s => s.MaDmNavigation)
                .FirstOrDefaultAsync(m => m.MaSp == id);
            if (sanPham == null)
            {
                return NotFound();
            }

            return View(sanPham);
        }

        [HttpGet]
        public async Task<IActionResult> SearchSuggestions(string term)
        {
            if (string.IsNullOrEmpty(term))
            {
                return Json(new List<string>());
            }

            var suggestions = await _context.SanPhams
                .Where(p => p.TenSp.Contains(term))  // Tìm kiếm sản phẩm có tên chứa 'term'
                .Select(p => p.TenSp)                // Chỉ lấy tên sản phẩm
                .Take(5)                             // Giới hạn kết quả (ví dụ: lấy 5 kết quả đầu)
                .ToListAsync();

            return Json(suggestions);  // Trả về danh sách gợi ý dưới dạng JSON

        }
        [HttpGet]
        public async Task<IActionResult> Search(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
            {
                return View(new List<SanPham>());
            }

            var ketqua = await _context.SanPhams
                .Where(p => p.TenSp.Contains(keyword))
                .ToListAsync();

            return View(ketqua);

        }
    }
}
