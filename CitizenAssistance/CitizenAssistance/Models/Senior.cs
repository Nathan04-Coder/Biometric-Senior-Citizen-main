using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CitizenAssistance.Models
{
    public class Senior
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Senior ID Number")]
        public string SeniorIdNumber { get; set; }

        [Required]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Display(Name = "Date of Birth")]
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [Display(Name = "Age")]
        public int? Age { get; set; }

        [Display(Name = "Address")]
        public string Address { get; set; }

        [Display(Name = "Contact Number")]
        [Phone]
        public string ContactNumber { get; set; }

        [Display(Name = "Voter's ID")]
        public string VotersIdPath { get; set; }

        [Display(Name = "Registered At")]
        public DateTime RegisteredAt { get; set; }

        // Navigation properties
        public virtual List<Fingerprint> Fingerprints { get; set; }
        public virtual List<AssistanceRecord> AssistanceRecords { get; set; }

        // Property for fingerprint status (can be set manually or computed from collection)
        public bool HasFingerprint { get; set; }

        public Senior()
        {
            Fingerprints = new List<Fingerprint>();
            AssistanceRecords = new List<AssistanceRecord>();
        }
    }
}
