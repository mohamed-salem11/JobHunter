using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema; 
namespace JobHunter.Domain.Entities
{
    public class Report
    {
        public int Id { get; set; }
         
        [Required]
        public string Description { get; set; } 

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsResolved { get; set; } = false;  
 
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public int JobId { get; set; }

        [ForeignKey("JobId")]
        public Job Job { get; set; }
    }
}
