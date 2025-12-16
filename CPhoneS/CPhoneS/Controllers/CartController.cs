using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Http;
using CPhoneS.Models;
using System.Collections.Generic;
using System;
using CPhoneS.Extensions;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace CPhoneS.Controllers
{
    public class CartController : Controller
    {
        private readonly string _connectionString = "Server=localhost,1433;Database=CPhoneS;User Id=sa;Password=12345";

        // Phương thức mở rộng để lấy sản phẩm từ cơ sở dữ liệu
        private SanPham GetProductFromDatabase(int maSP)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT MaSP, TenSP, GiaSP, AnhSP FROM SanPham WHERE MaSP = @MaSP", conn);
                cmd.Parameters.AddWithValue("@MaSP", maSP);
                var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    return new SanPham
                    {
                        MaSp = (int)reader["MaSP"],
                        TenSp = reader["TenSP"].ToString(),
                        GiaSp = (int)reader["GiaSP"],
                        AnhSp = reader["AnhSP"].ToString()
                    };
                }
            }
            return null; // Nếu không tìm thấy sản phẩm
        }

        // Lấy giỏ hàng của người dùng
        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                TempData["ThongBao"] = "Bạn cần đăng nhập để xem giỏ hàng.";
                return RedirectToAction("DangNhap", "Tk");
            }

            // Lấy giỏ hàng từ session
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItem>>("CartItems") ?? new List<CartItem>();

            // Cập nhật giỏ hàng trong cơ sở dữ liệu nếu cần thiết
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT gh.MaSP, gh.SoLuong, sp.TenSP, sp.GiaSP, sp.AnhSP FROM GioHang gh JOIN SanPham sp ON gh.MaSP = sp.MaSP WHERE gh.UserId = @UserId", conn);
                cmd.Parameters.AddWithValue("@UserId", userId.Value);

                using (var reader = cmd.ExecuteReader())
                {
                    cartItems.Clear();  // Xóa dữ liệu cũ trong giỏ hàng

                    while (reader.Read())
                    {
                        var cartItem = new CartItem
                        {
                            Product = new SanPham
                            {
                                MaSp = Convert.ToInt32(reader["MaSP"]),
                                TenSp = reader["TenSP"].ToString(),
                                GiaSp = Convert.ToInt32(reader["GiaSP"]),
                                AnhSp = reader["AnhSP"].ToString()
                            },
                            Quantity = Convert.ToInt32(reader["SoLuong"])
                        };

                        cartItems.Add(cartItem);
                    }
                }
            }

            // Lưu lại giỏ hàng trong session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            return View(cartItems);
        }

        // Thêm sản phẩm vào giỏ hàng
        [HttpPost]
        public IActionResult AddToCart(int maSP, int quantity)
        {
            // Hiển thị thông báo khi vào hàm AddToCart
            TempData["ThongBao"] = $"Đã vào hàm AddToCart với MaSP = {maSP}, Quantity = {quantity}";

            // Lấy userId từ session
            var userId = HttpContext.Session.GetInt32("UserId");

            // Kiểm tra nếu người dùng chưa đăng nhập
            if (userId == null)
            {
                TempData["ThongBao"] = "Bạn cần đăng nhập để thêm sản phẩm vào giỏ hàng.";
                return RedirectToAction("DangNhap", "Tk");
            }

            // Sử dụng phương thức GetProductFromDatabase để lấy sản phẩm từ DB
            SanPham product = GetProductFromDatabase(maSP);

            // Kiểm tra nếu sản phẩm không tồn tại
            if (product == null)
            {
                TempData["ThongBao"] = "Sản phẩm không tồn tại!";
                return RedirectToAction("Index", "Home");
            }

            // Kết nối đến database để xử lý giỏ hàng
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Kiểm tra xem sản phẩm đã có trong giỏ hàng chưa
                var checkCmd = new SqlCommand("SELECT COUNT(*) FROM GioHang WHERE UserId = @UserId AND MaSP = @MaSP", conn);
                checkCmd.Parameters.AddWithValue("@UserId", userId.Value);
                checkCmd.Parameters.AddWithValue("@MaSP", maSP);
                int count = (int)checkCmd.ExecuteScalar();

                // Nếu sản phẩm đã có trong giỏ, cập nhật số lượng
                if (count > 0)
                {
                    var updateCmd = new SqlCommand("UPDATE GioHang SET SoLuong = SoLuong + @Quantity WHERE UserId = @UserId AND MaSP = @MaSP", conn);
                    updateCmd.Parameters.AddWithValue("@Quantity", quantity);
                    updateCmd.Parameters.AddWithValue("@UserId", userId.Value);
                    updateCmd.Parameters.AddWithValue("@MaSP", maSP);
                    updateCmd.ExecuteNonQuery();
                }
                else
                {
                    // Nếu chưa có sản phẩm trong giỏ, thêm mới
                    var insertCmd = new SqlCommand("INSERT INTO GioHang (UserId, MaSP, SoLuong) VALUES (@UserId, @MaSP, @Quantity)", conn);
                    insertCmd.Parameters.AddWithValue("@UserId", userId.Value);
                    insertCmd.Parameters.AddWithValue("@MaSP", maSP);
                    insertCmd.Parameters.AddWithValue("@Quantity", quantity);
                    insertCmd.ExecuteNonQuery();
                }

                // Tải lại giỏ hàng từ DB và lưu vào session
                List<CartItem> cart = new List<CartItem>();
                var cartCmd = new SqlCommand("SELECT gh.MaSP, gh.SoLuong, sp.TenSP, sp.GiaSP, sp.AnhSP FROM GioHang gh JOIN SanPham sp ON gh.MaSP = sp.MaSP WHERE gh.UserId = @UserId", conn);
                cartCmd.Parameters.AddWithValue("@UserId", userId.Value);
                using (var reader = cartCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        cart.Add(new CartItem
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

                // Lưu giỏ hàng vào session
                HttpContext.Session.SetObjectAsJson("Cart", cart);
                HttpContext.Session.SetInt32("CartCount", cart.Sum(item => item.Quantity));
            }

            // Thông báo sản phẩm đã được thêm vào giỏ hàng
            TempData["ThongBao"] = "Sản phẩm đã được thêm vào giỏ hàng.";
            return RedirectToAction("Index", "Home");
        }


        // Xóa sản phẩm khỏi giỏ hàng

        public IActionResult RemoveFromCart(int productId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["ThongBao"] = "Bạn cần đăng nhập để thực hiện thao tác này.";
                return RedirectToAction("DangNhap", "Tk");
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                // Xóa sản phẩm khỏi bảng GioHang
                var cmd = new SqlCommand("DELETE FROM GioHang WHERE UserId = @UserId AND MaSP = @MaSP", conn);
                cmd.Parameters.AddWithValue("@UserId", userId.Value);
                cmd.Parameters.AddWithValue("@MaSP", productId);
                cmd.ExecuteNonQuery();
            }

            // Trở lại trang sửa giỏ hàng
            return RedirectToAction("EditCart");
        }

        [HttpPost]
        public IActionResult UpdateCart(List<CartItem> updatedCart)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                TempData["ThongBao"] = "Bạn cần đăng nhập để thực hiện thao tác này.";
                return RedirectToAction("DangNhap", "Tk");
            }

            // Cập nhật giỏ hàng trong cơ sở dữ liệu
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();

                foreach (var item in updatedCart)
                {
                    var cmd = new SqlCommand("UPDATE GioHang SET SoLuong = @SoLuong WHERE UserId = @UserId AND MaSP = @MaSP", conn);
                    cmd.Parameters.AddWithValue("@SoLuong", item.Quantity);
                    cmd.Parameters.AddWithValue("@UserId", userId.Value);
                    cmd.Parameters.AddWithValue("@MaSP", item.Product.MaSp);
                    cmd.ExecuteNonQuery();
                }
            }

            // Cập nhật lại session sau khi thay đổi
            HttpContext.Session.SetObjectAsJson("Cart", updatedCart);

            return Json(new { status = "success" });
        }

        [HttpPost]
        public IActionResult RemoveItem(int productId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("DangNhap", "Tk");

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("DELETE FROM GioHang WHERE UserId = @UserId AND MaSP = @MaSP", conn);
                cmd.Parameters.AddWithValue("@UserId", userId.Value);
                cmd.Parameters.AddWithValue("@MaSP", productId);
                cmd.ExecuteNonQuery();
            }

            return RedirectToAction("EditCart");
        }


        [HttpPost]
        public IActionResult SaveCartChanges(List<int> removeIds)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["ThongBao"] = "Bạn cần đăng nhập.";
                return RedirectToAction("DangNhap", "Tk");
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                foreach (var productId in removeIds)
                {
                    var cmd = new SqlCommand("DELETE FROM GioHang WHERE UserId = @UserId AND MaSP = @MaSP", conn);
                    cmd.Parameters.AddWithValue("@UserId", userId.Value);
                    cmd.Parameters.AddWithValue("@MaSP", productId);
                    cmd.ExecuteNonQuery();
                }
            }

            // Reload and update session
            List<CartItem> updatedCart = new List<CartItem>();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT gh.MaSP, gh.SoLuong, sp.TenSP, sp.GiaSP, sp.AnhSP FROM GioHang gh JOIN SanPham sp ON gh.MaSP = sp.MaSP WHERE gh.UserId = @UserId", conn);
                cmd.Parameters.AddWithValue("@UserId", userId.Value);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        updatedCart.Add(new CartItem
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
            HttpContext.Session.SetObjectAsJson("Cart", updatedCart);

            // ✅ Trả về trang giỏ hàng thay vì JSON
            return RedirectToAction("Index");
        }


        public IActionResult EditCart()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["ThongBao"] = "Bạn cần đăng nhập để thực hiện thao tác này.";
                return RedirectToAction("DangNhap", "Tk");
            }

            // Lấy giỏ hàng của người dùng
            List<CartItem> cartItems = new List<CartItem>();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT gh.MaSP, gh.SoLuong, sp.TenSP, sp.GiaSP, sp.AnhSP FROM GioHang gh JOIN SanPham sp ON gh.MaSP = sp.MaSP WHERE gh.UserId = @UserId", conn);
                cmd.Parameters.AddWithValue("@UserId", userId.Value);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        cartItems.Add(new CartItem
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

            return View(cartItems);
        }

        public IActionResult ClearCartSession()
        {
            HttpContext.Session.Remove("Cart");
            return RedirectToAction("Index");
        }
    }
}

