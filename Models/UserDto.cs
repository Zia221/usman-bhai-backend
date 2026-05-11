using System.ComponentModel.DataAnnotations;

namespace LoginBackendAPI.Models
{
    // 1. Registration ke liye
    public class UserDto
    {
        [Required, RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Only alphabets allowed")]
        public string FullName { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        [Required, RegularExpression(@"^\d{11}$|^\d{10}$", ErrorMessage = "Phone number must be 10 or 11 digits")]
        public string PhoneNumber { get; set; }

        [Required, RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).{8,}$",
         ErrorMessage = "Weak Password! Use Uppercase, Number, and Special Char")]
        public string Password { get; set; }
    }

    // 2. Update ke liye (Yahan password optional hai)
    public class UpdateUserDto
    {
        [Required, RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Only alphabets allowed")]
        public string FullName { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        [Required, RegularExpression(@"^\d{11}$|^\d{10}$", ErrorMessage = "Phone number must be 10 or 11 digits")]
        public string PhoneNumber { get; set; }

        // Yahan [Required] nahi hai. 
        // Note: C# mein agar string null ho, toh RegularExpression skip ho jata hai.
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).{8,}$",
         ErrorMessage = "Weak Password! Use Uppercase, Number, and Special Char")]
        public string? Password { get; set; }
    }

    // 3. 2FA Verification ke liye
    public class VerifyModel
    {
        [Required]
        public string Email { get; set; }
        [Required]
        public string Code { get; set; }
    }
}