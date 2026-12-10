using JobHunter.Domain.Interfaces;

namespace JobHunter.Application.Services
{
    public class UserInterestService
    {
        private readonly IUserInterestRepository _repo;

        public UserInterestService(IUserInterestRepository repo)
        {
            _repo = repo;
        }

        public async Task<List<string>> GetInterestsAsync(string userId)
            => await _repo.GetInterestsByUserIdAsync(userId);

        public async Task SetupInterestsAsync(string userId, List<string> interests)
        {
            var filtered = interests
                .Where(i => !string.IsNullOrWhiteSpace(i))
                .Take(3)
                .ToList();

            await _repo.AddRangeAsync(userId, filtered);
        }

        public async Task UpdateInterestsAsync(string userId, List<string> interests)
        {
            var filtered = interests
                .Where(i => !string.IsNullOrWhiteSpace(i))
                .Take(3)
                .ToList();

            await _repo.ReplaceAllAsync(userId, filtered);
        }
    }
}