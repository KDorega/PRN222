using GalleryBusiness;
using GalleryBusiness.Models;
using GalleryRepositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GalleryRepositories.Repositories
{
    public class BookRepository : IBookRepository
    {
        private readonly LibraryDbContext _context;

        public BookRepository(LibraryDbContext context)
        {
            _context = context;
        }

        public List<Book> GetAll()
        {
            return _context.Books.ToList();
        }

        public Book GetById(int id)
        {
            return _context.Books.Find(id);
        }

        public void Add(Book book)
        {
            if (string.IsNullOrWhiteSpace(book.Title) || string.IsNullOrWhiteSpace(book.Author))
            {
                throw new Exception("Book title and author cannot be empty.");
            }

            if (book.Quantity < 0)
            {
                throw new Exception("Book quantity must be ≥ 0.");
            }

            bool isbnExists = _context.Books.Any(b => b.ISBN == book.ISBN);

            if (isbnExists)
            {
                throw new Exception("ISBN must be unique.");
            }

            _context.Books.Add(book);
            _context.SaveChanges();
        }

        public void Update(Book book)
        {
            if (string.IsNullOrWhiteSpace(book.Title) || string.IsNullOrWhiteSpace(book.Author))
            {
                throw new Exception("Book title and author cannot be empty.");
            }

            if (book.Quantity < 0)
            {
                throw new Exception("Book quantity must be ≥ 0.");
            }

            bool isbnExists = _context.Books
                .Any(b => b.ISBN == book.ISBN && b.ID != book.ID);

            if (isbnExists)
            {
                throw new Exception("ISBN must be unique.");
            }

            _context.Books.Update(book);
            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var book = _context.Books.Find(id);
            if (book != null)
            {
                _context.Books.Remove(book);
                _context.SaveChanges();
            }
        }

        public List<Book> Search(string keyword)
        {
            return _context.Books
                .Where(b => b.Title.Contains(keyword) ||
                            b.Author.Contains(keyword) ||
                            b.Category.Contains(keyword))
                .ToList();
        }
    }
}