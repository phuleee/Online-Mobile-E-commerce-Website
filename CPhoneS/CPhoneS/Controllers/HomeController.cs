using CPhoneS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CPhoneS.Controllers
{
    public class HomeController : Controller
    {
        private readonly CPhoneSContext _context;

        public HomeController(CPhoneSContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Lấy danh sách sản phẩm
            var sanPhams = await _context.SanPhams.ToListAsync();

            // Nhóm sản phẩm theo mã danh mục (MaDm)
            var sanPhamTheoDanhMuc = sanPhams
                .GroupBy(sp => sp.MaDm)
                .ToDictionary(g => g.Key ?? 0, g => g.ToList());

            // Trả về View với dictionary sản phẩm theo danh mục (MaDm)
            return View(sanPhamTheoDanhMuc);
        }
    }
}