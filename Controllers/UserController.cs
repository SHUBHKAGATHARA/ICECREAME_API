using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
using ICECREAMEAPI_API1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ICECREAMEAPI_API1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IceApiContext _context;
        private readonly IConfiguration _configuration;

        public UserController(IceApiContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // ✅ Only Admin can see all users
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers([FromQuery] string? name)
        {
            if (!string.IsNullOrEmpty(name))
            {
                return await _context.Users
                    .Where(u => u.UserName != null && u.UserName.Contains(name))
                    .ToListAsync();
            }

            return await _context.Users.ToListAsync();
        }

        // Allow any authenticated user to get user by id
        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<User>> GetUser(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound();

            return user;
        }

        // ✅ Anyone can register
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<User>> PostUser(User user)
        {
            if (string.IsNullOrWhiteSpace(user.Password))
                return BadRequest("Password is required.");

            user.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);
            user.CreatedAt ??= DateTime.UtcNow;

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetUser), new { id = user.UserId }, new
            {
                user.UserId,
                user.UserName,
                user.Email,
                user.Role,
                user.CreatedAt
            });
        }

        // ✅ Only Admin can update any user
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PutUser(int id, User user)
        {
            if (id != user.UserId)
                return BadRequest();

            var existing = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == id);
            if (existing == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(user.Password))
            {
                user.Password = existing.Password;
            }
            else
            {
                user.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);
            }

            user.CreatedAt = existing.CreatedAt;

            _context.Entry(user).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserExists(id))
                    return NotFound();
                else
                    throw;
            }

            return NoContent();
        }

        // ✅ Only Admin can delete
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // ✅ Everyone can login
        [HttpPost("Login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var userName = request.UserName;
            var password = request.Password;

            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
                return BadRequest("Username and password are required.");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == userName);
            if (user == null)
                return Unauthorized("Invalid credentials.");

            bool validPassword = false;

            // Check if password is hashed (BCrypt)
            if (!string.IsNullOrWhiteSpace(user.Password) && user.Password.StartsWith("$2"))
            {
                validPassword = BCrypt.Net.BCrypt.Verify(password, user.Password);
            }
            // Fallback for old plaintext users
            else if (user.Password == password)
            {
                validPassword = true;
                user.Password = BCrypt.Net.BCrypt.HashPassword(password);
                _context.Users.Update(user);
                await _context.SaveChangesAsync();
            }

            if (!validPassword)
                return Unauthorized("Invalid credentials.");

            var token = GenerateJwtToken(user);

            return Ok(new
            {
                token,
                user = new
                {
                    user.UserId,
                    user.UserName,
                    user.Email,
                    user.Role,
                    user.CreatedAt
                }
            });
        }

        // ✅ Profile update: Any logged-in user can update their own profile
        [HttpPut("Profile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] User updatedUser)
        {
            var userId = User.FindFirst("userId")?.Value;
            if (userId == null)
                return Unauthorized();

            var id = int.Parse(userId);
            var existing = await _context.Users.FindAsync(id);
            if (existing == null)
                return NotFound();

            // Users can only update their own info (not role)
            existing.UserName = updatedUser.UserName ?? existing.UserName;
            existing.Email = updatedUser.Email ?? existing.Email;

            // Password change optional
            if (!string.IsNullOrWhiteSpace(updatedUser.Password))
            {
                existing.Password = BCrypt.Net.BCrypt.HashPassword(updatedUser.Password);
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                existing.UserId,
                existing.UserName,
                existing.Email,
                existing.Role,
                existing.CreatedAt
            });
        }

        private string GenerateJwtToken(User user)
        {
            var jwtSection = _configuration.GetSection("JwtSettings");
            var issuer = jwtSection["Issuer"] ?? "";
            var audience = jwtSection["Audience"] ?? "";
            var secret = jwtSection["Secret"] ?? throw new InvalidOperationException("JWT Secret missing.");
            var lifetimeMinutes = int.TryParse(jwtSection["TokenLifetimeMinutes"], out var m) ? m : 60;

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserName ?? string.Empty),
                new Claim("userId", user.UserId.ToString()),
                new Claim(ClaimTypes.Role, user.Role ?? "User"),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expires = DateTime.UtcNow.AddMinutes(lifetimeMinutes);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expires,
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private bool UserExists(int id)
        {
            return _context.Users.Any(e => e.UserId == id);
        }
    }
}

public class LoginRequest
{
    public string UserName { get; set; }
    public string Password { get; set; }
}
