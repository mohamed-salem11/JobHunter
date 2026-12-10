using JobHunter.Domain.Entities;
using JobHunter.Domain.Interfaces;
using JobHunter.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace JobHunter.Application.Services
{
    public class UserManagementService
    {
        private readonly IUserManagementRepository _userRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public UserManagementService(IUserManagementRepository userRepository, UserManager<ApplicationUser> userManager)
        {
            _userRepository = userRepository;
            _userManager = userManager;
        }

        public async Task<List<UserWithRolesViewModel>> GetUsersWithRolesAsync()
        {
            var users = await _userRepository.GetAllUsersAsync();
            var model = new List<UserWithRolesViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                model.Add(new UserWithRolesViewModel
                {
                    User = user,
                    Roles = roles
                });
            }

            return model;
        }

        public async Task MakeAdminAsync(string userId)
        {
            var user = await _userRepository.GetUserByIdAsync(userId);
            if (user != null)
            {
                await _userManager.AddToRoleAsync(user, "Admin");
            }
        }

        public async Task UpdateRolesAsync(string[] admins)
        {
            var users = await _userRepository.GetAllUsersAsync();

            foreach (var user in users)
            {
                var isAdmin = admins.Contains(user.Id);

                if (isAdmin && !await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    await _userManager.AddToRoleAsync(user, "Admin");
                }
                else if (!isAdmin && await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    if (!await _userManager.IsInRoleAsync(user, "SuperAdmin"))
                    {
                        await _userManager.RemoveFromRoleAsync(user, "Admin");
                    }
                }
            }
        }

        public async Task RemoveAdminAsync(string userId)
        {
            var user = await _userRepository.GetUserByIdAsync(userId);
            if (user != null && !await _userManager.IsInRoleAsync(user, "SuperAdmin"))
            {
                await _userManager.RemoveFromRoleAsync(user, "Admin");
            }
        }
    }
}