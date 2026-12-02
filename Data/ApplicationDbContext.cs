using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NoteConnect.Models.Entities;

namespace NoteConnect.Data;

public class ApplicationDbContext : IdentityDbContext<User>
{
       public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
        
    }
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Notebook> Notebooks => Set<Notebook>();
    public DbSet<NoteCollaborator> NoteCollaborators => Set<NoteCollaborator>();
    public DbSet<NotebookCollaborator> NotebookCollaborators => Set<NotebookCollaborator>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Note>()
            .HasOne(note => note.Notebook)
            .WithMany(notebook => notebook.Notes)
            .HasForeignKey(note => note.NotebookId)
            .OnDelete(DeleteBehavior.SetNull);

        // Deleting a note, notebook, or user also deletes its collaborator rows.
        builder.Entity<NoteCollaborator>().HasKey(c => new { c.NoteId, c.UserId });
        builder.Entity<NotebookCollaborator>().HasKey(c => new { c.NotebookId, c.UserId });
    }
}