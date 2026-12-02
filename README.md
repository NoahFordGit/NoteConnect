# NoteConnect

NoteConnect is a collaborative note-taking platform for students, by students, built with ASP.NET Core MVC, Entity Framework Core, and SQLite. Users write rich text notes, organize them into notebooks, and share both with other users.

## Features

### Notes
* Create, view, edit and delete notes
* Rich text editor with headings, text styles, lists, quotes, code blocks and links
* Keep a note unfiled or store it in a notebook

### Notebooks
* Create, view, edit and delete notebooks
* Each notebook has a name and an optional description
* Deleting a notebook keeps its notes and makes them unfiled

### Collaborators
* Add other users to a note or notebook by email or username
* Collaborators can view and edit, while only the owner can delete or manage collaborators
* Sharing a notebook shares every note inside it
* Collaborators can leave at any time, and the notes they wrote stay theirs

### Accounts
* Register and log in with an email and password, or sign in with Google
* Profile page to view and edit account details or delete the account

## Tech Stack

### Frontend
* **ASP.NET Core MVC** - Controllers and Razor views
* **Bootstrap** - Responsive layout with a dark theme
* **Quill** - Rich text editor for notes
* **CSS3** - Custom styles (`site.css`)

### Backend
* **C# / .NET 10** - Application language and runtime
* **ASP.NET Core Identity** - Accounts, hashed passwords and Google sign-in
* **Entity Framework Core** - Code-first models and migrations
* **HtmlSanitizer** - Cleans note content before it is displayed

### Database
* **SQLite** - Relational database stored in `Data/AppDb.db`

### Testing and Tools
* **MSTest** - Automated tests for controllers, models and repositories
* **Git / GitHub** - Feature branches and version control

## Architecture

Controllers handle requests and pass view models to the Razor views. All note, notebook and collaborator data goes through repositories.

```text
┌──────────────────────┐
│       Browser        │
│ Razor pages + Quill  │
└──────────┬───────────┘
           │
           │ HTTP
           ▼
┌──────────────────────┐
│   MVC Controllers    │
│    + View Models     │
└──────────┬───────────┘
           │
           │ Repository interfaces
           ▼
┌──────────────────────┐
│     Repositories     │
└──────────┬───────────┘
           │
           │ Entity Framework Core
           ▼
┌──────────────────────┐
│        SQLite        │
│       Database       │
└──────────────────────┘
```

| Folder | Purpose |
|---|---|
| `Controllers` | Handle requests for notes, notebooks, collaborators and users |
| `Models/Entities` | Database entities |
| `ViewModels` | Data passed between controllers and views |
| `Services` | Repository interfaces and implementations |
| `Data` | Database context and migrations |
| `Views` | Razor views |
| `Areas/Identity` | Google sign-in page |
| `tests/NoteConnect.Tests` | MSTest project |

## Running Locally

### Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* The EF Core tools: `dotnet tool install --global dotnet-ef`

### 1. Clone the repository

```bash
git clone https://github.com/NoahFordGit/NoteConnect.git
cd NoteConnect
```

### 2. Set the Google sign-in values (one time per machine)

The Google client ID and secret are **not** in the repo. Each person keeps their own copy in .NET
[user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), which are
stored outside the project folder and never committed.

```bash
dotnet user-secrets set "Authentication:Google:ClientId" "YOUR_CLIENT_ID"
dotnet user-secrets set "Authentication:Google:ClientSecret" "YOUR_CLIENT_SECRET"
```

Create the client in the [Google Cloud Console](https://console.cloud.google.com/auth/clients) as a
**Web application** with this redirect URI:

```text
https://localhost:5248/signin-google
```

> **Don't need Google sign-in?** Use `placeholder` for both values. The rest of the app still works.

### 3. Create the database

```bash
dotnet ef database update
```

Run this again after pulling changes that add migrations.

### 4. Run the app

```bash
dotnet dev-certs https --trust
dotnet run --launch-profile https --urls "https://localhost:5248"
```

Open `https://localhost:5248` and register an account.

### 5. Run the tests

```bash
dotnet test tests/NoteConnect.Tests
```

The tests don't need user secrets or a database file.

## Authors

* Noah Ford
* Brock Morell
* Olivia Smith
* Zach Steward
* Jayden Taylor

<sub>Made for ETSU CSCI-4250 (Software Engineering 1)</sub>
