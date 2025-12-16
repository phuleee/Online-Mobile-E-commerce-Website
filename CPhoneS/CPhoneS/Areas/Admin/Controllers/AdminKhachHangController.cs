using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CPhoneS.Models;

namespace CPhoneS.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AdminKhachHangController : Controller
    {
        private readonly CPhoneSContext _context;

        public AdminKhachHangController(CPhoneSContext context)
        {
            _context = context;
        }

        // GET: Admin/AdminKhachHang
        public async Task<IActionResult> Index()
        {
            var CPhoneSContext = _context.Tkmk; // Truy vấn bảng tkmk (Khách hàng)
            return View(await CPhoneSContext.ToListAsync());
        }

        // GET: Admin/AdminKhachHang/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tkMk = await _context.Tkmk
                .FirstOrDefaultAsync(m => m.Id == id);
            if (tkMk == null)
            {
                return NotFound();
            }

            return View(tkMk);
        }

        // GET: Admin/AdminKhachHang/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/AdminKhachHang/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Ten,TaiKhoan,MatKhau,Sdt,DiaChi,Role")] Tkmk tkmk)
        {
            if (ModelState.IsValid)
            {
                _context.Add(tkmk);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(tkmk);
        }

        // GET: Admin/AdminKhachHang/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tkMk = await _context.Tkmk.FindAsync(id);
            if (tkMk == null)
            {
                return NotFound();
            }
            return View(tkMk);
        }

        // POST: Admin/AdminKhachHang/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ten,TaiKhoan,MatKhau,Sdt,DiaChi,Role")] Tkmk tkmk)
        {
            if (id != tkmk.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tkmk);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TkmkExists(tkmk.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(tkmk);
        }

        // GET: Admin/AdminKhachHang/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tkMk = await _context.Tkmk
                .FirstOrDefaultAsync(m => m.Id == id);
            if (tkMk == null)
            {
                return NotFound();
            }

            return View(tkMk);
        }

        // POST: Admin/AdminKhachHang/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var tkMk = await _context.Tkmk.FindAsync(id);
            _context.Tkmk.Remove(tkMk);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TkmkExists(int id)
        {
            return _context.Tkmk.Any(e => e.Id == id);
        }
    }
}