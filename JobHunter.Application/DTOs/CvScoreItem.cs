using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobHunter.Application.DTOs
{
    public class CvScoreItem
    {
        public string ApplicantName { get; set; } = "";
        public string ResumeFilePath { get; set; } = "";
        public double Score { get; set; } = 0;
    }
}
