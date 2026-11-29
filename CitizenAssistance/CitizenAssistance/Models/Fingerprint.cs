using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CitizenAssistance.Models
{
    public class Fingerprint
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int SeniorId { get; set; }

        [Required]
        [Column("FingerprintTemplate")]
        public byte[] FingerprintTemplate { get; set; }

        [Display(Name = "Enrolled At")]
        [Column("EnrolledAt")]
        public DateTime EnrolledAt { get; set; }

        // Navigation property
        public virtual Senior Senior { get; set; }
    }
}
