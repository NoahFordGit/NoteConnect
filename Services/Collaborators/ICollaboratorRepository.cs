namespace NoteConnect.Services;

public enum AddCollaboratorResult
{
    Added,
    ItemNotFound,
    UserNotFound,
    AmbiguousUser,
    IsOwner,
    AlreadyAdded
}

public interface ICollaboratorRepository
{
    // Only the owner can add collaborators. The login is a username or email.
    Task<AddCollaboratorResult> AddToNoteAsync(int noteId, string login, string ownerId);
    Task<AddCollaboratorResult> AddToNotebookAsync(int notebookId, string login, string ownerId);

    // Only the owner can remove someone by username. A null username means the current user is leaving.
    Task<bool> RemoveFromNoteAsync(int noteId, string? userName, string currentUserId);
    Task<bool> RemoveFromNotebookAsync(int notebookId, string? userName, string currentUserId);
}
