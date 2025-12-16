using System.ComponentModel.DataAnnotations;

namespace CPhoneS.Models
{
    public class Tkmk
    {
        public int Id { get; set; }

        [Display(Name = "Họ và tên")]
        public string Ten { get; set; }

        [Display(Name = "Tài khoản")]
        public string TaiKhoan { get; set; }

        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; }

        [Display(Name = "Số điện thoại")]
        public string Sdt { get; set; }

        [Display(Name = "Địa chỉ")]
        public string DiaChi { get; set; }

        [Display(Name = "Vai trò")]
        public string Role { get; set; }
    }
}
