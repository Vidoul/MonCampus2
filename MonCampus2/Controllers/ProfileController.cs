using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MonCampus2.Models;

namespace MonCampus2.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _users;

        public ProfileController(UserManager<ApplicationUser> users) => _users = users;

        public async Task<IActionResult> Index()
        {
            var user = await _users.GetUserAsync(User);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string? fullName, string? bio, string? avatarUrl)
        {
            var user = await _users.GetUserAsync(User);
            if (user == null) return NotFound();

            user.FullName = fullName;
            user.Bio = bio;
            user.AvatarUrl = avatarUrl;
            await _users.UpdateAsync(user);
            TempData["Msg"] = "Profil mis à jour.";
            return RedirectToAction(nameof(Index));
        }
    }
}
