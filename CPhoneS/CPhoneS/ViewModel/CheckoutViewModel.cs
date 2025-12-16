using CPhoneS.Models;
using System.Collections.Generic;

namespace CPhoneS.ViewModel
{
    public class CheckoutViewModel
    {
        public string TenNguoiDung { get; set; }
        public string SoDienThoai { get; set; }
        public string DiaChi { get; set; }
        public List<CartItem> CartItems { get; set; }

        // Thêm thuộc tính SelectedProductIds để lưu trữ các mã sản phẩm đã chọn
        public List<int> SelectedProductIds { get; set; }
    }
}

