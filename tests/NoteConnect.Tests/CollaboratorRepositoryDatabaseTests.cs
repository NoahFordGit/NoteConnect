using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NoteConnect.Data;
using NoteConnect.Models.Entities;
using NoteConnect.Services;

namespace NoteConnect.Tests;

[TestClass]
public class CollaboratorRepositoryDatabaseTests
{
    private SqliteConnection _connection = null!;
    private ApplicationDbContext _db = null!;
    private CollaboratorRepository _collaborators = null!;
    private NoteRepository _notes = null!;
    private NotebookRepository _notebooks = null!;
    private int _noteId;
    private int _notebookId;

    // "owner" has one notebook containing one note.
    [TestInitialize]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync();
        _db.Users.AddRange(MakeUser("owner"), MakeUser("friend"), MakeUser("stranger"));
        var notebook = new Notebook { NotebookName = "School", UserId = "owner" };
        _db.Notebooks.Add(notebook);
        await _db.SaveChangesAsync();
        var note = new Note { NoteTitle = "Chapter 1", UserId = "owner", NotebookId = notebook.NotebookId };
        _db.Notes.Add(note);
        await _db.SaveChangesAsync();
        _noteId = note.NoteId;
        _notebookId = notebook.NotebookId;
        _collaborators = new CollaboratorRepository(_db);
        _notes = new NoteRepository(_db);
        _notebooks = new NotebookRepository(_db);
        _db.ChangeTracker.Clear();
    }

    [TestCleanup]
    public void CleanUp()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static User MakeUser(string id) => new()
    {
        Id = id,
        UserName = id,
        NormalizedUserName = id.ToUpperInvariant(),
        Email = $"{id}@example.com",
        NormalizedEmail = $"{id}@example.com".ToUpperInvariant()
    };

    private Task<AddCollaboratorResult> ShareNote(string login = "friend") =>
        _collaborators.AddToNoteAsync(_noteId, login, "owner");

    private Task<AddCollaboratorResult> ShareNotebook(string login = "friend") =>
        _collaborators.AddToNotebookAsync(_notebookId, login, "owner");

    [TestMethod]
    [DataRow("friend", AddCollaboratorResult.Added)]
    [DataRow(" Friend@Example.com ", AddCollaboratorResult.Added)]
    [DataRow("nobody", AddCollaboratorResult.UserNotFound)]
    [DataRow("  ", AddCollaboratorResult.UserNotFound)]
    [DataRow("owner", AddCollaboratorResult.IsOwner)]
    public async Task Add_ReturnsExpectedResult(string login, AddCollaboratorResult expected)
    {
        Assert.AreEqual(expected, await ShareNote(login));
        Assert.AreEqual(expected, await ShareNotebook(login));
    }

    [TestMethod]
    public async Task Add_Twice_ReturnsAlreadyAdded()
    {
        await ShareNote();
        await ShareNotebook();

        Assert.AreEqual(AddCollaboratorResult.AlreadyAdded, await ShareNote());
        Assert.AreEqual(AddCollaboratorResult.AlreadyAdded, await ShareNotebook());
    }

    [TestMethod]
    public async Task Add_LoginMatchingTwoAccounts_IsRejected()
    {
        var impostor = MakeUser("impostor");
        impostor.NormalizedEmail = "FRIEND@EXAMPLE.COM";
        _db.Users.Add(impostor);
        await _db.SaveChangesAsync();

        Assert.AreEqual(AddCollaboratorResult.AmbiguousUser, await ShareNote("friend@example.com"));
    }

    [TestMethod]
    public async Task Collaborator_CannotAddOthers()
    {
        await ShareNote();
        await ShareNotebook();

        Assert.AreEqual(AddCollaboratorResult.ItemNotFound, await _collaborators.AddToNoteAsync(_noteId, "stranger", "friend"));
        Assert.AreEqual(AddCollaboratorResult.ItemNotFound, await _collaborators.AddToNotebookAsync(_notebookId, "stranger", "friend"));
    }

    [TestMethod]
    public async Task NoteCollaborator_CanOpenAndEditButNotDelete()
    {
        await ShareNote();

        Assert.AreEqual(1, (await _notes.GetAllAsync("friend")).Count);
        Assert.IsTrue(await _notes.UpdateAsync(_noteId, new Note { NoteTitle = "Edited", Content = "x" }, "friend"));
        Assert.IsFalse(await _notes.DeleteAsync(_noteId, "friend"));
        Assert.AreEqual("Edited", (await _notes.GetByIdAsync(_noteId, "owner"))!.NoteTitle);
        Assert.IsNull(await _notes.GetByIdAsync(_noteId, "stranger"));
    }

    [TestMethod]
    public async Task NoteCollaborator_CannotMoveNoteOrSeeItsNotebook()
    {
        await ShareNote();

        await _notes.UpdateAsync(_noteId, new Note { NoteTitle = "Edited", NotebookId = null }, "friend");

        Assert.AreEqual(_notebookId, (await _notes.GetByIdAsync(_noteId, "owner"))!.NotebookId);
        Assert.IsNull((await _notes.GetByIdAsync(_noteId, "friend"))!.Notebook);
        Assert.IsNull((await _notes.GetAllAsync("friend")).Single().Notebook);
        Assert.IsNull(await _notebooks.GetByIdAsync(_notebookId, "friend"));
    }

    [TestMethod]
    public async Task NotebookCollaborator_CanUseNotebookAndItsNotesButNotDelete()
    {
        await ShareNotebook();

        var notebook = await _notebooks.GetByIdAsync(_notebookId, "friend");
        Assert.AreEqual(1, notebook!.Notes.Count);
        Assert.IsTrue(await _notebooks.ExistsAsync(_notebookId, "friend"));
        Assert.AreEqual("School", (await _notes.GetByIdAsync(_noteId, "friend"))!.Notebook!.NotebookName);
        Assert.IsTrue(await _notebooks.UpdateAsync(_notebookId, new Notebook { NotebookName = "Renamed" }, "friend"));
        Assert.IsFalse(await _notebooks.DeleteAsync(_notebookId, "friend"));
        Assert.IsFalse(await _notes.DeleteAsync(_noteId, "friend"));
        Assert.IsNull(await _notebooks.GetByIdAsync(_notebookId, "stranger"));
    }

    [TestMethod]
    public async Task NotebookOwner_SeesNotesAddedByCollaborator()
    {
        await ShareNotebook();
        await _notes.CreateAsync(new Note { NoteTitle = "From friend", NotebookId = _notebookId }, "friend");

        Assert.AreEqual(2, (await _notebooks.GetByIdAsync(_notebookId, "owner"))!.Notes.Count);
    }

    [TestMethod]
    public async Task Remove_RevokesAccessAndUnfilesTheirNotes()
    {
        await ShareNote();
        await ShareNotebook();
        await _notes.CreateAsync(new Note { NoteTitle = "From friend", NotebookId = _notebookId }, "friend");

        Assert.IsTrue(await _collaborators.RemoveFromNoteAsync(_noteId, "friend", "owner"));
        Assert.IsTrue(await _collaborators.RemoveFromNotebookAsync(_notebookId, "friend", "owner"));

        Assert.IsNull(await _notes.GetByIdAsync(_noteId, "friend"));
        Assert.IsNull(await _notebooks.GetByIdAsync(_notebookId, "friend"));
        Assert.IsNull((await _notes.GetAllAsync("friend")).Single().NotebookId);
        Assert.AreEqual(1, (await _notebooks.GetByIdAsync(_notebookId, "owner"))!.Notes.Count);
    }

    [TestMethod]
    public async Task Collaborator_CanLeaveButNotRemoveOthers()
    {
        await ShareNote();
        await ShareNote("stranger");

        Assert.IsFalse(await _collaborators.RemoveFromNoteAsync(_noteId, "stranger", "friend"));
        Assert.IsTrue(await _collaborators.RemoveFromNoteAsync(_noteId, null, "friend"));
        Assert.IsNull(await _notes.GetByIdAsync(_noteId, "friend"));
        Assert.IsNotNull(await _notes.GetByIdAsync(_noteId, "stranger"));
    }

    [TestMethod]
    public async Task DeletingUserNoteOrNotebook_DeletesCollaboratorRows()
    {
        await ShareNote();
        await ShareNotebook();
        await ShareNote("stranger");
        await ShareNotebook("stranger");
        _db.ChangeTracker.Clear();

        _db.Users.Remove(await _db.Users.SingleAsync(u => u.Id == "stranger"));
        await _db.SaveChangesAsync();
        Assert.AreEqual(1, await _db.NoteCollaborators.CountAsync());
        Assert.AreEqual(1, await _db.NotebookCollaborators.CountAsync());

        _db.ChangeTracker.Clear();
        Assert.IsTrue(await _notes.DeleteAsync(_noteId, "owner"));
        Assert.IsTrue(await _notebooks.DeleteAsync(_notebookId, "owner"));
        Assert.AreEqual(0, await _db.NoteCollaborators.CountAsync());
        Assert.AreEqual(0, await _db.NotebookCollaborators.CountAsync());
    }
}
