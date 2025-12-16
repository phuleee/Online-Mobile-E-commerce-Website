namespace CPhoneS.Models
{
    public class CartItem
    {
        public SanPham Product { get; set; }
        public int Quantity { get; set; }
        public int TotalPrice
        {
            get
            {
                return Product.GiaSp * Quantity; // Tính giá trị thành tiền
            }
        }
    }
}