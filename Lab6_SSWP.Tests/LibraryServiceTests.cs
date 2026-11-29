
using Lab6_SSWP.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Lab6_SSWP.Tests;

[TestClass]
public class LibraryServiceTests
{
    private sealed class TestFolder : IDisposable
    {
        public string PathName { get; } = Path.Combine(Path.GetTempPath(), "Lab6_SSWP_" + Guid.NewGuid());

        public TestFolder() => Directory.CreateDirectory(System.IO.Path.Combine(PathName, "Data"));

        public LibraryService CreateService() => new(new TestEnvironment(PathName));

        public string BooksFile => System.IO.Path.Combine(PathName, "Data", "Books.csv");
        public string UsersFile => System.IO.Path.Combine(PathName, "Data", "Users.csv");

        public void Dispose() => Directory.Delete(PathName, true);
    }

    private sealed class TestEnvironment(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Lab6_SSWP";
        public string EnvironmentName { get; set; } = "Development";
        public string WebRootPath { get; set; } = root;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [TestMethod]
    public void ReadBooks_LoadsBooksFromCsv()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.BooksFile, "1,\"Dune\",\"Frank Herbert\",\"123\"\n");
        var service = folder.CreateService();
        service.ReadBooks();
        Assert.AreEqual(1, service.Books.Count);
        Assert.AreEqual("Wrong Title", service.Books[0].Title);
    }

    [TestMethod]
    public void ReadBooks_EmptyFile_ReturnsNoBooks()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.BooksFile, "");
        var service = folder.CreateService();
        service.ReadBooks();
        Assert.AreEqual(0, service.Books.Count);
    }

    [TestMethod]
    public void ReadBooks_SkipsInvalidRows()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.BooksFile, "bad,Title,Author,ISBN\n1,Good,Author,123\n2,Missing\n");
        var service = folder.CreateService();
        Assert.AreEqual(1, service.Books.Count);
        Assert.AreEqual("Good", service.Books[0].Title);
    }

    [TestMethod]
    public void AddBook_SavesBookToCsv()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddBook("Dune", "Frank Herbert", "123");
        Assert.AreEqual(1, service.Books.Count);
        StringAssert.Contains(File.ReadAllText(folder.BooksFile), "Dune");
        Assert.AreEqual(1, folder.CreateService().Books.Count);
    }

    [TestMethod]
    public void AddBook_AssignsNextId()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.BooksFile, "4,First,Writer,111\n");
        var service = folder.CreateService();
        service.AddBook("Second", "Writer", "222");
        Assert.AreEqual(5, service.Books.Last().Id);
    }

    [TestMethod]
    public void AddBook_HandlesCommasAndQuotes()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddBook("A, B", "The \"Writer\"", "123");
        var reloaded = folder.CreateService();
        Assert.AreEqual("A, B", reloaded.Books.Single().Title);
        Assert.AreEqual("The \"Writer\"", reloaded.Books.Single().Author);
    }

    [TestMethod]
    public void EditBook_UpdatesAndSavesBook()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddBook("Old", "Author", "123");
        service.EditBook(1, "New", "Other", "456");
        Assert.AreEqual("New", folder.CreateService().Books.Single().Title);
        Assert.AreEqual("456", service.Books.Single().ISBN);
    }

    [TestMethod]
    public void EditBook_UnknownId_DoesNothing()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddBook("Original", "Author", "123");
        service.EditBook(999, "Changed", "Other", "456");
        Assert.AreEqual("Original", folder.CreateService().Books.Single().Title);
    }

    [TestMethod]
    public void DeleteBook_RemovesBookFromCsv()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddBook("Book", "Author", "123");
        service.DeleteBook(1);
        Assert.AreEqual(0, service.Books.Count);
        Assert.AreEqual(0, folder.CreateService().Books.Count);
    }

    [TestMethod]
    public void DeleteBook_UnknownId_DoesNothing()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddBook("Book", "Author", "123");
        service.DeleteBook(999);
        Assert.AreEqual(1, service.Books.Count);
    }

    [TestMethod]
    public void ReadUsers_LoadsUsersFromCsv()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.UsersFile, "1,Sam,sam@example.com\n");
        var service = folder.CreateService();
        service.ReadUsers();
        Assert.AreEqual(1, service.Users.Count);
        Assert.AreEqual("Sam", service.Users[0].Name);
    }

    [TestMethod]
    public void ReadUsers_EmptyFile_ReturnsNoUsers()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.UsersFile, "");
        var service = folder.CreateService();
        Assert.AreEqual(0, service.Users.Count);
    }

    [TestMethod]
    public void ReadUsers_SkipsInvalidRows()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.UsersFile, "bad,Sam,sam@example.com\n1,Amy,amy@example.com\n2,Missing\n");
        var service = folder.CreateService();
        Assert.AreEqual(1, service.Users.Count);
        Assert.AreEqual("Amy", service.Users.Single().Name);
    }

    [TestMethod]
    public void AddUser_SavesUserToCsv()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddUser("Sam", "sam@example.com");
        Assert.AreEqual(1, service.Users.Count);
        Assert.AreEqual("Sam", folder.CreateService().Users.Single().Name);
    }

    [TestMethod]
    public void AddUser_AssignsNextId()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.UsersFile, "7,Sam,sam@example.com\n");
        var service = folder.CreateService();
        service.AddUser("Amy", "amy@example.com");
        Assert.AreEqual(8, service.Users.Last().Id);
    }

    [TestMethod]
    public void EditUser_UpdatesAndSavesUser()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddUser("Sam", "sam@example.com");
        service.EditUser(1, "Amy", "amy@example.com");
        Assert.AreEqual("Amy", folder.CreateService().Users.Single().Name);
    }

    [TestMethod]
    public void EditUser_UnknownId_DoesNothing()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddUser("Sam", "sam@example.com");
        service.EditUser(999, "Amy", "amy@example.com");
        Assert.AreEqual("Sam", service.Users.Single().Name);
    }

    [TestMethod]
    public void DeleteUser_RemovesUserFromCsv()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddUser("Sam", "sam@example.com");
        service.DeleteUser(1);
        Assert.AreEqual(0, folder.CreateService().Users.Count);
    }

    [TestMethod]
    public void DeleteUser_UnknownId_DoesNothing()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddUser("Sam", "sam@example.com");
        service.DeleteUser(999);
        Assert.AreEqual(1, service.Users.Count);
    }

    [TestMethod]
    public void DeleteUser_WithBorrowedBook_Throws()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddUser("Sam", "sam@example.com");
        service.AddBook("Dune", "Author", "123");
        service.BorrowBook(1, 1);
        Assert.ThrowsException<InvalidOperationException>(() => service.DeleteUser(1));
        Assert.AreEqual(1, service.Users.Count);
    }

    [TestMethod]
    public void BorrowBook_UnknownUser_Throws()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddBook("Dune", "Author", "123");
        Assert.ThrowsException<InvalidOperationException>(() => service.BorrowBook(999, 1));
    }

    [TestMethod]
    public void BorrowBook_UnknownBook_Throws()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddUser("Sam", "sam@example.com");
        Assert.ThrowsException<InvalidOperationException>(() => service.BorrowBook(1, 999));
    }

    [TestMethod]
    public void BorrowAndReturnBook_UpdatesLists()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        service.AddUser("Sam", "sam@example.com");
        service.AddBook("Dune", "Author", "123");
        service.BorrowBook(1, 1);
        Assert.AreEqual(0, service.Books.Count);
        Assert.AreEqual(1, service.BorrowedBooks[1].Count);
        service.ReturnBook(1, 0);
        Assert.AreEqual(1, service.Books.Count);
        Assert.AreEqual(0, service.BorrowedBooks.Count);
    }

    [TestMethod]
    public void ReturnBook_InvalidIndex_Throws()
    {
        using var folder = new TestFolder();
        var service = folder.CreateService();
        Assert.ThrowsException<InvalidOperationException>(() => service.ReturnBook(1, 0));
    }
}
