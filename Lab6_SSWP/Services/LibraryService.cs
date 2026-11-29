using Lab6_SSWP.Models;
using Microsoft.VisualBasic.FileIO;

namespace Lab6_SSWP.Services;

public class LibraryService
{
    private readonly string booksFile;
    private readonly string usersFile;
    public List<Book> Books { get; } = new();
    public List<User> Users { get; } = new();
    public Dictionary<int, List<Book>> BorrowedBooks { get; } = new();

    public LibraryService(IWebHostEnvironment environment)
    {
        var folder = Path.Combine(environment.ContentRootPath, "Data");
        Directory.CreateDirectory(folder);
        booksFile = Path.Combine(folder, "Books.csv");
        usersFile = Path.Combine(folder, "Users.csv");
        ReadBooks();
        ReadUsers();
    }

    private static IEnumerable<string[]> ReadCsv(string file)
    {
        if (!File.Exists(file)) yield break;
        using var parser = new TextFieldParser(file);
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        while (!parser.EndOfData)
        {
            var fields = parser.ReadFields();
            if (fields != null) yield return fields;
        }
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    public void ReadBooks()
    {
        Books.Clear();
        foreach (var fields in ReadCsv(booksFile))
            if (fields.Length >= 4 && int.TryParse(fields[0], out int id))
                Books.Add(new Book { Id = id, Title = fields[1], Author = fields[2], ISBN = fields[3] });
    }

    public void ReadUsers()
    {
        Users.Clear();
        foreach (var fields in ReadCsv(usersFile))
            if (fields.Length >= 3 && int.TryParse(fields[0], out int id))
                Users.Add(new User { Id = id, Name = fields[1], Email = fields[2] });
    }

    private void SaveBooks() => File.WriteAllLines(booksFile,
        Books.Select(b => $"{b.Id},{Csv(b.Title)},{Csv(b.Author)},{Csv(b.ISBN)}"));
    private void SaveUsers() => File.WriteAllLines(usersFile,
        Users.Select(u => $"{u.Id},{Csv(u.Name)},{Csv(u.Email)}"));

    public void AddBook(string title, string author, string isbn)
    {
        int id = Books.Count == 0 ? 1 : Books.Max(b => b.Id) + 1;
        Books.Add(new Book { Id = id, Title = title, Author = author, ISBN = isbn });
        SaveBooks();
    }
    public void EditBook(int id, string title, string author, string isbn)
    {
        var book = Books.FirstOrDefault(b => b.Id == id);
        if (book == null) return;
        book.Title = title; book.Author = author; book.ISBN = isbn;
        SaveBooks();
    }
    public void DeleteBook(int id)
    {
        var book = Books.FirstOrDefault(b => b.Id == id);
        if (book == null) return;
        Books.Remove(book);
        SaveBooks();
    }
    public void AddUser(string name, string email)
    {
        int id = Users.Count == 0 ? 1 : Users.Max(u => u.Id) + 1;
        Users.Add(new User { Id = id, Name = name, Email = email });
        SaveUsers();
    }
    public void EditUser(int id, string name, string email)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        if (user == null) return;
        user.Name = name; user.Email = email;
        SaveUsers();
    }
    public void DeleteUser(int id)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        if (user == null) return;
        if (BorrowedBooks.TryGetValue(id, out var borrowed) && borrowed.Count > 0)
            throw new InvalidOperationException("Return this user's books before deleting the user.");
        Users.Remove(user);
        BorrowedBooks.Remove(id);
        SaveUsers();
    }
    public void BorrowBook(int userId, int bookId)
    {
        if (!Users.Any(u => u.Id == userId)) throw new InvalidOperationException("Choose a user.");
        var book = Books.FirstOrDefault(b => b.Id == bookId)
            ?? throw new InvalidOperationException("Choose an available book.");
        if (!BorrowedBooks.ContainsKey(userId)) BorrowedBooks[userId] = new();
        BorrowedBooks[userId].Add(book);
        Books.Remove(book);
    }
    public void ReturnBook(int userId, int index)
    {
        if (!BorrowedBooks.TryGetValue(userId, out var list) || index < 0 || index >= list.Count)
            throw new InvalidOperationException("Choose a borrowed book.");
        Books.Add(list[index]);
        list.RemoveAt(index);
        if (list.Count == 0) BorrowedBooks.Remove(userId);
    }
}
