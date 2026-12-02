namespace NoteConnect.Models.Entities;

// Gives a user other than the owner access to a note.
public class NoteCollaborator
{
    public int NoteId { get; set; }

    public Note? Note { get; set; }

    public string UserId { get; set; } = string.Empty;

    public User? User { get; set; }
}
