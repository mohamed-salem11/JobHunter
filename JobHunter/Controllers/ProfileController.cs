using JobHunter.Application.Services;
using JobHunter.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace JobHunter.Presentation.Controllers
{
    public class ProfileController : Controller
    {
        private readonly UserInterestService _interestService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfileController(
            UserInterestService interestService,
            UserManager<ApplicationUser> userManager)
        {
            _interestService = interestService;
            _userManager = userManager;
        }

        public IActionResult SetupInterests()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SetupInterests(List<string> selectedInterests)
        {
            var user = await _userManager.GetUserAsync(User);
            await _interestService.SetupInterestsAsync(user.Id, selectedInterests);
            return RedirectToAction("SetupInterestsConfirmation");
        }

        public IActionResult SetupInterestsConfirmation()
        {
            return View();
        }

        public async Task<IActionResult> EditInterests()
        {
            var user = await _userManager.GetUserAsync(User);
            var interests = await _interestService.GetInterestsAsync(user.Id);
            return View(interests);
        }

        [HttpPost]
        public async Task<IActionResult> EditInterests(List<string> updatedInterests)
        {
            var user = await _userManager.GetUserAsync(User);
            await _interestService.UpdateInterestsAsync(user.Id, updatedInterests);
            TempData["SuccessMessage"] = "Saved";
            return RedirectToAction("AllJobs", "Jobs");
        }
    }
}