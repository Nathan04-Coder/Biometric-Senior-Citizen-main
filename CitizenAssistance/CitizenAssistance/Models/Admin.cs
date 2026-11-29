using System;
using System.ComponentModel.DataAnnotations;

namespace CitizenAssistance.Models
{
    public class Admin
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Username")]
        public string Username { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string PasswordHash { get; set; }

        public DateTime? CreatedAt { get; set; }
    }
}
