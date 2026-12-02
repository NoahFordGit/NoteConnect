using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoteConnect.Services;

namespace NoteConnect.Controllers;

[Authorize]
public class CollaboratorsController(ICollaboratorRepository collaborators) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // POST: Collaborators/AddToNote/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToNote(int id, string? login) =>
        AddResult(await collaborators.AddToNoteAsync(id, login ?? string.Empty, CurrentUserId), "Notes", id);

    // POST: Collaborators/AddToNotebook/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToNotebook(int id, string? login) =>
        AddResult(await collaborators.AddToNotebookAsync(id, login ?? string.Empty, CurrentUserId), "Notebooks", id);

    // POST: Collaborators/RemoveFromNote/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFromNote(int id, string? userName) =>
        RemoveResult(await collaborators.RemoveFromNoteAsync(id, userName, CurrentUserId), "Notes", id, userName);

    // POST: Collaborators/RemoveFromNotebook/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFromNotebook(int id, string? userName) =>
        RemoveResult(await collaborators.RemoveFromNotebookAsync(id, userName, CurrentUserId), "Notebooks", id, userName);

    private IActionResult AddResult(AddCollaboratorResult result, string controller, int id)
    {
        if (result == AddCollaboratorResult.ItemNotFound)
            return NotFound();

        if (result == AddCollaboratorResult.Added)
            TempData["CollaboratorMessage"] = "Collaborator added.";
        else
            TempData["CollaboratorError"] = result switch
            {
                AddCollaboratorResult.AmbiguousUser => "More than one account matches that. Try their username or email instead.",
                AddCollaboratorResult.IsOwner => "You already own this.",
                AddCollaboratorResult.AlreadyAdded => "That user is already a collaborator.",
                _ => "No user was found with that email or username."
            };

        return RedirectToAction("Details", controller, new { id });
    }

    private IActionResult RemoveResult(bool removed, string controller, int id, string? userName)
    {
        if (!removed)
            return NotFound();

        // Someone who just left may no longer be able to open the details page.
        if (userName is null)
            return RedirectToAction("Index", controller);

        TempData["CollaboratorMessage"] = "Collaborator removed.";
        return RedirectToAction("Details", controller, new { id });
    }
}
