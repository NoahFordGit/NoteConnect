namespace NoteConnect.Models.Entities;

// Gives a user other than the owner access to a notebook and the notes inside it.
public class NotebookCollaborator
{
    public int NotebookId { get; set; }

    public Notebook? Notebook { get; set; }

    public string UserId { get; set; } = string.Empty;

    public User? User { get; set; }
}
