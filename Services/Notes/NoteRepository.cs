using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NoteConnect.Data;
using NoteConnect.Models.Entities;

namespace NoteConnect.Services;

public class NoteRepository(ApplicationDbContext context) : INoteRepository
{
    // Owners, the note's collaborators, and anyone with access to its notebook.
    private static Expression<Func<Note, bool>> CanAccess(string userId) => n =>
        n.UserId == userId ||
        n.Collaborators.Any(c => c.UserId == userId) ||
        (n.Notebook != null &&
            (n.Notebook.UserId == userId || n.Notebook.Collaborators.Any(c => c.UserId == userId)));

    public async Task<List<Note>> GetAllAsync(string userId)
    {
        var notes = await context.Notes
            .AsNoTracking()
            .Include(n => n.Notebook)
            .ThenInclude(n => n!.Collaborators.Where(c => c.UserId == userId))
            .Where(CanAccess(userId))
            .OrderByDescending(n => n.DateCreated)
            .ThenByDescending(n => n.NoteId)
            .ToListAsync();

        foreach (var note in notes)
            HidePrivateNotebook(note, userId);
        return notes;
    }

    public async Task<Note?> GetByIdAsync(int noteId, string userId)
    {
        var note = await context.Notes
            .AsNoTracking()
            .Include(n => n.Notebook)
            .ThenInclude(n => n!.Collaborators.Where(c => c.UserId == userId))
            .Include(n => n.Collaborators)
            .ThenInclude(c => c.User)
            .Where(CanAccess(userId))
            .SingleOrDefaultAsync(n => n.NoteId == noteId);

        if (note is not null)
            HidePrivateNotebook(note, userId);
        return note;
    }

    // Sharing one note must not reveal the notebook it is stored in.
    private static void HidePrivateNotebook(Note note, string userId)
    {
        if (note.Notebook is not null && note.Notebook.UserId != userId && note.Notebook.Collaborators.Count == 0)
            note.Notebook = null;
    }

    public async Task CreateAsync(Note note, string userId)
    {
        // Copy only editable fields; generate identity, owner, and timestamp server-side.
        context.Notes.Add(new Note
        {
            NoteTitle = note.NoteTitle.Trim(),
            Content = note.Content,
            NotebookId = note.NotebookId,
            UserId = userId,
            DateCreated = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(int noteId, Note input, string userId)
    {
        var note = await context.Notes
            .Where(CanAccess(userId))
            .SingleOrDefaultAsync(n => n.NoteId == noteId);

        if (note is null)
            return false;

        note.NoteTitle = input.NoteTitle.Trim();
        note.Content = input.Content;
        // Collaborators can edit a note, but only its owner can move it.
        if (note.UserId == userId)
            note.NotebookId = input.NotebookId;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int noteId, string userId)
    {
        var note = await context.Notes
            .SingleOrDefaultAsync(n => n.NoteId == noteId && n.UserId == userId);

        if (note is null)
            return false;

        context.Notes.Remove(note);
        await context.SaveChangesAsync();
        return true;
    }
}
