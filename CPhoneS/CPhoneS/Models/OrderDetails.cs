using System;
using System.ComponentModel.DataAnnotations;

namespace CPhoneS.Models
{
    public class OrderDetails
    {
        [Key]
        public int OrderDetailId { get; set; } // Primary Key

        public int UserId { get; set; }
        public string UserName { get; set; }
        public string UserPhone { get; set; }
        public string ShippingAddress { get; set; }

        public string ProductList { get; set; } // Danh sách sản phẩm (gộp chuỗi)
        public int TotalPrice { get; set; }

        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
    }
}
