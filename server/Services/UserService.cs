using BacchusShipping.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BacchusShipping.Services
{
    /// <summary>
    /// Everything about user accounts that touches the database: looking users up,
    /// registering new users and checking passwords at login.
    /// </summary>
    public class UserService
    {
        // "private readonly" fields are set once in the constructor and never changed afterwards.
        // The leading underscore is a common naming habit for private fields.
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        // Both values are given to us by dependency injection (registered in Startup.ConfigureServices).
        public UserService(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        /// <summary>Finds a user by id, or returns null if there is none.</summary>
        public Task<User> GetUserById(int id) => _context.Users.FindAsync(id).AsTask();

        /// <summary>True if someone already has this username.</summary>
        // "u => u.Username == username" is a lambda: a small inline function that EF Core turns into SQL.
        public Task<bool> UsernameExists(string username) =>
            _context.Users.AnyAsync(u => u.Username == username);

        /// <summary>True if someone (other than <paramref name="exceptUserId"/>) already uses this email.</summary>
        /// <remarks>"int?" means a number that may also be null (no user to skip).</remarks>
        public Task<bool> EmailExists(string email, int? exceptUserId = null) =>
            _context.Users.AnyAsync(u => u.Email == email && u.Id != exceptUserId);

        /// <summary>Creates a new user account and saves it in the database.</summary>
        /// <param name="request">What the user typed into the registration form.</param>
        /// <param name="role">Which role the new user gets; customers unless told otherwise.</param>
        public async Task<User> RegisterUser(RegisterRequest request, string role = Roles.Customer)
        {
            var user = new User
            {
                // Trim removes spaces at the start and end; emails are stored in lower case so
                // "Anna@Mail.se" and "anna@mail.se" count as the same address.
                Username = request.Username.Trim(),
                Email = request.Email.Trim().ToLowerInvariant(),
                // "!" tells the compiler "I know this is not null here" (the form validation already checked it).
                DateOfBirth = request.DateOfBirth!.Value,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                Role = role,
                CreatedAt = DateTime.UtcNow,
            };
            // Never store the password itself, only a "hash": a scrambled version that cannot be turned back.
            // At login we hash what was typed and compare the two hashes.
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            _context.Users.Add(user);
            // Nothing is written to the database until SaveChangesAsync is called.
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
                // (Otherwise an attacker could time the answers to find out which usernames exist.)
                _passwordHasher.HashPassword(new User(), password);
                return null;
            }

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            // The password was right, but it was hashed with an older, weaker setting:
            // store a fresh hash now that we know the real password.
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                await _context.SaveChangesAsync();
            }

            return user;
        }
    }
}
