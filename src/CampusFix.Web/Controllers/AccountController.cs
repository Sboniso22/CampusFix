using CampusFix.Infrastructure.Identity;
using CampusFix.Web.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusFix.Web.Controllers;

public sealed class AccountController(UserManager<CampusFixUser> users, SignInManager<CampusFixUser> signIn, IWebHostEnvironment environment) : Controller
{
    [AllowAnonymous, HttpGet] public IActionResult Register(string? returnUrl = null) => environment.IsDevelopment() ? View(new RegisterModel()) : NotFound();

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterModel model, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (!ModelState.IsValid) return View(model);
        var user = new CampusFixUser { UserName = model.Email, Email = model.Email, EmailConfirmed = false };
        var result = await users.CreateAsync(user, model.Password);
        if (result.Succeeded) { await signIn.SignInAsync(user, isPersistent: false); return RedirectToAction("Create", "Reports"); }
        foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
        return View(model);
    }

    [AllowAnonymous, HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginModel());
    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email);
        var result = user is null ? Microsoft.AspNetCore.Identity.SignInResult.Failed : await signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded) return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Create", "Reports");
        ModelState.AddModelError(string.Empty, "Email or password was not recognised.");
        return View(model);
    }
    [Authorize, HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction("Index", "Home"); }
    [AllowAnonymous, HttpGet] public IActionResult AccessDenied() => View();
}
