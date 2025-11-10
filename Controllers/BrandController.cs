using ICECREAMEAPI_API1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using FluentValidation.Results;

namespace ICECREAMEAPI_API1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BrandController : ControllerBase
    {
        private readonly IceApiContext _context;
        private readonly IValidator<Brand> _brandValidator;

        public BrandController(IceApiContext context, IValidator<Brand> brandValidator)
        {
            _context = context;
            _brandValidator = brandValidator;
        }

        // GET: api/Brand
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Brand>>> GetBrands(
            [FromQuery] string? name,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 10;

            IQueryable<Brand> query = _context.Brands;

            if (!string.IsNullOrEmpty(name))
            {
                query = query.Where(b => b.BrandName != null && b.BrandName.Contains(name));
            }

            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var brands = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Add pagination metadata to response headers
            Response.Headers["X-Total-Count"] = totalRecords.ToString();
            Response.Headers["X-Total-Pages"] = totalPages.ToString();
            Response.Headers["X-Page-Number"] = pageNumber.ToString();
            Response.Headers["X-Page-Size"] = pageSize.ToString();

            return Ok(brands);
        }

        // GET: api/Brand/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Brand>> GetBrand(int id)
        {
            var brand = await _context.Brands.FindAsync(id);

            if (brand == null)
                return NotFound();

            return brand;
        }

        // POST: api/Brand
        [HttpPost]
        [Authorize(Roles = "Admin,Shopkeeper")]
        public async Task<ActionResult<Brand>> PostBrand([FromBody] Brand brand)
        {
            ValidationResult result = await _brandValidator.ValidateAsync(brand);
            if (!result.IsValid)
            {
                return BadRequest(new
                {
                    Message = "Validation failed",
                    Errors = result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage })
                });
            }

            var exists = await _context.Brands.AnyAsync(b => b.BrandName == brand.BrandName);
            if (exists)
                return Conflict("Brand already exists.");

            _context.Brands.Add(brand);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetBrand), new { id = brand.BrandId }, brand);
        }

        // PUT: api/Brand/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Shopkeeper")]
        public async Task<IActionResult> PutBrand(int id, [FromBody] Brand brand)
        {
            if (id != brand.BrandId)
                return BadRequest("Brand ID mismatch.");

            ValidationResult result = await _brandValidator.ValidateAsync(brand);
            if (!result.IsValid)
            {
                return BadRequest(new
                {
                    Message = "Validation failed",
                    Errors = result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage })
                });
            }

            var duplicate = await _context.Brands
                .AnyAsync(b => b.BrandName == brand.BrandName && b.BrandId != id);
            if (duplicate)
                return Conflict("Another brand with the same name already exists.");

            _context.Entry(brand).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BrandExists(id))
                    return NotFound();
                else
                    throw;
            }

            return NoContent();
        }

        // DELETE: api/Brand/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBrand(int id)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand == null)
                return NotFound();

            _context.Brands.Remove(brand);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool BrandExists(int id)
        {
            return _context.Brands.Any(e => e.BrandId == id);
        }
    }
}
