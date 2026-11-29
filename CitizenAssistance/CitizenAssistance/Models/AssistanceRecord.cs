using System;
using System.ComponentModel.DataAnnotations;

namespace CitizenAssistance.Models
{
    public class AssistanceRecord
    {
        public int RecordId { get; set; }

        [Required]
        public int SeniorId { get; set; }

        [Required]
        [Display(Name = "Amount")]
        [DataType(DataType.Currency)]
        public decimal Amount { get; set; }

        [Required]
        [Display(Name = "Date of Claim")]
        [DataType(DataType.DateTime)]
        public DateTime DateOfClaim { get; set; }

        [Display(Name = "Claimed At")]
        [DataType(DataType.DateTime)]
        public DateTime? ClaimedAt { get; set; }

        [Required]
        [Display(Name = "Status")]
        public string Status { get; set; } // "Pending" or "Received"

        // Navigation property
        public virtual Senior Senior { get; set; }
    }
}
