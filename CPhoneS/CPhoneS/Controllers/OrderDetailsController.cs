using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using CPhoneS.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace CPhoneS.Controllers
{
    public class OrderDetailsController : Controller
    {
        private readonly CPhoneSContext _context;

        public OrderDetailsController(CPhoneSContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                return RedirectToAction("DangNhap", "Tk", new { returnUrl = "/OrderDetails/Index" });
            }

            var userOrders = _context.OrderDetails
                .Where(o => o.UserId == userId.Value)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(userOrders);
        }
        [HttpPost]
        public IActionResult CancelOrder(int id)
        {
            var order = _context.OrderDetails.FirstOrDefault(o => o.OrderDetailId == id);
            if (order == null)
                return NotFound();

            if (order.Status == "Chờ xử lý")
            {
                order.Status = "Đã huỷ";
                _context.SaveChanges();
            }

            // Quay lại trang chi tiết đơn hàng hiện tại
            return RedirectToAction("Index");
        }


    }
}
