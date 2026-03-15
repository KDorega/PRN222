using Microsoft.EntityFrameworkCore;
using GalleryBusiness.Models;

namespace GalleryBusiness
{
    public class LibraryDbContext : DbContext
    {
        public LibraryDbContext(DbContextOptions<LibraryDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }

        public DbSet<Book> Books { get; set; }

        public DbSet<BorrowRecord> BorrowRecords { get; set; }

        public DbSet<Session> Sessions { get; set; }
    }
}