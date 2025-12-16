using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CPhoneS.Models;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace CPhoneS.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AdminOrderController : Controller
    {
        private readonly CPhoneSContext _context;

        public AdminOrderController(CPhoneSContext context)
        {
            _context = context;
        }

        // GET: Admin/AdminOrder
        public async Task<IActionResult> Index()
        {
            var orders = await _context.OrderDetails.ToListAsync();
            return View(orders);
        }
        // Phương thức Index với lọc theo ngày
        [HttpGet]
        public IActionResult Index(DateTime? filterDate)
        {
            var orders = _context.OrderDetails.AsQueryable();

            // Nếu có ngày lọc, áp dụng bộ lọc theo ngày
            if (filterDate.HasValue)
            {
                orders = orders.Where(o => o.OrderDate.Date == filterDate.Value.Date);
            }

            var orderList = orders.ToList();

            // Tính tổng tiền
            ViewBag.TotalAmount = orderList.Sum(x => x.TotalPrice);

            return View(orderList);
        }


        // GET: Admin/AdminOrder/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.OrderDetails.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }
            return View(order);
        }

        // POST: Admin/AdminOrder/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("OrderDetailId,UserId,UserName,UserPhone,ShippingAddress,ProductId,ProductName,Quantity,UnitPrice,TotalPrice,OrderDate,Status")] OrderDetails order)
        {
            if (id != order.OrderDetailId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(order);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OrderExists(order.OrderDetailId))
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
            return View(order);
        }

        // GET: Admin/AdminOrder/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.OrderDetails
                .FirstOrDefaultAsync(m => m.OrderDetailId == id);
            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: Admin/AdminOrder/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var order = await _context.OrderDetails.FindAsync(id);
            if (order != null)
            {
                _context.OrderDetails.Remove(order);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool OrderExists(int id)
        {
            return _context.OrderDetails.Any(e => e.OrderDetailId == id);
        }

        [HttpPost]
        public IActionResult UpdateStatus(int id, string status)
        {
            var order = _context.OrderDetails.FirstOrDefault(o => o.OrderDetailId == id);
            if (order == null)
                return NotFound();

            order.Status = status;
            _context.SaveChanges();

            // Trở về lại trang Index sau khi cập nhật thành công
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var order = await _context.OrderDetails.FirstOrDefaultAsync(o => o.OrderDetailId == id);
            if (order == null)
                return NotFound();

            return View(order);
        }


    }
}