using ICECREAMEAPI_API1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ICECREAMEAPI_API1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Secure all endpoints with JWT
    public class DashboardController : ControllerBase
    {
        private readonly IceApiContext _context;

        public DashboardController(IceApiContext context)
        {
            _context = context;
        }

        [HttpGet("stats")]
        public async Task<ActionResult<object>> GetDashboardStats()
        {
            try
            {
                // Get total users count
                var totalUsers = await _context.Users.CountAsync();

                // Get total products count
                var totalProducts = await _context.Products.CountAsync();

                // Get total orders count
                var totalOrders = await _context.Orders.CountAsync();

                // Calculate total revenue
                var totalRevenue = await _context.Orders
                    .Where(o => o.TotalAmount.HasValue)
                    .SumAsync(o => o.TotalAmount.Value);

                // Return the dashboard stats
                return Ok(new
                {
                    TotalUsers = totalUsers,
                    TotalProducts = totalProducts,
                    TotalOrders = totalOrders,
                    TotalRevenue = totalRevenue
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Failed to fetch dashboard stats: {ex.Message}" });
            }
        }

        [HttpGet("user-activity")]
        public async Task<ActionResult<object>> GetUserActivity()
        {
            try
            {
                var today = DateTime.Today;
                var result = new List<object>();

                // Get user activity for the last 7 days
                for (int i = 6; i >= 0; i--)
                {
                    var day = today.AddDays(-i);
                    var nextDay = day.AddDays(1);

                    // Count new users registered on this day
                    var newUsers = await _context.Users
                        .Where(u => u.CreatedAt >= day && u.CreatedAt < nextDay)
                        .CountAsync();

                    // Count active users (users who placed orders on this day)
                    var activeUsers = await _context.Orders
                        .Where(o => o.OrderDate >= day && o.OrderDate < nextDay)
                        .Select(o => o.UserId)
                        .Distinct()
                        .CountAsync();

                    result.Add(new
                    {
                        Day = day.ToString("MMM dd"),
                        NewUsers = newUsers,
                        ActiveUsers = activeUsers
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Failed to fetch user activity: {ex.Message}" });
            }
        }

        [HttpGet("monthly-sales")]
        public async Task<ActionResult<object>> GetMonthlySales()
        {
            try
            {
                var currentMonth = DateTime.Today.Month;
                var currentYear = DateTime.Today.Year;
                var result = new List<object>();

                // Get monthly sales for the last 6 months
                for (int i = 5; i >= 0; i--)
                {
                    var month = currentMonth - i;
                    var year = currentYear;

                    if (month <= 0)
                    {
                        month += 12;
                        year -= 1;
                    }

                    var startDate = new DateTime(year, month, 1);
                    var endDate = startDate.AddMonths(1);

                    // Calculate total sales for this month
                    var sales = await _context.Orders
                        .Where(o => o.OrderDate >= startDate && o.OrderDate < endDate && o.TotalAmount.HasValue)
                        .SumAsync(o => o.TotalAmount.Value);

                    // Count orders for this month
                    var orderCount = await _context.Orders
                        .Where(o => o.OrderDate >= startDate && o.OrderDate < endDate)
                        .CountAsync();

                    result.Add(new
                    {
                        Month = startDate.ToString("MMM"),
                        Sales = sales,
                        OrderCount = orderCount
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Failed to fetch monthly sales: {ex.Message}" });
            }
        }

        [HttpGet("category-products")]
        public async Task<ActionResult<object>> GetCategoryProducts()
        {
            try
            {
                var result = await _context.Categories
                    .Select(c => new
                    {
                        CategoryName = c.CategoryName,
                        ProductCount = _context.Products.Count(p => p.CategoryId == c.CategoryId)
                    })
                    .ToListAsync();

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Failed to fetch category products: {ex.Message}" });
            }
        }
    }
}