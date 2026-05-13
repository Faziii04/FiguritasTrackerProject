# Figuritas Tracker — Architecture & Implementation Plan

## Overview

A WPF (.NET 10) desktop application to track FIFA World Cup 2026 sticker/figurita collection. Users can manage which stickers they own, which are repeated, and which are still missing. Data is persisted in a PostgreSQL database hosted on Supabase.

---

## Architecture

### Technology Stack
- **Framework**: .NET 10 WPF (Windows-only)
- **Database**: PostgreSQL 15+ (Supabase)
- **ORM/Data Access**: Npgsql 9.0.5 (raw ADO.NET)
- **Pattern**: Simple code-behind with a service layer (no MVVM framework — keeps it lightweight)

### Project Structure (already scaffolded)

```
FiguritasProject/
├── App.xaml / App.xaml.cs          # Application entry point
├── MainWindow.xaml / .cs           # Main window (grid of stickers)
├── Models/
│   ├── Team.cs                     # Team entity
│   ├── Sticker.cs                  # Sticker/figurita entity
│   ├── User.cs                     # User entity
│   └── UserCollection.cs           # User's sticker collection (join table)
├── Services/
│   ├── DatabaseConnection.cs       # Connection string & config
│   └── DatabaseService.cs          # All CRUD operations
├── UserControls/
│   └── StickerCard.xaml / .cs      # Reusable sticker card control
├── Windows/
│   ├── AddEditStickerWindow.xaml / .cs   # Add/Edit sticker dialog
│   └── CollectionStatsWindow.xaml / .cs  # Stats overview window
├── Images/                         # Sticker images (placeholder)
└── FiguritasProject.csproj
```

---

## Database Schema (already defined)

```sql
CREATE TABLE "User" (
  id       SERIAL PRIMARY KEY,
  username VARCHAR(100) NOT NULL UNIQUE,
  pass     VARCHAR(255) NOT NULL
);

CREATE TABLE "Team" (
  id       SERIAL PRIMARY KEY,
  name     VARCHAR(100) NOT NULL,
  position VARCHAR(100)
);

CREATE TABLE "Sticker" (
  id          SERIAL PRIMARY KEY,
  player_name VARCHAR(150) NOT NULL,
  position    VARCHAR(100),
  team_id     INTEGER NOT NULL REFERENCES "Team"(id) ON DELETE RESTRICT
);

CREATE TABLE "UserCollection" (
  user_id    INTEGER NOT NULL REFERENCES "User"(id) ON DELETE CASCADE,
  sticker_id INTEGER NOT NULL REFERENCES "Sticker"(id) ON DELETE CASCADE,
  cantidad   INTEGER NOT NULL DEFAULT 1 CHECK (cantidad >= 0),
  PRIMARY KEY (user_id, sticker_id)
);
```

---

## Data Flow

```mermaid
flowchart TD
    MW[MainWindow] -->|loads stickers| DS[DatabaseService]
    MW -->|opens| AEW[AddEditStickerWindow]
    MW -->|opens| CSW[CollectionStatsWindow]
    
    DS -->|queries| DB[(PostgreSQL Supabase)]
    
    AEW -->|save sticker| DS
    CSW -->|get stats| DS
    
    SC[StickerCard UserControl] -->|displays| StickerModel
    
    subgraph Models
        T[Team]
        S[Sticker]
        U[User]
        UC[UserCollection]
    end
    
    DS -->|uses| Models
    MW -->|uses| SC
```

---

## Detailed Implementation Steps

### Step 1: Add Npgsql NuGet Package
- Install `Npgsql` version 9.0.5 via NuGet Package Manager or CLI.
- Command: `dotnet add package Npgsql --version 9.0.5`

### Step 2: Create [`DatabaseConnection.cs`](FiguritasProject/Services/DatabaseConnection.cs)
- Static class with a `GetConnectionString()` method.
- Connection parameters:
  - Host: `aws-1-us-east-2.pooler.supabase.com`
  - Port: `5432`
  - Database: `postgres`
  - Username: `postgres.cdkqxugebskedywwutct`
  - Password: (to be provided by user — use a placeholder or app config)
- Returns an `NpgsqlConnection` instance.

### Step 3: Create Model Classes ([`Models/`](FiguritasProject/Models/))
- [`Team.cs`](FiguritasProject/Models/Team.cs): `Id`, `Name`, `Position` (group/group position in WC)
- [`Sticker.cs`](FiguritasProject/Models/Sticker.cs): `Id`, `PlayerName`, `Position` (GK, DEF, MID, FWD), `TeamId`, navigation prop `Team`
- [`User.cs`](FiguritasProject/Models/User.cs): `Id`, `Username`, `Pass`
- [`UserCollection.cs`](FiguritasProject/Models/UserCollection.cs): `UserId`, `StickerId`, `Cantidad` (quantity), navigation props

### Step 4: Create [`DatabaseService.cs`](FiguritasProject/Services/DatabaseService.cs)
Core service with async methods:
- `GetAllTeamsAsync()` → `List<Team>`
- `GetAllStickersAsync()` → `List<Sticker>` (with Team info via JOIN)
- `GetStickersByTeamAsync(int teamId)` → `List<Sticker>`
- `GetUserCollectionAsync(int userId)` → `List<UserCollection>` (with sticker details)
- `AddOrUpdateStickerInCollectionAsync(int userId, int stickerId, int cantidad)`
- `GetCollectionStatsAsync(int userId)` → `(int total, int owned, int repeated, int missing)`
- `AuthenticateUserAsync(string username, string password)` → `User?`
- `CreateUserAsync(string username, string password)` → `User`

### Step 5: Design MainWindow UI ([`MainWindow.xaml`](FiguritasProject/MainWindow.xaml))
- **Top bar**: App title "Figuritas 2026", buttons for "Add Sticker", "Stats", "Refresh"
- **Main content**: `ScrollViewer` containing a `WrapPanel` or `UniformGrid` of `StickerCard` controls
- **Filter/Sort**: Optional dropdown to filter by team
- **Status legend**: Color indicators (green = owned, red = missing, yellow = repeated, gray = not tracked)

### Step 6: Create [`StickerCard.xaml`](FiguritasProject/UserControls/StickerCard.xaml) UserControl
- Displays: player image (or placeholder), player name, team flag/name, position badge
- Color-coded border/background based on collection status:
  - **Gray** = not in collection
  - **Green** = owned (cantidad >= 1)
  - **Yellow** = repeated (cantidad > 1)
  - **Red** = missing (cantidad = 0, explicitly marked as needed)
- Right-click context menu: "Mark as Owned", "Mark as Missing", "Mark as Repeated", "Edit"
- Dependency Properties: `Sticker`, `Quantity`, `Status`

### Step 7: Create [`AddEditStickerWindow.xaml`](FiguritasProject/Windows/AddEditStickerWindow.xaml)
- Form fields: Player Name, Position (dropdown: GK/DEF/MID/FWD), Team (dropdown), Quantity (numeric up/down)
- Save / Cancel buttons
- Mode: Add new sticker to DB, or Edit existing sticker info

### Step 8: Create [`CollectionStatsWindow.xaml`](FiguritasProject/Windows/CollectionStatsWindow.xaml)
- Summary cards:
  - **Total stickers in album**: X
  - **Owned**: X (with percentage)
  - **Repeated**: X
  - **Missing**: X (with percentage)
- Optional: progress bar showing completion percentage
- Optional: breakdown by team

### Step 9: Wire Up Logic ([`MainWindow.xaml.cs`](FiguritasProject/MainWindow.xaml.cs))
- On load: fetch all stickers + user collection from DB, populate grid
- Click handlers for Add, Stats, Refresh buttons
- Event handlers for StickerCard interactions (mark as owned/missing/repeated)
- Simple login/password prompt on startup (or hardcoded user for now)

### Step 10: Seed Initial Data
- Insert 2026 World Cup teams (32 teams)
- Insert placeholder stickers for each team (e.g., 15-20 players per team = ~500-600 stickers)
- Create a default user for testing

### Step 11: Test & Verify
- Build and run the application
- Verify DB connection works
- Verify CRUD operations
- Verify UI displays correctly

---

## UI Mockup (Textual)

```
┌──────────────────────────────────────────────────────────────┐
│  🏆 Figuritas 2026    [Team: All ▼]  [+ Add] [📊 Stats] [🔄] │
├──────────────────────────────────────────────────────────────┤
│ ┌────────┐ ┌────────┐ ┌────────┐ ┌────────┐ ┌────────┐     │
│ │ 🖼️     │ │ 🖼️     │ │ 🖼️     │ │ 🖼️     │ │ 🖼️     │     │
│ │ Messi  │ │ Mbappé │ │ Neymar │ │ CR7    │ │ Haaland│     │
│ │ 🇦🇷 FWD │ │ 🇫🇷 FWD │ │ 🇧🇷 FWD │ │ 🇵🇹 FWD │ │ 🇳🇴 FWD │     │
│ │ ✅ x1  │ │ ❌     │ │ ✅ x3  │ │ ⬜     │ │ ✅ x1  │     │
│ └────────┘ └────────┘ └────────┘ └────────┘ └────────┘     │
│ ┌────────┐ ┌────────┐ ┌────────┐ ┌────────┐ ┌────────┐     │
│ │ 🖼️     │ │ 🖼️     │ │ 🖼️     │ │ 🖼️     │ │ 🖼️     │     │
│ │ ...    │ │ ...    │ │ ...    │ │ ...    │ │ ...    │     │
│ └────────┘ └────────┘ └────────┘ └────────┘ └────────┘     │
├──────────────────────────────────────────────────────────────┤
│  Legend: ✅ Owned  ❌ Missing  🟡 Repeated  ⬜ Not tracked   │
└──────────────────────────────────────────────────────────────┘
```

---

## Key Design Decisions

1. **No MVVM framework** — keeps the project simple and easy to understand. Code-behind with a service layer is sufficient for this scope.
2. **Raw ADO.NET with Npgsql** — since the schema is simple and we want full control over queries.
3. **StickerCard as UserControl** — reusable component that can be data-bound and styled consistently.
4. **Separate windows for Add/Edit and Stats** — keeps MainWindow focused on the grid view.
5. **Quantity-based tracking** — `cantidad` field allows tracking duplicates (repeated stickers), which is a key real-world need for trading.
