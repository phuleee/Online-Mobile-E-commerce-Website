using CPhoneS.Models;
using CPhoneS.ViewModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System;
using CPhoneS.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using static CPhoneS.Models.OrderDetails;
using System.Data;
using System.Text;

namespace CPhoneS.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly string _connectionString;

        public CheckoutController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("CPhoneSConnect");
        }

        [HttpPost]
        public IActionResult Index(List<int> selectedProductIds)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["ThongBao"] = "Bạn cần đăng nhập để thanh toán.";
                return RedirectToAction("DangNhap", "Tk");
            }

            CheckoutViewModel model = new CheckoutViewModel();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Lấy thông tin người dùng
                var userCmd = new SqlCommand("SELECT Ten, SDT, DiaChi FROM tkmk WHERE Id = @Id", conn);
                userCmd.Parameters.AddWithValue("@Id", userId.Value);
                using (var reader = userCmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        model.TenNguoiDung = reader["Ten"].ToString();
                        model.SoDienThoai = reader["SDT"].ToString();
                        model.DiaChi = reader["DiaChi"].ToString();
                    }
                }

                // Lấy sản phẩm đã chọn từ giỏ hàng
                model.CartItems = new List<CartItem>();
                if (selectedProductIds != null && selectedProductIds.Count > 0)
                {
                    string idList = string.Join(",", selectedProductIds);
                    var cartCmd = new SqlCommand($@"
                SELECT gh.MaSP, gh.SoLuong, sp.TenSP, sp.GiaSP, sp.AnhSP 
                FROM GioHang gh 
                JOIN SanPham sp ON gh.MaSP = sp.MaSP 
                WHERE gh.UserId = @UserId AND gh.MaSP IN ({idList})", conn);

                    cartCmd.Parameters.AddWithValue("@UserId", userId.Value);
                    using (var reader = cartCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.CartItems.Add(new CartItem
                            {
                                Product = new SanPham
                                {
                                    MaSp = Convert.ToInt32(reader["MaSP"]),
                                    TenSp = reader["TenSP"].ToString(),
                                    GiaSp = Convert.ToInt32(reader["GiaSP"]),
                                    AnhSp = reader["AnhSP"].ToString()
                                },
                                Quantity = Convert.ToInt32(reader["SoLuong"])
                            });
                        }
                    }
                }
            }

            return View(model);
        }

        [HttpPost]
        public IActionResult PlaceOrder(string shippingAddress, string selectedProducts)
        {
            if (string.IsNullOrWhiteSpace(shippingAddress))
            {
                TempData["ThongBaoo"] = "Vui lòng nhập địa chỉ nhận hàng chi tiết.";
                return RedirectToAction("Index");
            }

            var userId = HttpContext.Session.GetInt32("UserId");
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItem>>("CartItems");

            if (userId == null || cartItems == null || cartItems.Count == 0)
            {
                TempData["ThongBaoo"] = "Giỏ hàng của bạn không có sản phẩm.";
                return RedirectToAction("Index", "Cart");
            }

            // Chuyển chuỗi selectedProducts thành danh sách các mã sản phẩm
            var selectedProductIds = selectedProducts.Split(',').Select(int.Parse).ToList();

            // Chỉ lấy các sản phẩm được chọn để thanh toán
            var selectedItems = cartItems.Where(ci => selectedProductIds.Contains(ci.Product.MaSp)).ToList();

            if (selectedItems.Count == 0)
            {
                TempData["ThongBaoo"] = "Vui lòng chọn ít nhất một sản phẩm để thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            var productList = new StringBuilder();
            decimal totalPrice = 0;

            foreach (var item in selectedItems)
            {
                productList.Append($"{item.Product.TenSp} (x{item.Quantity} - {item.TotalPrice:N0}đ); ");
                totalPrice += item.TotalPrice;
            }

            // Insert OrderDetails vào database
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                var command = new SqlCommand("INSERT INTO OrderDetails (UserId, UserName, UserPhone, ShippingAddress, ProductList, TotalPrice, OrderDate, Status) " +
                                             "VALUES (@UserId, @UserName, @UserPhone, @ShippingAddress, @ProductList, @TotalPrice, @OrderDate, @Status)", connection);

                command.Parameters.AddWithValue("@UserId", userId.Value);
                command.Parameters.AddWithValue("@UserName", HttpContext.Session.GetString("TenNguoiDung"));
                command.Parameters.AddWithValue("@UserPhone", HttpContext.Session.GetString("UserPhone"));
                command.Parameters.AddWithValue("@ShippingAddress", shippingAddress);
                command.Parameters.AddWithValue("@ProductList", productList.ToString().Trim());
                command.Parameters.AddWithValue("@TotalPrice", totalPrice);
                command.Parameters.AddWithValue("@OrderDate", DateTime.Now);
                command.Parameters.AddWithValue("@Status", "Chờ xử lý");

                command.ExecuteNonQuery();

                // Xóa những sản phẩm đã đặt khỏi giỏ hàng
                foreach (var item in selectedItems)
                {
                    var deleteCmd = new SqlCommand("DELETE FROM GioHang WHERE UserId = @UserId AND MaSp = @MaSp", connection);
                    deleteCmd.Parameters.AddWithValue("@UserId", userId.Value);
                    deleteCmd.Parameters.AddWithValue("@MaSp", item.Product.MaSp);
                    deleteCmd.ExecuteNonQuery();
                }
            }

            // Cập nhật lại giỏ hàng trong session sau khi xóa các sản phẩm đã thanh toán
            var remainingItems = cartItems.Where(ci => !selectedProductIds.Contains(ci.Product.MaSp)).ToList();
            HttpContext.Session.SetObjectAsJson("CartItems", remainingItems);
            HttpContext.Session.SetInt32("CartCount", remainingItems.Count);

            TempData["ThongBao"] = "Đơn hàng của bạn đã được đặt thành công!";
            return RedirectToAction("Index", "Home");
        }
    }
}
