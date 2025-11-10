using ICECREAMEAPI_API1.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ICECREAMEAPI_API1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class WishListController : ControllerBase
    {
        private readonly IceApiContext _context;
        private readonly IValidator<WishList> _validator;

        public WishListController(IceApiContext context, IValidator<WishList> validator)
        {
            _context = context;
            _validator = validator;
        }

        // GET: api/WishList
        [HttpGet]
        public async Task<ActionResult<IEnumerable<WishList>>> GetWishLists([FromQuery] string? name, [FromQuery] bool userOnly = false)
        {
            var query = _context.WishLists
                .Include(w => w.Product) // Include Product data
                .AsQueryable();
            
            if (!string.IsNullOrEmpty(name))
            {
                query = query.Where(w => w.WishListItemName != null && w.WishListItemName.Contains(name));
            }
            
            // Filter by current user if requested
            if (userOnly)
            {
                // Get user ID from JWT token
                var userIdClaim = User.FindFirst("userId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                {
                    query = query.Where(w => w.UserId == userId);
                }
                else
                {
                    // If we can't determine the user, return empty result for security
                    return new List<WishList>();
                }
            }

            return await query.ToListAsync();
        }

        // GET: api/WishList/5
        [HttpGet("{id}")]
        public async Task<ActionResult<WishList>> GetWishList(int id)
        {
            var wishList = await _context.WishLists
                .Include(w => w.Product) // Include Product data
                .FirstOrDefaultAsync(w => w.WishListId == id);

            if (wishList == null)
            {
                return NotFound();
            }

            return wishList;
        }

        // POST: api/WishList
        [HttpPost]
        public async Task<ActionResult<WishList>> PostWishList(WishList wishList)
        {
            // Set the user ID from the JWT token
            var userIdClaim = User.FindFirst("userId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return Unauthorized("Unable to determine user ID from token.");
            }
            
            // Set the user ID in the wishlist
            wishList.UserId = userId;
            
            ValidationResult result = await _validator.ValidateAsync(wishList);

            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
                return BadRequest(ModelState);
            }
            
            // Set creation date if not provided
            if (wishList.CreatedAt == null)
            {
                wishList.CreatedAt = DateTime.Now;
            }

            _context.WishLists.Add(wishList);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetWishList), new { id = wishList.WishListId }, wishList);
        }

        // PUT: api/WishList/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutWishList(int id, WishList wishList)
        {
            if (id != wishList.WishListId)
            {
                return BadRequest("WishList ID mismatch.");
            }

            ValidationResult result = await _validator.ValidateAsync(wishList);

            if (!result.IsValid)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
                return BadRequest(ModelState);
            }

            _context.Entry(wishList).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!WishListExists(id))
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

        // DELETE: api/WishList/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWishList(int id)
        {
            var wishList = await _context.WishLists.FindAsync(id);
            if (wishList == null)
            {
                return NotFound();
            }

            _context.WishLists.Remove(wishList);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool WishListExists(int id)
        {
            return _context.WishLists.Any(e => e.WishListId == id);
        }
    }
}
