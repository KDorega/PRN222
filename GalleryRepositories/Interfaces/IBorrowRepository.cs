using GalleryBusiness.Models;

namespace GalleryRepositories.Interfaces
{
    public interface IBorrowRepository
    {
        void Add(BorrowRecord record);
    }
}