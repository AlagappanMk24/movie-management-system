using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UserService.Application.Abstractions.Persistence;
using UserService.Domain.Entities;

namespace UserService.Infrastructure.Persistence.Seed
{
    public static class AdminSeeder
    {
        public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
                .CreateLogger("AdminSeeder");
            var repo = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var hasher = new PasswordHasher<User>();

            var email = config["BootstrapAdmin:Email"];
            var password = config["BootstrapAdmin:Password"];
            var userName = config["BootstrapAdmin:UserName"] ?? "admin";

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("BootstrapAdmin credentials not configured. Skipping.");
                return;
            }

            var existing = await repo.GetByEmailAsync(email);
            if (existing != null)
            {
                logger.LogInformation("Bootstrap admin already exists ({Email}). Skipping.", email);
                return;
            }

            var admin = new User
            {
                Id = Guid.NewGuid(),
                UserName = userName,
                Email = email,
                PhoneNumber = "0000000000",
                Role = "Admin",
                Created = DateTime.UtcNow,
                Modified = DateTime.UtcNow,
                IsDeleted = false
            };

            admin.Password = hasher.HashPassword(admin, password);

            await repo.CreateUserAsync(admin);
            logger.LogInformation("Bootstrap admin seeded: {Email}", email);
        }
    }
}