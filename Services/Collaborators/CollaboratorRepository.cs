using Microsoft.EntityFrameworkCore;
using NoteConnect.Data;
using NoteConnect.Models.Entities;

namespace NoteConnect.Services;

public class CollaboratorRepository(ApplicationDbContext context) : ICollaboratorRepository
{
    public async Task<AddCollaboratorResult> AddToNoteAsync(int noteId, string login, string ownerId)
    {
        if (!await context.Notes.AnyAsync(n => n.NoteId == noteId && n.UserId == ownerId))
            return AddCollaboratorResult.ItemNotFound;

        var (userId, error) = await FindUserIdAsync(login, ownerId);
        if (userId is null)
            return error;

        if (await context.NoteCollaborators.AnyAsync(c => c.NoteId == noteId && c.UserId == userId))
            return AddCollaboratorResult.AlreadyAdded;

        context.NoteCollaborators.Add(new NoteCollaborator { NoteId = noteId, UserId = userId });
        await context.SaveChangesAsync();
        return AddCollaboratorResult.Added;
    }

    public async Task<AddCollaboratorResult> AddToNotebookAsync(int notebookId, string login, string ownerId)
    {
        if (!await context.Notebooks.AnyAsync(n => n.NotebookId == notebookId && n.UserId == ownerId))
            return AddCollaboratorResult.ItemNotFound;

        var (userId, error) = await FindUserIdAsync(login, ownerId);
        if (userId is null)
            return error;

        if (await context.NotebookCollaborators.AnyAsync(c => c.NotebookId == notebookId && c.UserId == userId))
            return AddCollaboratorResult.AlreadyAdded;

        context.NotebookCollaborators.Add(new NotebookCollaborator { NotebookId = notebookId, UserId = userId });
        await context.SaveChangesAsync();
        return AddCollaboratorResult.Added;
    }

    public async Task<bool> RemoveFromNoteAsync(int noteId, string? userName, string currentUserId)
    {
        var collaborator = await context.NoteCollaborators
            .SingleOrDefaultAsync(c => c.NoteId == noteId &&
                (userName == null
                    ? c.UserId == currentUserId
                    : c.User!.UserName == userName && c.Note!.UserId == currentUserId));

        if (collaborator is null)
            return false;

        context.NoteCollaborators.Remove(collaborator);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveFromNotebookAsync(int notebookId, string? userName, string currentUserId)
    {
        var collaborator = await context.NotebookCollaborators
            .SingleOrDefaultAsync(c => c.NotebookId == notebookId &&
                (userName == null
                    ? c.UserId == currentUserId
                    : c.User!.UserName == userName && c.Notebook!.UserId == currentUserId));

        if (collaborator is null)
            return false;

        // Notes the collaborator wrote stay theirs, so they become unfiled.
        var ownNotes = await context.Notes
            .Where(n => n.NotebookId == notebookId && n.UserId == collaborator.UserId)
            .ToListAsync();
        foreach (var note in ownNotes)
            note.NotebookId = null;

        context.NotebookCollaborators.Remove(collaborator);
        await context.SaveChangesAsync();
        return true;
    }

    private async Task<(string? UserId, AddCollaboratorResult Error)> FindUserIdAsync(string login, string ownerId)
    {
        var normalized = login.Trim().ToUpperInvariant();
        if (normalized.Length == 0)
            return (null, AddCollaboratorResult.UserNotFound);

        // Emails are not unique in this project, so never guess between two accounts.
        var matches = await context.Users
            .Where(u => u.NormalizedUserName == normalized || u.NormalizedEmail == normalized)
            .Select(u => u.Id)
            .Take(2)
            .ToListAsync();

        if (matches.Count == 0)
            return (null, AddCollaboratorResult.UserNotFound);
        if (matches.Count > 1)
            return (null, AddCollaboratorResult.AmbiguousUser);
        if (matches[0] == ownerId)
            return (null, AddCollaboratorResult.IsOwner);

        return (matches[0], AddCollaboratorResult.Added);
    }
}
