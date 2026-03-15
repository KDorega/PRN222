using GalleryBusiness;
using GalleryBusiness.Models;
using GalleryRepositories.Interfaces;

namespace GalleryRepositories.Repositories
{
    public class BorrowRepository : IBorrowRepository
    {
        private readonly LibraryDbContext _context;

        public BorrowRepository(LibraryDbContext context)
        {
            _context = context;
        }

        public void Add(BorrowRecord record)
        {
            _context.BorrowRecords.Add(record);
            _context.SaveChanges();
        }
    }
}