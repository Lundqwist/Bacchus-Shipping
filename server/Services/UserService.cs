using BacchusShipping.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Services
{
    public class UserService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UserService(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public Task<User> GetUserById(int id) => _context.Users.FindAsync(id).AsTask();

        public Task<bool> UsernameExists(string username) =>
            _context.Users.AnyAsync(u => u.Username == username);

        public Task<bool> EmailExists(string email, int? exceptUserId = null) =>
            _context.Users.AnyAsync(u => u.Email == email && u.Id != exceptUserId);

        public async Task<User> RegisterUser(RegisterRequest request, string role = Roles.Customer)
        {
            var user = new User
            {
                Username = request.Username.Trim(),
                Email = request.Email.Trim().ToLowerInvariant(),
                DateOfBirth = request.DateOfBirth!.Value,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                Role = role,
                CreatedAt = DateTime.UtcNow,
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        /// <summary>Returns the user if the credentials are valid, otherwise null.</summary>
        public async Task<User> ValidateCredentials(string username, string password)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
            {
                // Hash anyway so a wrong username takes as long as a wrong password.
                _passwordHasher.HashPassword(new User(), password);
                return null;
            }

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                await _context.SaveChangesAsync();
            }

            return user;
        }
    }
}
