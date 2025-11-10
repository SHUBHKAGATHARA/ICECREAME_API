using FluentValidation;
using FluentValidation.Results;
using ICECREAMEAPI_API1.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ICECREAMEAPI_API1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CartController : ControllerBase
    {
        private readonly IceApiContext _context;
        private readonly IValidator<Cart> _cartValidator;

        public CartController(IceApiContext context, IValidator<Cart> cartValidator)
        {
            _context = context;
            _cartValidator = cartValidator;
        }

        // GET: api/Cart
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Cart>>> GetCarts([FromQuery] string? name, [FromQuery] bool userOnly = false)
        {
            var query = _context.Carts.AsQueryable();
            
            // Filter by name if provided
            if (!string.IsNullOrEmpty(name))
            {
                query = query.Where(c => c.CartItemName != null && c.CartItemName.Contains(name));
            }
            
            // Filter by current user if requested
            if (userOnly)
            {
                // Get user ID from JWT token
                var userIdClaim = User.FindFirst("userId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                {
                    query = query.Where(c => c.UserId == userId);
                }
                else
                {
                    // If we can't determine the user, return empty result for security
                    return new List<Cart>();
                }
            }

            return await query.ToListAsync();
        }

        // GET: api/Cart/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Cart>> GetCart(int id)
        {
            var cart = await _context.Carts.FindAsync(id);

            if (cart == null)
            {
                return NotFound();
            }

            return cart;
        }

        // POST: api/Cart
        [HttpPost]
        public async Task<ActionResult<Cart>> PostCart(Cart cart)
        {
            // Set the user ID from the JWT token
            var userIdClaim = User.FindFirst("userId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Unable to determine user ID from token.");
            }
            
            // Verify user exists in database
            var userExists = await _context.Users.AnyAsync(u => u.UserId == userId);
            if (!userExists)
            {
                return BadRequest("User does not exist in the database.");
            }
            
            // Set the user ID in the cart
            cart.UserId = userId;
            
            // Set user name from database to prevent creating new users
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                cart.UserName = user.UserName;
            }
            
            ValidationResult result = await _cartValidator.ValidateAsync(cart);
            if (!result.IsValid)
            {
                return BadRequest(result.Errors.Select(e => e.ErrorMessage));
            }
            
            // Set creation date if not provided
            if (cart.CreatedAt == null)
            {
                cart.CreatedAt = DateTime.Now;
            }

            _context.Carts.Add(cart);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCart), new { id = cart.CartId }, cart);
        }

        // PUT: api/Cart/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutCart(int id, Cart cart)
        {
            if (id != cart.CartId)
            {
                return BadRequest("Cart ID mismatch.");
            }
            
            // Verify the cart belongs to the current user
            var existingCart = await _context.Carts.FindAsync(id);
            if (existingCart == null)
            {
                return NotFound();
            }
            
            // Get user ID from JWT token
            var userIdClaim = User.FindFirst("userId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Unable to determine user ID from token.");
            }
            
            // Verify ownership (unless admin)
            if (existingCart.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid("You don't have permission to modify this cart.");
            }
            
            // Preserve the original user ID
            cart.UserId = existingCart.UserId;

            ValidationResult result = await _cartValidator.ValidateAsync(cart);
            if (!result.IsValid)
            {
                return BadRequest(result.Errors.Select(e => e.ErrorMessage));
            }
            
            // Detach the existing entity to avoid tracking conflicts
            _context.Entry(existingCart).State = EntityState.Detached;
            
            // Now attach and mark as modified
            _context.Entry(cart).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CartExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // DELETE: api/Cart/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCart(int id)
        {
            var cart = await _context.Carts.FindAsync(id);
            if (cart == null)
            {
                return NotFound();
            }
            
            // Get user ID from JWT token
            var userIdClaim = User.FindFirst("userId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Unable to determine user ID from token.");
            }
            
            // Verify ownership (unless admin)
            if (cart.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid("You don't have permission to delete this cart.");
            }

            _context.Carts.Remove(cart);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool CartExists(int id)
        {
            return _context.Carts.Any(e => e.CartId == id);
        }
    }
}
