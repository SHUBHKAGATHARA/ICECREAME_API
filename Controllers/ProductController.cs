using ICECREAMEAPI_API1.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;

namespace ICECREAMEAPI_API1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly IceApiContext _context;
        private readonly IValidator<Product> _validator;

        public ProductController(IceApiContext context, IValidator<Product> validator)
        {
            _context = context;
            _validator = validator;
        }

        // ✅ Anyone can view product list
        [HttpGet]
        [AllowAnonymous] // no token needed for viewing products
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts(
            [FromQuery] string? name, 
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 100)
        {
            // Ensure valid pagination parameters
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 100; // Increased default page size to show more products
            if (pageSize > 200) pageSize = 200; // Increased max page size
            
            // Start with base query
            IQueryable<Product> query = _context.Products;
            
            // Apply name filter if provided
            if (!string.IsNullOrEmpty(name))
            {
                query = query.Where(p => p.ProductName != null && p.ProductName.Contains(name));
            }
            
            // Get total count for pagination metadata
            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            
            // Apply pagination
            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            
            // Add pagination metadata to response headers
            Response.Headers["X-Total-Count"] = totalCount.ToString();
            Response.Headers["X-Total-Pages"] = totalPages.ToString();
            Response.Headers["X-Current-Page"] = page.ToString();
            Response.Headers["X-Page-Size"] = pageSize.ToString();
            
            return products;
        }

        // ✅ Anyone can view single product
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            return product;
        }

        // ✅ Only Admin + Shopkeeper can Add
        [HttpPost]
        [Authorize(Roles = "Admin,Shopkeeper")]
        public async Task<ActionResult<Product>> PostProduct([FromForm] Product product)
        {
            try
            {
                // Validate the product using FluentValidation
                ValidationResult result = await _validator.ValidateAsync(product);
                if (!result.IsValid)
                {
                    return BadRequest(result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
                }

                // Check if image is provided (mandatory)
                if (product.ProductFile == null || product.ProductFile.Length == 0)
                {
                    return BadRequest(new { PropertyName = "ProductFile", ErrorMessage = "Product image is required" });
                }

            // Handle image upload
            if (product.ProductFile != null && product.ProductFile.Length > 0)
            {
                try
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products");
                    
                    // Create directory if it doesn't exist
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);
                    
                    // Generate unique filename
                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + product.ProductFile.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await product.ProductFile.CopyToAsync(fileStream);
                    }
                    
                    // Save the relative path to the database
                    product.ProductImage = "/uploads/products/" + uniqueFileName;
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { Error = "Error uploading image", Details = ex.Message });
                }
            }

            _context.Products.Add(product);
            
            try
            {
                await _context.SaveChangesAsync();
                return CreatedAtAction(nameof(GetProduct), new { id = product.ProductId }, product);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Error = "Failed to save product", Details = ex.Message });
            }
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Error = "An unexpected error occurred", Details = ex.Message });
        }
        }

        // ✅ Only Admin + Shopkeeper can Edit
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Shopkeeper")]
        public async Task<IActionResult> PutProduct(int id, [FromForm] Product product)
        {
            try
            {
                if (id != product.ProductId)
                {
                    return BadRequest(new { Error = "Product ID mismatch." });
                }

                ValidationResult result = await _validator.ValidateAsync(product);
                if (!result.IsValid)
                {
                    return BadRequest(result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
                }

            // For updates, we need to check if there's an existing image or a new one is provided
            var existingProduct = await _context.Products.FindAsync(id);
            if (existingProduct == null)
            {
                return NotFound();
            }

            // If no existing image and no new image provided, return error
            if (string.IsNullOrEmpty(existingProduct.ProductImage) && (product.ProductFile == null || product.ProductFile.Length == 0))
            {
                return BadRequest(new { PropertyName = "ProductFile", ErrorMessage = "Product image is required" });
            }

            // Handle image upload
            if (product.ProductFile != null && product.ProductFile.Length > 0)
            {
                try
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "products");
                    
                    // Create directory if it doesn't exist
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);
                    
                    // Generate unique filename
                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + product.ProductFile.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await product.ProductFile.CopyToAsync(fileStream);
                    }
                    
                    // Save the relative path to the database
                    product.ProductImage = "/uploads/products/" + uniqueFileName;
                    
                    // Delete old image if exists and different from new one
                    if (!string.IsNullOrEmpty(existingProduct.ProductImage) && 
                        existingProduct.ProductImage != product.ProductImage)
                    {
                        var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", 
                            existingProduct.ProductImage.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                        if (System.IO.File.Exists(oldImagePath))
                        {
                            try
                            {
                                System.IO.File.Delete(oldImagePath);
                            }
                            catch
                            {
                                // Log error but continue - not critical if old file remains
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { Error = "Error uploading image", Details = ex.Message });
                }
            }
            else
            {
                // Keep existing image path if no new image is uploaded
                product.ProductImage = existingProduct.ProductImage;
            }

            _context.Entry(existingProduct).State = EntityState.Detached;
            _context.Entry(product).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Error = "Failed to update product", Details = ex.Message });
            }
            
            return NoContent();
            
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Error = "An unexpected error occurred", Details = ex.Message });
        }
        }

        // ✅ Only Admin + Shopkeeper can Delete
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Shopkeeper")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.ProductId == id);
        }
    }
}
