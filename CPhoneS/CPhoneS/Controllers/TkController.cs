using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using BCrypt.Net; // Đảm bảo bạn đã cài BCrypt.Net-Next để mã hóa mật khẩu
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using CPhoneS.Extensions;
using CPhoneS.Models;
using System.Collections.Generic;
using System;
using System.Linq;
using System.IO;

namespace CPhoneS.Controllers
{
    public class TkController : Controller
    {
        [HttpGet]
        public IActionResult DangNhap()
        {
            return View();
        }

        [HttpPost]
        [HttpPost]
        public IActionResult DangNhap(string taikhoan, string matkhau, string returnUrl = "/")
        {
            if (string.IsNullOrEmpty(taikhoan) || string.IsNullOrEmpty(matkhau))
            {
                ViewBag.ThongBao = "Vui lòng nhập đầy đủ thông tin.";
                return View();
            }

            using (SqlConnection conn = new SqlConnection("Server=localhost,1433;Database=CPhoneS;User Id=sa;Password=12345"))
            {
                conn.Open();

                var cmd = new SqlCommand("SELECT id, ten, matkhau, role, sdt FROM tkmk WHERE taikhoan = @taikhoan", conn);
                cmd.Parameters.AddWithValue("@taikhoan", taikhoan);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        var tenNguoiDung = reader["ten"].ToString();
                        var hashedPassword = reader["matkhau"].ToString();
                        var role = reader["role"].ToString();
                        var userId = (int)reader["id"];
                        var sdt = reader["sdt"].ToString();

                        if (BCrypt.Net.BCrypt.Verify(matkhau, hashedPassword))
                        {
                            // 🔹 Bước 1: Sinh OTP mô phỏng
                            var random = new Random();
                            int otp = random.Next(100000, 999999);

                            // 🔹 Lưu tạm vào Session
                            HttpContext.Session.SetInt32("PendingUserId", userId);
                            HttpContext.Session.SetString("PendingUserName", tenNguoiDung);
                            HttpContext.Session.SetString("PendingUserRole", role);
                            HttpContext.Session.SetString("PendingUserPhone", sdt);
                            HttpContext.Session.SetInt32("OTP", otp);

                            // 🔹 Mô phỏng gửi OTP
                            ViewBag.ThongBao = $"Mã OTP của bạn là: {otp} (mô phỏng, không gửi thật)";
                            ViewBag.ReturnUrl = returnUrl;

                            // 🔹 Hiển thị trang nhập OTP
                            return View("XacThucOTP");

                            // ✅ Ghi log thành công
                            WriteLoginLog(taikhoan, "Success");
                        }
                        else
                        {
                            ViewBag.ThongBao = "Sai mật khẩu!";
                            return View();
                        }
                    }
                    else
                    {
                        ViewBag.ThongBao = "Tài khoản không tồn tại!";
                        return View();
                    }
                }
            }
        }


        [HttpGet]
        public IActionResult DangKy()
        {
            return View();
        }

        [HttpPost]
        public IActionResult DangKy(string ten, string taikhoan, string matkhau, string sdt, string diachi)
        {
            // --- 1. XÁC THỰC ĐẦU VÀO ---
            // Kiểm tra các trường bắt buộc
            if (string.IsNullOrWhiteSpace(ten) ||
                string.IsNullOrWhiteSpace(taikhoan) ||
                string.IsNullOrWhiteSpace(matkhau) ||
                string.IsNullOrWhiteSpace(sdt) ||
                string.IsNullOrWhiteSpace(diachi))
            {
                ViewBag.ThongBao = "Vui lòng nhập đầy đủ tất cả các thông tin.";
                return View();
            }

            // Giới hạn độ dài tránh tấn công buffer overflow
            if (ten.Length > 50 || taikhoan.Length > 30 || diachi.Length > 100)
            {
                ViewBag.ThongBao = "Thông tin nhập quá dài.";
                return View();
            }

            // Kiểm tra định dạng tên đăng nhập (chỉ chữ + số)
            if (!System.Text.RegularExpressions.Regex.IsMatch(taikhoan, @"^[a-zA-Z0-9_]+$"))
            {
                ViewBag.ThongBao = "Tên đăng nhập chỉ được chứa chữ cái, số hoặc dấu gạch dưới.";
                return View();
            }

            // Kiểm tra độ mạnh mật khẩu (ít nhất 1 chữ hoa, 1 số, 1 ký tự đặc biệt)
            if (!System.Text.RegularExpressions.Regex.IsMatch(matkhau, @"^(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$"))
            {
                ViewBag.ThongBao = "Mật khẩu phải có ít nhất 8 ký tự, bao gồm chữ hoa, số và ký tự đặc biệt.";
                return View();
            }

            // Kiểm tra số điện thoại 10 chữ số
            if (sdt.Length != 10 || !sdt.All(char.IsDigit))
            {
                ViewBag.ThongBao = "Số điện thoại phải gồm đúng 10 chữ số.";
                return View();
            }

            // --- 2. BẢO VỆ TÀI KHOẢN QUẢN TRỊ ---
            // Nếu người dùng nhập tên tài khoản là "admin" thì chặn đăng ký
            if (taikhoan.Equals("admin", StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.ThongBao = "Tên tài khoản này được hệ thống bảo vệ, không thể đăng ký.";
                return View();
            }

            // Hash mật khẩu bằng BCrypt
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(matkhau);

            using (SqlConnection conn = new SqlConnection("Server=localhost,1433;Database=CPhoneS;User Id=sa;Password=12345"))
            {
                conn.Open();

                // Kiểm tra tài khoản trùng lặp bằng parameterized query
                var checkCmd = new SqlCommand("SELECT COUNT(*) FROM tkmk WHERE taikhoan = @tk", conn);
                checkCmd.Parameters.AddWithValue("@tk", taikhoan);
                int count = (int)checkCmd.ExecuteScalar();

                if (count > 0)
                {
                    ViewBag.ThongBao = "Tài khoản đã tồn tại. Vui lòng chọn tài khoản khác.";
                    return View();
                }

                // Chèn tài khoản mới, mặc định role = 'user'
                var cmd = new SqlCommand(
                    "INSERT INTO tkmk (ten, taikhoan, matkhau, sdt, diachi, role) VALUES (@ten, @tk, @mk, @sdt, @dc, @role)", conn);
                cmd.Parameters.AddWithValue("@ten", ten);
                cmd.Parameters.AddWithValue("@tk", taikhoan);
                cmd.Parameters.AddWithValue("@mk", hashedPassword);
                cmd.Parameters.AddWithValue("@sdt", sdt);
                cmd.Parameters.AddWithValue("@dc", diachi);
                cmd.Parameters.AddWithValue("@role", "user");
                cmd.ExecuteNonQuery();
            }

            TempData["ThongBao"] = "Đăng ký thành công. Vui lòng đăng nhập.";
            return RedirectToAction("DangNhap");
        }


        // Đăng xuất
        public IActionResult DangXuat()
        {
            // Xóa session khi người dùng đăng xuất
            HttpContext.Session.Clear(); // Xóa toàn bộ session (bao gồm giỏ hàng)
            TempData["ThongBao"] = "Đăng xuất thành công!";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public IActionResult XacThucOTP(string otpNhap, string returnUrl = "/")
        {
            int? otpSession = HttpContext.Session.GetInt32("OTP");

            if (otpSession == null)
            {
                ViewBag.ThongBao = "Phiên OTP đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("DangNhap");
            }

            if (otpNhap != otpSession.ToString())
            {
                ViewBag.ThongBao = "Mã OTP không đúng!";
                return View("XacThucOTP");
            }

            // ✅ OTP đúng: Hoàn tất đăng nhập thật sự
            int userId = HttpContext.Session.GetInt32("PendingUserId") ?? 0;
            string tenNguoiDung = HttpContext.Session.GetString("PendingUserName");
            string role = HttpContext.Session.GetString("PendingUserRole");
            string sdt = HttpContext.Session.GetString("PendingUserPhone");

            // Lưu thông tin thật sự vào session (như cũ)
            HttpContext.Session.SetString("TenNguoiDung", tenNguoiDung);
            HttpContext.Session.SetInt32("UserId", userId);
            HttpContext.Session.SetString("UserPhone", sdt);

            // 🔹 Tải giỏ hàng (như code cũ)
            List<CartItem> cart = new List<CartItem>();
            using (SqlConnection cartConn = new SqlConnection("Server=localhost,1433;Database=CPhoneS;User Id=sa;Password=12345"))
            {
                cartConn.Open();
                using (var cartCmd = new SqlCommand("SELECT gh.MaSP, gh.SoLuong, sp.TenSP, sp.GiaSP, sp.AnhSP FROM GioHang gh JOIN SanPham sp ON gh.MaSP = sp.MaSP WHERE gh.UserId = @uid", cartConn))
                {
                    cartCmd.Parameters.AddWithValue("@uid", userId);
                    using (var cartReader = cartCmd.ExecuteReader())
                    {
                        while (cartReader.Read())
                        {
                            cart.Add(new CartItem
                            {
                                Product = new SanPham
                                {
                                    MaSp = Convert.ToInt32(cartReader["MaSP"]),
                                    TenSp = cartReader["TenSP"].ToString(),
                                    GiaSp = Convert.ToInt32(cartReader["GiaSP"]),
                                    AnhSp = cartReader["AnhSP"].ToString()
                                },
                                Quantity = Convert.ToInt32(cartReader["SoLuong"])
                            });
                        }
                    }
                }
            }
            HttpContext.Session.SetObjectAsJson("Cart", cart);



            // ✅ Xóa OTP sau khi xác thực thành công
            HttpContext.Session.Remove("OTP");

            // 🔹 Chuyển hướng đúng role
            if (role == "admin")
            {
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            }
            else
            {
                return Redirect(returnUrl);
            }
        }

        // 🔹 Hàm ghi log đăng nhập ra file txt
        private void WriteLoginLog(string username, string status)
        {
            try
            {
                string logPath = Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "LoginLog.txt");

                // Nếu thư mục App_Data chưa có thì tạo
                string folder = Path.GetDirectoryName(logPath);
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                string ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown IP";
                string logMsg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] User: {username} - IP: {ip} - Status: {status}";

                System.IO.File.AppendAllText(logPath, logMsg + Environment.NewLine);
            }
            catch
            {
                // Nếu lỗi thì bỏ qua, tránh crash app
            }
        }

    }
}