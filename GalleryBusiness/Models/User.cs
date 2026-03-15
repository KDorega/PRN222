using System;
using System.ComponentModel.DataAnnotations;

namespace GalleryBusiness.Models
{
    public class User
    {
        public int ID { get; set; }

        [Required]
        public string FullName { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }

        public string Role { get; set; } // Admin or Student

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}