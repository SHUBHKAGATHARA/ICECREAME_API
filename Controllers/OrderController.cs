using FluentValidation;
using FluentValidation.Results;
using ICECREAMEAPI_API1.Helpers;
using ICECREAMEAPI_API1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace ICECREAMEAPI_API1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Secure all endpoints with JWT
    public class OrderController : ControllerBase
    {
        private readonly IceApiContext _context;
        private readonly IValidator<Order> _validator;
        private readonly IWebHostEnvironment _env;

        public OrderController(IceApiContext context, IValidator<Order> validator, IWebHostEnvironment env)
        {
            _context = context;
            _validator = validator;
            _env = env;
        }

        // Helper: Extract userId from JWT Token
        private int? GetUserIdFromToken()
        {
            var userIdClaim = User.FindFirst("userId") ?? User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                return userId;

            return null;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Order>>> GetOrders([FromQuery] string? name, [FromQuery] bool userOnly = false)
        {
            IQueryable<Order> query = _context.Orders;

            if (!string.IsNullOrEmpty(name))
                query = query.Where(o => o.OrderName != null && o.OrderName.Contains(name));

            if (userOnly)
            {
                var userId = GetUserIdFromToken();
                if (userId == null)
                    return Unauthorized("Invalid user ID in token.");

                query = query.Where(o => o.UserId == userId.Value);
            }

            var orders = await query.ToListAsync();

            foreach (var order in orders)
            {
                if (!string.IsNullOrEmpty(order.InvoicePath) && !order.InvoicePath.StartsWith("http"))
                    order.InvoicePath = $"{Request.Scheme}://{Request.Host}{order.InvoicePath}";
            }

            return orders;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Order>> GetOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
                return NotFound();

            if (!string.IsNullOrEmpty(order.InvoicePath) && !order.InvoicePath.StartsWith("http"))
                order.InvoicePath = $"{Request.Scheme}://{Request.Host}{order.InvoicePath}";

            return order;
        }

        [HttpPost]
        public async Task<ActionResult<Order>> PostOrder([FromForm] Order order)
        {
            order.OrderId = 0;

            var userId = GetUserIdFromToken();
            if (userId == null)
                return Unauthorized("Invalid user ID in token.");

            order.UserId = userId.Value;

            // Verify user exists in database before proceeding
            var userExists = await _context.Users.AnyAsync(u => u.UserId == userId.Value);
            if (!userExists)
                return BadRequest("User does not exist in the database.");
                
            // Set user name from database to prevent creating new users
            var user = await _context.Users.FindAsync(userId.Value);
            if (user != null)
                order.UserName = user.UserName;

            ValidationResult result = await _validator.ValidateAsync(order);
            if (!result.IsValid)
                return BadRequest(result.Errors);

            order.OrderDate ??= DateTime.Now;

            if (order.InvoiceFile != null)
            {
                try
                {
                    var savedFile = FileHelper.SaveFile(order.InvoiceFile);
                    if (string.IsNullOrEmpty(savedFile))
                        return BadRequest("Failed to upload invoice file.");

                    order.InvoicePath = savedFile;
                }
                catch (Exception ex)
                {
                    return BadRequest($"File upload error: {ex.Message}");
                }
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrder), new { id = order.OrderId }, order);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutOrder(int id, [FromForm] Order order)
        {
            if (id != order.OrderId)
                return BadRequest("Order ID mismatch.");

            var existingOrder = await _context.Orders.FindAsync(id);
            if (existingOrder == null)
                return NotFound();

            var userId = GetUserIdFromToken();
            if (userId == null)
                return Unauthorized("Invalid user ID in token.");

            // Verify user exists in database
            var userExists = await _context.Users.AnyAsync(u => u.UserId == userId.Value);
            if (!userExists)
                return BadRequest("User does not exist in the database.");

            if (existingOrder.UserId != userId.Value && !User.IsInRole("Admin"))
                return Forbid("You are not allowed to edit this order.");

            existingOrder.OrderName = order.OrderName;
            existingOrder.TotalAmount = order.TotalAmount.HasValue ? order.TotalAmount.Value : existingOrder.TotalAmount;
            existingOrder.OrderDate = order.OrderDate ?? existingOrder.OrderDate;
            existingOrder.Status = order.Status ?? existingOrder.Status;

            if (order.InvoiceFile != null)
            {                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   
                try
                {
                    // Delete old file if it exists
                    if (!string.IsNullOrEmpty(existingOrder.InvoicePath))
                    {
                        string oldFilePath = existingOrder.InvoicePath;
                        if (!oldFilePath.StartsWith("/"))
                            oldFilePath = "/" + oldFilePath;
                            
                        FileHelper.DeleteFile(Path.Combine(_env.WebRootPath, oldFilePath.TrimStart('/')));
                    }

                    var savedFile = FileHelper.SaveFile(order.InvoiceFile);
                    if (string.IsNullOrEmpty(savedFile))
                        return BadRequest("Failed to upload invoice file.");
                        
                    existingOrder.InvoicePath = savedFile;
                }
                catch (Exception ex)
                {
                    return BadRequest($"File upload error: {ex.Message}");
                }
            }

            _context.Entry(existingOrder).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
                return NotFound();

            if (!string.IsNullOrEmpty(order.InvoicePath))
                FileHelper.DeleteFile(Path.Combine(_env.WebRootPath, order.InvoicePath.TrimStart('/')));

            // Remove all order items first
            _context.OrderItems.RemoveRange(order.OrderItems);
            
            // Then remove the order
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();

            return NoContent();
        }
        // Add order item to an order
        [HttpPost("{orderId}/items")]
        public async Task<ActionResult<OrderItem>> AddOrderItem(int orderId, [FromBody] OrderItem orderItem)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
                return NotFound("Order not found");

            var userId = GetUserIdFromToken();
            if (userId == null)
                return Unauthorized("Invalid user ID in token.");

            // Verify the order belongs to the current user
            if (order.UserId != userId && !User.IsInRole("Admin"))
                return Forbid("You are not allowed to modify this order.");

            // Verify product exists
            var product = await _context.Products.FindAsync(orderItem.ProductId);
            if (product == null)
                return BadRequest("Product not found");

            // Set order ID
            orderItem.OrderId = orderId;
            
            // Set order item name if not provided
            if (string.IsNullOrEmpty(orderItem.OrderItemName))
                orderItem.OrderItemName = product.ProductName;

            // Add order item
            _context.OrderItems.Add(orderItem);
            
            // Update order total amount
            order.TotalAmount = (order.TotalAmount ?? 0) + (orderItem.UnitPrice * orderItem.Quantity);
            
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrderItem), new { orderId, orderItemId = orderItem.OrderItemId }, orderItem);
        }

        // Get a specific order item
        [HttpGet("{orderId}/items/{orderItemId}")]
        public async Task<ActionResult<OrderItem>> GetOrderItem(int orderId, int orderItemId)
        {
            var orderItem = await _context.OrderItems
                .Include(oi => oi.Product)
                .FirstOrDefaultAsync(oi => oi.OrderId == orderId && oi.OrderItemId == orderItemId);

            if (orderItem == null)
                return NotFound();

            return orderItem;
        }

        // Get all items for an order
        [HttpGet("{orderId}/items")]
        public async Task<ActionResult<IEnumerable<OrderItem>>> GetOrderItems(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null)
                return NotFound("Order not found");

            var orderItems = await _context.OrderItems
                .Include(oi => oi.Product)
                .Where(oi => oi.OrderId == orderId)
                .ToListAsync();

            return orderItems;
        }
        
        // Get real-time user revenue order count
        [HttpGet("user-revenue-count")]
        public async Task<ActionResult<object>> GetUserRevenueOrderCount()
        {
            var orders = await _context.Orders
                .GroupBy(o => o.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    UserName = g.First().UserName,
                    OrderCount = g.Count(),
                    TotalRevenue = g.Sum(o => o.TotalAmount ?? 0)
                })
                .OrderByDescending(r => r.TotalRevenue)
                .ToListAsync();

            return orders;
        }
    }
}
