namespace NoteConnect.ViewModels
{
    // Used by the shared _Collaborators partial
    public class CollaboratorsViewModel
    {
        public int ItemId {get; set;}

        // "Note" or "Notebook"
        public string ItemType {get; set;} = string.Empty;

        // True when the signed-in user is the owner
        public bool IsOwner {get; set;}

        public List<CollaboratorViewModel> Collaborators {get; set;} = new();
    } // End class

    public class CollaboratorViewModel
    {
        public string UserName {get; set;} = string.Empty;

        public string FullName {get; set;} = string.Empty;

        public bool IsCurrentUser {get; set;}
    } // End class
} // End namespace
