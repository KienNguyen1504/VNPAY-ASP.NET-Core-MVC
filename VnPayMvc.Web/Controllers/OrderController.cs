using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VnPayMvc.Web.Data;
using VnPayMvc.Web.Models;
using VnPayMvc.Web.Models.Enums;

namespace VnPayMvc.Web.Controllers
{
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _db;

        public OrderController(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Xem trước đơn hàng và quyết định đồng ý/từ chối. CHƯA GHI BẤT KỲ BẢN GHI NÀO.
        /// Nếu từ chối ở đây, khách chỉ trở về danh sách sản phẩm; CSDL không thay đổi.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Preview(int productId, int quantity = 1)
        {
            if (quantity < 1 || quantity > 100)
                return BadRequest("Số lượng phải từ 1 đến 100.");

            var product = await _db.Products.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
            if (product == null) return NotFound();

            return View(new OrderPreviewViewModel { Product = product, Quantity = quantity });
        }

        /// <summary>
        /// Tạo đơn. Backend tự lấy giá từ DB, kiểm tra sản phẩm hợp lệ, tự tính tổng tiền, sinh OrderCode duy nhất.
        /// KHÔNG nhận TotalAmount (hay giá) từ trình duyệt.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int productId, int quantity = 1)
        {
            if (quantity < 1 || quantity > 100)
            {
                TempData["Error"] = "Số lượng phải từ 1 đến 100.";
                return RedirectToAction("Index", "Products");
            }

            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
            if (product == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại hoặc đã ngừng bán.";
                return RedirectToAction("Index", "Products");
            }

            // Không dùng mã theo giây dễ đoán. Unique index tại DB là ràng buộc cuối cùng.
            var orderCode = "ORD" + Guid.NewGuid().ToString("N")[..24].ToUpperInvariant();

            var order = new Order
            {
                OrderCode = orderCode,
                ProductId = product.Id,
                Quantity = quantity,
                TotalAmount = product.Price * quantity,
                Status = OrderStatus.Pending,
                CreatedAt = DateTime.Now
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Checkout), new { id = order.Id, code = order.OrderCode });
        }

        /// <summary>Trang xác nhận đơn: mã đơn, sản phẩm, tổng tiền, nút thanh toán.</summary>
        public async Task<IActionResult> Checkout(int id, string? code)
        {
            var order = await _db.Orders
                .AsNoTracking()
                .Include(o => o.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            // Không để người khác đọc thông tin đơn hàng chỉ bằng cách đoán ID tăng dần.
            if (order == null || !string.Equals(order.OrderCode, code, StringComparison.Ordinal))
            {
                return NotFound();
            }

            if (order.Status is OrderStatus.Paid or OrderStatus.Cancelled)
            {
                return RedirectToAction(nameof(Result), new { id = order.Id, code = order.OrderCode });
            }

            return View(order);
        }

        /// <summary>
        /// Khách đổi ý SAU KHI tạo đơn nhưng TRƯỚC KHI có Payment.
        /// Đơn phải được giữ trong CSDL dưới dạng Cancelled để có lịch sử; không xóa dữ liệu.
        /// Nếu đã bắt đầu thanh toán, không cho hủy đơn bằng nút phía website:
        /// phải đợi IPN hoặc đối soát với VNPAY để tránh hủy nhầm giao dịch đã trừ tiền.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? code)
        {
            var order = await _db.Orders.AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id && o.OrderCode == code);
            if (order == null) return NotFound();

            // UPDATE ... WHERE NOT EXISTS Payments: DB kiểm tra điều kiện tại lúc thực thi.
            var changed = await _db.Orders
                .Where(o => o.Id == order.Id && o.Status == OrderStatus.Pending && !o.Payments.Any())
                .ExecuteUpdateAsync(u => u.SetProperty(o => o.Status, OrderStatus.Cancelled));

            if (changed == 0)
            {
                TempData["Warning"] = "Đơn đã được đưa sang bước thanh toán hoặc đã xử lý. " +
                    "Không thể hủy ở đây; hãy kiểm tra trạng thái giao dịch để tránh bỏ sót tiền đã trừ.";
            }
            else
            {
                TempData["Info"] = "Đơn đã được hủy trước khi mở VNPAY. Không phát sinh giao dịch thanh toán.";
            }

            return RedirectToAction(nameof(Result), new { id = order.Id, code = order.OrderCode });
        }

        /// <summary>Trang kết quả: trạng thái đọc từ DATABASE, không kết luận từ query string.</summary>
        public async Task<IActionResult> Result(int id, string? code)
        {
            var order = await _db.Orders
                .AsNoTracking()
                .Include(o => o.Product)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null || !string.Equals(order.OrderCode, code, StringComparison.Ordinal))
            {
                return NotFound();
            }

            return View(order);
        }
    }
}
