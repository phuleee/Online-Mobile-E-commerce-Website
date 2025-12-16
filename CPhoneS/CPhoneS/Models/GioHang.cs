using CPhoneS.Models;

public class GioHang
{
    public int Id { get; set; }
    public int MaSP { get; set; }  // Mã sản phẩm
    public int SoLuong { get; set; }
    public int UserId { get; set; }  // Liên kết với bảng tkmk (UserId)

    // Định nghĩa mối quan hệ với bảng SanPham
    public SanPham SanPham { get; set; }
}