using System;

namespace GalleryBusiness.Models
{
    public class BorrowRecord
    {
        public int ID { get; set; }

        public int UserID { get; set; }

        public int BookID { get; set; }

        public DateTime BorrowDate { get; set; } = DateTime.Now;

        public DateTime DueDate { get; set; } = DateTime.Now.AddDays(14);

        public bool Returned { get; set; } = false;
    }
}