using CPhoneS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace CPhoneS.Controllers
{
    public class DanhMucController : Controller
    {
        private readonly CPhoneSContext _context;

        public DanhMucController(CPhoneSContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Details(int id)
        {
            // Lấy thông tin danh mục
            var danhMuc = await _context.DanhMucSps
                .FirstOrDefaultAsync(dm => dm.MaDm == id);
            if (danhMuc == null)
            {
                return NotFound();
            }

            // Lấy tất cả sản phẩm của danh mục
            var sanPhams = await _context.SanPhams
                .Where(sp => sp.MaDm == id && sp.TrangThai == true)
                .ToListAsync();

            // Gửi thông tin danh mục và sản phẩm vào View
            ViewBag.DanhMuc = danhMuc;
            return View(sanPhams);
        }
    }
}