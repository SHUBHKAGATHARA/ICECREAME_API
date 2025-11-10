using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using FluentValidation.Results;
using ICECREAMEAPI_API1.Models;

namespace ICECREAMEAPI_API1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ContactMessageController : ControllerBase
    {
        private readonly IceApiContext _context;
        private readonly IValidator<ContactMessage> _validator;

        public ContactMessageController(IceApiContext context, IValidator<ContactMessage> validator)
        {
            _context = context;
            _validator = validator;
        }

        // ✅ Only Admin and Shopkeeper can view messages
        [HttpGet]
        [Authorize(Roles = "Admin,Shopkeeper")]
        public async Task<ActionResult<IEnumerable<ContactMessage>>> GetMessages([FromQuery] string? search)
        {
            if (!string.IsNullOrEmpty(search))
            {
                return await _context.ContactMessages
                    .Where(m => (m.Name != null && m.Name.Contains(search)) ||
                                (m.Subject != null && m.Subject.Contains(search)))
                    .ToListAsync();
            }

            return await _context.ContactMessages.ToListAsync();
        }

        // ✅ Everyone can post (No [Authorize])
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<ContactMessage>> PostMessage(ContactMessage message)
        {
            ValidationResult result = await _validator.ValidateAsync(message);
            if (!result.IsValid)
            {
                return BadRequest(result.Errors);
            }

            message.CreatedAt ??= DateTime.Now;
            _context.ContactMessages.Add(message);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetMessages), new { id = message.MessageId }, message);
        }

        // ✅ Only Admin and Shopkeeper can delete
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Shopkeeper")]
        public async Task<IActionResult> DeleteMessage(int id)
        {
            var message = await _context.ContactMessages.FindAsync(id);
            if (message == null)
            {
                return NotFound();
            }

            _context.ContactMessages.Remove(message);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
