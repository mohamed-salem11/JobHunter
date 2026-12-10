using JobHunter.Domain.Entities;
using JobHunter.Domain.Interfaces;

namespace JobHunter.Application.Services
{
    public class JobService
    {
        private readonly IJobRepository _jobRepository;

        public JobService(IJobRepository jobRepository)
        {
            _jobRepository = jobRepository;
        }

        public async Task<List<Job>> GetAllJobsAsync()
            => await _jobRepository.GetAllAsync();

        public async Task<Job?> GetJobByIdAsync(int id)
            => await _jobRepository.GetByIdAsync(id);

        public async Task<List<Job>> GetMyJobsAsync(string userId)
            => await _jobRepository.GetByUserIdAsync(userId);

        public async Task CreateJobAsync(Job job)
            => await _jobRepository.AddAsync(job);

        public async Task UpdateJobAsync(Job job)
            => await _jobRepository.UpdateAsync(job);

        public async Task DeleteJobAsync(int id)
            => await _jobRepository.DeleteAsync(id);

        public async Task<bool> JobExistsAsync(int id)
            => await _jobRepository.ExistsAsync(id);
    }
}