using GalleryBusiness.Models;

namespace GalleryRepositories.Interfaces
{
    public interface IUserRepository
    {
        User Login(string email, string password);

        User GetByEmail(string email);
    }
}