using Microsoft.EntityFrameworkCore;
using VnPayMvc.Web.Models;

namespace VnPayMvc.Web.Data
{
    public static class DbInitializer
    {
        /// <summary>Áp dụng migration rồi seed sản phẩm mẫu nếu bảng Products còn trống.</summary>
        public static void Initialize(ApplicationDbContext context)
        {
            context.Database.Migrate();

            if (context.Products.Any())
            {
                // DB đã có sản phẩm: cập nhật đường dẫn ảnh cũ (.svg) sang ảnh thật (.jpg)
                var changed = false;
                foreach (var p in context.Products.Where(p => p.ImageUrl != null && p.ImageUrl.EndsWith(".svg")).ToList())
                {
                    p.ImageUrl = p.ImageUrl!.Substring(0, p.ImageUrl.Length - 4) + ".jpg";
                    changed = true;
                }
                if (changed) context.SaveChanges();
                return;
            }

            context.Products.AddRange(
                new Product { Name = "Áo Thun Nam Basic", Description = "Cotton 100% thoáng mát, co giãn 4 chiều.", Price = 150000, ImageUrl = "/images/ao-thun.jpg" },
                new Product { Name = "Quần Jean Slim Fit", Description = "Dáng ôm vừa vặn, màu xanh đen lịch sự.", Price = 350000, ImageUrl = "/images/quan-jean.jpg" },
                new Product { Name = "Giày Sneaker Thể Thao", Description = "Êm chân, phù hợp đi chơi và tập luyện.", Price = 500000, ImageUrl = "/images/sneaker.jpg" },
                new Product { Name = "Balo Laptop Chống Nước", Description = "Ngăn laptop 15.6 inch, vải chống thấm.", Price = 250000, ImageUrl = "/images/balo.jpg" });

            context.SaveChanges();
        }
    }
}
