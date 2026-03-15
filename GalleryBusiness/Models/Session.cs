using System;

namespace GalleryBusiness.Models
{
    public class Session
    {
        public string SessionID { get; set; }

        public int UserID { get; set; }

        public string Role { get; set; }

        public DateTime ExpiresAt { get; set; }
    }
}