using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LoginBackendAPI.Models;
using System.Net.Mail;
using System.Net;

namespace LoginBackendAPI.Controllers
{
    [Route("api/[controller]"), ApiController]
    public class AuthController(DataContext db) : ControllerBase
    {
        // 1. REGISTER
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] UserDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (await db.Users.AnyAsync(x => x.Username == model.Email))
                return BadRequest("Email already registered.");

            var u = new User
            {
                Username = model.Email,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                IsEmailConfirmed = false,
                VerificationToken = Guid.NewGuid().ToString()
            };

            db.Users.Add(u);
            await db.SaveChangesAsync();

            try
            {
                // Yahan sirf function call karein
                SendEmail(u.Username, "Confirm Account",
                    $"Please verify your account by clicking here: https://localhost:7286/api/auth/verify?token={u.VerificationToken}");

                return Ok("Registered successfully. Please check your email.");
            }
            catch (Exception ex)
            {
                return BadRequest("User saved but email failed: " + ex.Message);
            }
        }

        // 2. VERIFY EMAIL
        [HttpGet("verify")]
        public async Task<IActionResult> Verify(string token)
        {
            var u = await db.Users.FirstOrDefaultAsync(x => x.VerificationToken == token);
            if (u == null) return BadRequest("Invalid or expired token.");

            u.IsEmailConfirmed = true;
            u.VerificationToken = null; // Clear token after use
            await db.SaveChangesAsync();

            // Redirecting to a string message
            return Ok("Account Confirmed! You can now login from the app.");
        }

        // 3. LOGIN (Step 1)
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == model.Email);

            if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
                return BadRequest("Invalid Email or Password");

            if (!user.IsEmailConfirmed)
                return BadRequest("Please verify your email first.");

            // Generate 6-digit OTP
            string otpCode = new Random().Next(100000, 999999).ToString();
            user.TwoFactorCode = otpCode;
            user.TwoFactorExpiry = DateTime.UtcNow.AddMinutes(5);

            await db.SaveChangesAsync();

            try
            {
                SendEmail(user.Username, "Your Login Code", $"Your 2FA Code is: {otpCode}");
                return Ok(new { Requires2FA = true, Email = user.Username });
            }
            catch
            {
                return BadRequest("Failed to send 2FA email. Please try again.");
            }
        }

        // 4. VERIFY 2FA (Step 2)
        [HttpPost("verify-2fa")]
        public async Task<IActionResult> Verify2FA([FromBody] VerifyModel model)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == model.Email);

            if (user == null) return BadRequest("User not found.");

            // Safety check: ensure user actually has a code pending
            if (string.IsNullOrEmpty(user.TwoFactorCode) || user.TwoFactorCode != model.Code)
                return BadRequest("Invalid code.");

            if (user.TwoFactorExpiry < DateTime.UtcNow)
                return BadRequest("Code has expired.");

            // Success: Clear the code
            user.TwoFactorCode = null;
            user.TwoFactorExpiry = null;
            await db.SaveChangesAsync();

            return Ok(new { Message = "Login Successful", User = user.Username });
        }

        // 5. GET ALL USERS (For your Dashboard Table)
        [HttpGet("all-users")]
        public async Task<IActionResult> GetAll()
        {
            var usersList = await db.Users
                .Select(u => new {
                    u.FullName,
                    u.Username,
                    u.PhoneNumber
                }).ToListAsync();
            return Ok(usersList);
        }

        // 6. UPDATE USER
        [HttpPut("update-user/{name}")]
        public async Task<IActionResult> Update(string name, [FromBody] UpdateUserDto u) // Changed to UserDto
        {
            var decodedName = System.Web.HttpUtility.UrlDecode(name);
            var old = await db.Users.FirstOrDefaultAsync(x => x.Username == decodedName);

            if (old == null) return NotFound("User not found");

            old.FullName = u.FullName;
            old.PhoneNumber = u.PhoneNumber;

            // Only update password if a new one is provided
            if (!string.IsNullOrEmpty(u.Password))
            {
                old.PasswordHash = BCrypt.Net.BCrypt.HashPassword(u.Password);
            }

            await db.SaveChangesAsync();
            return Ok("User updated successfully");
        }

        // 7. DELETE USER
        [HttpDelete("delete-user/{name}")]
        public async Task<IActionResult> Delete(string name)
        {
            var decodedName = System.Web.HttpUtility.UrlDecode(name);
            var u = await db.Users.FirstOrDefaultAsync(x => x.Username == decodedName);

            if (u == null) return NotFound();

            db.Users.Remove(u);
            await db.SaveChangesAsync();
            return Ok("User deleted");
        }

        // Helper Method
        // Ye function AuthController class ke andar lekin baqi functions se bahar hona chahiye
        private void SendEmail(string toEmail, string subject, string body)
        {
            using (var client = new SmtpClient("smtp.gmail.com", 587))
            {
                client.Credentials = new NetworkCredential("welcome2zia@gmail.com", "fwbingubkajvluxn");
                client.EnableSsl = true;

                var mailMessage = new MailMessage();
                mailMessage.From = new MailAddress("welcome2zia@gmail.com");
                mailMessage.To.Add(toEmail);
                mailMessage.Subject = subject;
                mailMessage.Body = body;
                mailMessage.IsBodyHtml = true;

                client.Send(mailMessage);
            }
        }
    }
}