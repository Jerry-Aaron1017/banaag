using Banaag.Data;
using Banaag.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Banaag.Controllers;

public sealed class AccountController(
    UserManager<ClinicUser> userManager,
    SignInManager<ClinicUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    ClinicDbContext db) : Controller
{
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Setup()
    {
        if (await userManager.Users.AnyAsync()) return RedirectToAction(nameof(Login));
        return View(new SetupViewModel());
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(SetupViewModel model)
    {
        if (await userManager.Users.AnyAsync()) return RedirectToAction(nameof(Login));
        if (!ModelState.IsValid) return View(model);

        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await userManager.Users.AnyAsync()) return RedirectToAction(nameof(Login));

        var user = new ClinicUser
        {
            UserName = model.UserName.Trim(),
            Email = model.Email.Trim(),
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            EmailConfirmed = true
        };
        var created = await userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            foreach (var error in created.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        if (!await roleManager.RoleExistsAsync("Admin"))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole("Admin"));
            if (!roleResult.Succeeded)
                throw new InvalidOperationException(string.Join("; ", roleResult.Errors.Select(x => x.Description)));
        }
        var assigned = await userManager.AddToRoleAsync(user, "Admin");
        if (!assigned.Succeeded)
            throw new InvalidOperationException(string.Join("; ", assigned.Errors.Select(x => x.Description)));

        await transaction.CommitAsync();
        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (!await userManager.Users.AnyAsync()) return RedirectToAction(nameof(Setup));
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!await userManager.Users.AnyAsync()) return RedirectToAction(nameof(Setup));
        if (!ModelState.IsValid) return View(model);

        var user = await userManager.FindByNameAsync(model.UserName.Trim())
                   ?? await userManager.FindByEmailAsync(model.UserName.Trim());
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
            return Url.IsLocalUrl(model.ReturnUrl) ? Redirect(model.ReturnUrl!) : RedirectToAction("Index", "Home");

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "This account is temporarily locked. Try again later."
            : "Invalid username or password.");
        return View(model);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
