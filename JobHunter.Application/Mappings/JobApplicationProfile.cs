using AutoMapper;
using JobHunter.Application.DTOs;
using JobHunter.Domain.Entities;
using System;
namespace JobHunter.Application.Mappings
{
    public class JobApplicationProfile : Profile
    {
        public JobApplicationProfile()
        {
            CreateMap<JobApplication, CvScoreItem>()
                .ForMember(dest => dest.ApplicantName, opt => opt.MapFrom(src => src.Applicant.FullName))
                .ForMember(dest => dest.ResumeFilePath, opt => opt.MapFrom(src => src.ResumeFilePath));
        }

    }
}
