using CoffeeShopApi.Data;
using CoffeeShopApi.DTOs;
using CoffeeShopApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private static readonly string[] AllowedStatuses = { "New", "InProgress", "Completed", "Canceled" };

        private readonly CoffeeShopContext _context;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(CoffeeShopContext context, ILogger<OrdersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto orderDto)
        {
            // Усі товари беремо одним запитом
            var ids = orderDto.Items.Select(i => i.ProductId).Distinct().ToList();
            var products = await _context.Products
                .Where(p => ids.Contains(p.Id) && p.IsAvailable)
                .ToDictionaryAsync(p => p.Id);

            var order = new Order { CustomerName = orderDto.CustomerName.Trim() };

            foreach (var item in orderDto.Items)
            {
                if (!products.TryGetValue(item.ProductId, out var product))
                    return NotFound(new { Message = $"Товар з ID {item.ProductId} не знайдено." });

                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price
                });
                order.TotalAmount += item.Quantity * product.Price;
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Створено замовлення {OrderId} на суму {Total}", order.Id, order.TotalAmount);

            return CreatedAtAction(nameof(GetOrderStatus), new { id = order.Id },
                new { order.Id, order.Status, order.TotalAmount });
        }

        // Клієнт бачить тільки статус, без імені і складу замовлення
        [HttpGet("{id}/status")]
        public async Task<IActionResult> GetOrderStatus(int id)
        {
            var order = await _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound(new { Message = "Замовлення не знайдено." });
            return Ok(new { order.Id, order.Status });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            return Ok(await _context.Orders.AsNoTracking()
                .Include(o => o.OrderItems).ThenInclude(i => i.Product)
                .OrderByDescending(o => o.Id).Take(50).ToListAsync());
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] string newStatus)
        {
            if (!AllowedStatuses.Contains(newStatus))
                return BadRequest(new { Message = "Неприпустимий статус замовлення." });

            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound(new { Message = "Замовлення не знайдено." });

            order.Status = newStatus;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Замовлення {OrderId} отримало статус {Status}", id, newStatus);
            return Ok(new { order.Id, order.Status });
        }
    }
}
