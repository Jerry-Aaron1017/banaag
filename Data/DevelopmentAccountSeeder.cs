using Banaag.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Data;

public static class DevelopmentAccountSeeder
{
    public static async Task EnsureCreatedAsync(
        UserManager<ClinicUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (!bool.TryParse(configuration["DevelopmentTestAccount:Enabled"], out var enabled) || !enabled)
            return;

        var userName = configuration["DevelopmentTestAccount:UserName"];
        var email = configuration["DevelopmentTestAccount:Email"];
        var password = configuration["DevelopmentTestAccount:Password"];
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            throw new InvalidOperationException("Development test account is enabled, but its username, email, or password is missing from configuration.");

        if (!await roleManager.RoleExistsAsync("Admin"))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole("Admin"));
            if (!roleResult.Succeeded)
                throw new InvalidOperationException($"Could not create the development Admin role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }

        var user = await userManager.FindByNameAsync(userName);
        if (user is null)
        {
            user = new ClinicUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Test",
                LastName = "Administrator"
            };
            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
                throw new InvalidOperationException($"Could not create the development test account: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
            logger.LogInformation("Created the configured development test account.");
        }

        if (!await userManager.IsInRoleAsync(user, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(user, "Admin");
            if (!roleResult.Succeeded)
                throw new InvalidOperationException($"Could not grant the development test account Admin access: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }
    }
}
