using JobHunter.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobHunter.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class UserManagementController : Controller
    {
        private readonly UserManagementService _userManagementService;

        public UserManagementController(UserManagementService userManagementService)
        {
            _userManagementService = userManagementService;
        }

        public async Task<IActionResult> Index()
        {
            var model = await _userManagementService.GetUsersWithRolesAsync();
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> MakeAdmin(string userId)
        {
            await _userManagementService.MakeAdminAsync(userId);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateRoles(string[] admins)
        {
            await _userManagementService.UpdateRolesAsync(admins);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> RemoveAdmin(string userId)
        {
            await _userManagementService.RemoveAdminAsync(userId);
            return RedirectToAction("Index");
        }
    }
}