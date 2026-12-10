using System;
using Microsoft.AspNetCore.Identity;
namespace JobHunter.Domain.Entities
{
    public class ApplicationUser: IdentityUser
    {
 
        public string? FullName {  get; set; }
        public virtual ICollection<UserInterest> Interests { get; set; } = new List<UserInterest>();

    }
}
