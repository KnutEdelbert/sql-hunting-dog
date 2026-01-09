# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

SQL Hunting Dog is a SQL Server Management Studio (SSMS) add-in that provides fast search functionality for SQL Server database objects (tables, views, stored procedures, functions). It embeds as a tool window in SSMS and allows developers to quickly find and navigate to SQL objects without manually browsing the Object Explorer tree.

Website: http://www.sql-hunting-dog.com

## Build Commands

This is a Visual Studio 2010 solution targeting .NET Framework 3.5/4.0. Use MSBuild to build:

```bash
# Build entire solution
msbuild HuntingDog.sln /p:Configuration=Release

# Build specific project
msbuild HuntingDog/HuntingDog.csproj /p:Configuration=Release

# Build debug configuration
msbuild HuntingDog.sln /p:Configuration=Debug
```

**Requirements:**
- Visual Studio 2010 or compatible MSBuild tools
- .NET Framework 3.5 SDK (for HuntingDog project)
- .NET Framework 4.0 SDK (for HuntingDog2012/2014 projects)

## Project Structure

The solution contains multiple projects targeting different SQL Server versions:

- **HuntingDog** - Core implementation for SQL Server 2008 / SSMS 2008 (.NET 3.5, SMO v10.0)
- **HuntingDog2012** - Build for SQL Server 2012 / SSMS 2012 (.NET 4.0, SMO v11.0)
- **HuntingDog2014** - Build for SQL Server 2014 / SSMS 2014 (.NET 4.0, SMO v10.0 + extensions)
- **WinForms** - Standalone test/demo application
- **HuntingDogTests** - Unit tests
- **HuntingDogInstall** - MSI installer project

All three main projects share the same source code but reference different SQL Server Management Objects (SMO) library versions stored in `/Dependencies/{version}/`.

## Architecture Overview

### Three-Layer Architecture

1. **DogEngine Layer** (`/HuntingDog/DogEngine/`) - Core business logic
   - `IStudioController` - Main API for search, actions, and server management
   - `IDatabaseLoader` - Manages SQL Server connections and database listings
   - `IDatabaseDictionary` - Stores all database objects in-memory and performs searches
   - `IServer`/`IServerWithConnection` - Server abstraction with connection info
   - Implementation classes in `/DogEngine/Impl/` provide concrete functionality

2. **DogFace Layer** (`/HuntingDog/DogFace/`) - WPF-based user interface
   - `Face.xaml/.cs` - Main search window (WPF UserControl)
   - `ucHost.cs` - Host control for embedding in SSMS
   - `BackgroundProcessor` - Handles async search operations to keep UI responsive
   - `Item` and `Action` - Data models for search results and available operations

3. **Engine Layer** (`/HuntingDog/Engine/`) - SSMS integration and COM interop
   - `Connect.cs` - Add-in entry point implementing `IDTExtensibility2` (SSMS COM Add-in interface)
   - `AddinCreater` - Creates the tool window in SSMS
   - `ManagementStudioController` - Executes SQL, opens editors, navigates Object Explorer
   - `ObjectExplorerManager` - Interacts with SSMS Object Explorer service

### Key Components

**Server Discovery & Monitoring:**
- `ServerWatcher` monitors SSMS Object Explorer for new/disconnected servers via `IObjectExplorerService`
- Fires events when servers are added/removed
- `DatabaseLoader` connects to servers and caches metadata

**Search Mechanism:**
- `DatabaseDictionary` maintains an in-memory index of all SQL objects (tables, views, procedures, functions)
- Search is case-insensitive and supports:
  - Schema filtering: `-s schema_name`
  - Type filtering: `-t` (tables), `-v` (views), `-f` (functions), `-p` (procedures)
  - AND clauses: Multiple keywords all must match
- Searches execute asynchronously via `BackgroundProcessor` to prevent UI blocking

**Object Actions:**
- Context-sensitive actions are available based on object type (SELECT, ALTER, EXECUTE, etc.)
- `ManagementStudioController` generates SQL scripts and opens SSMS query windows
- Can navigate to objects in Object Explorer and open table designers

## Development Guidelines

### Working with Multiple Versions

When making code changes, remember that all three projects (HuntingDog, HuntingDog2012, HuntingDog2014) share the same source files. Test changes against multiple SSMS versions if possible.

The `/Dependencies/` folder contains version-specific SQL Server SMO assemblies. Never mix dependencies from different versions.

### Database Object Loading

Database metadata is lazily loaded on first access to minimize startup time. When working on `DatabaseLoader` or `DatabaseDictionary`, consider memory usage as these classes cache all database objects.

### UI Threading

The WPF UI (`Face.xaml`) communicates with background threads via `BackgroundProcessor`. Always use dispatcher callbacks when updating UI from worker threads. Search operations, database refreshes, and server connections all run asynchronously.

### SSMS Integration

The add-in integrates with SSMS through COM interfaces:
- `IDTExtensibility2` handles lifecycle events (OnConnection, OnStartupComplete, etc.)
- `IDTCommandTarget` handles command routing
- Tool window creation uses `Windows2.CreateToolWindow2()` with the GUID `{7146B360-D37D-44A1-8D4C-5E7E36EA81D4}`

### Configuration & Logging

- Configuration is managed by `Config` and `ConfigPersistor` classes in `/DogConfig/`
- Logging uses NLog - see `LogFactory` and `Log` classes in `/Core/`
- User preferences are persisted via `UserPreferences` class

## CI/CD

The project uses AppVeyor for continuous integration:
- Build status: https://ci.appveyor.com/project/maslukov/sql-hunting-dog-qfxu7/branch/master
- Badge: ![Build status](https://ci.appveyor.com/api/projects/status/c8w93mp64i9ntntd/branch/master?svg=true)

## Contribution Workflow

1. Create a separate branch for your changes
2. Build and test locally
3. Generate a merge request (pull request) to master branch
