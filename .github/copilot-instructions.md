# CTIFL Copilot Instructions

## Key Guidelines at a Glance

- Encoding : All the text files in the projects must be encoded in UTF-8 without BOM (please fix accent problems if any).
- **Native AOT**: Do not add code or dependencies that block Native AOT; favor trimming-friendly APIs and compile-time constructs.
- **Language**: Classes in English
- **Documentation**: XML comments with `<summary>` tags in English for all public members.
- **Database**: Entity Framework Core with SQL Server, using `AsNoTracking()` for read-only operations. No connection strings in code or configuration files.
- **Configuration**: Use environment variables for sensitive data, avoid appsettings.json for secrets. This solution should take in account that it will be publish as Open Source.
- **Blazor**: Component logic in code-behind files, no `@code` blocks in .razor files.
- **Testing**: Use TUnit
- **Code Style**: Target .NET 10, use C# 14.0 features including collection expressions
- **Git**: Git should be used for version control in GitHub.
- **Date Format** : Prefer DateTimeOffset for date/time values in Web APIs, convert to UTC for storage and computation.
- **Rules for data in code and Database**: 
    1. Data are displayed in the User's Culture in the UI.
    1. Data are used in code as Culture Invariant.
    1. Data are stored as Culture Invariant in the Database.

## SVN Guidelines

### Before committing

- DO NOT use SVN, use Git for version control.
- Check for breaking changes before committing.
- When you think the code is ready for commit, propose a "commit" message following the guidelines.
- Check the status of the working copy with `git status` before committing. Check the datetime of the last update with `git log -1` and last modification with `git log -1`.

### Git commit Messages

- Commit messages MUST be in english.
- Use the following format for commit messages: Prefix the message with "Ddrp, {ProjectName}:" Clear and descriptive, e.g., "Fix bug in DatabaseManagerService". Try to explain the global goal of the change more than the technical details.
- If necessary, separate the message into paragraphs for clarity: One paragraph for each project of the solution. If there's different subjects in the same project, separate them into different paragraphs.
- Example:
```Ddrp, Web: Fix bug in DatabaseManagerService
Ddrp, Web API: 
* Update data models for new requirements
* Fix serialization issue in API responses
```  
- Do not commit without my authorization.

## Database

- When accessing database in the front-end (usually read-only), try always use the AsNoTracking() method.
- When accessing database in the back-office (usually read-write), try always use the `DatabaseManagerService` class.
- Access to the Database: Use MCP when possible to check the code against database structure and data.
- Access to the Database: This project uses `MSSQL_DDRP_DEV` (DDRP Developer Database).
- Access to the Database: The connection string is in the environment variable "DDRP_CONNECTION_STRING" and can be accessed in the code via `Environment.GetEnvironmentVariable("DDRP_CONNECTION_STRING")`.
- Adding a new table to EF, don't forget to add the schema in the context configuration class: 
```csharp
modelBuilder.Entity<{ClassName}>()
            .ToTable("{TableName}", "{SchemaName}");
```
- When adding a new table to EF, don't forget to use the adequate schema.

## Web API

- Use minimal APIs when possible.
- Prefer DateTimeOffset over DateTime for date/time values used in Web APIs.
- External API contract: DateTimeOffset everywhere
- Internal normalization: Convert immediately to UTC:
```csharp
var utcTime = input.Timestamp.UtcDateTime;
```
- Storage / computation : Store and compute in UTC
- Preserve original offset only if needed for traceability

## Naming & Documentation

- Use English for all class and method names, except for classes exposed in Web API which must have English names and documentation.
- Use XML documentation with `<summary>` tags for all public members, and ensure all comments and documentation are in English.

### Class & Method Naming

- Use PascalCase for all class and method names
- Classes exposed in Web API must have English names and documentation
- All other classes must have English names

### Documentation Requirements

- Use XML documentation with `<summary>` tags for all public members
- All comments and documentation must be in English
- Example:

```csharp
/// <summary>
/// Manages read-only access to the database.
/// </summary>
public class DatabaseManagerROService
{
    /// <summary>
    /// Retrieves the list of compositions from the database.
    /// </summary>
    public async Task<List<Composition>> GetCompositionAsync()
    {
        // Implementation...
    }
}
```

### Inline Comments

- Use single-line comments for explanatory notes (`// Comment`)
- Keep comments neutral, concise, and focused on explaining the purpose of code

## Database Practices

### Entity Framework Usage

- Use Entity Framework Core with SQL Server for all database access.
- Ensure all features are PostGres compatible.
- Always use `AsNoTracking()` for read-only operations:

  ```csharp
  return await _db.Composition.AsNoTracking().ToListAsync();
  ```

- For read-only contexts, set tracking behavior globally:

  ```csharp
  protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
  {
      optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
  }
  ```

## Testing Standards

### TUnit Usage

- Use TUnit exclusively (not xUnit) for new tests
- See https://github.com/thomhurst/TUnit/ and all the doc from https://tunit.dev/docs/getting-started/writing-your-first-test for examples of use
- Use nUnit only to complete existing tests
- Use `[TestFixture]` attribute for test classes
- Prefer `[TestCase]` over `[Test]` and remove `[Test]` when `[TestCase]` is used
- Use `Assert.That()` for assertions (not other assertion methods)
- Wrap multiple assertions in `Assert.Multiple()`
- End namespace declarations with a semicolon `;`

### Test Structure

- Create meaningful test method names describing scenario and expected outcome
- Use the Arrange/Act/Assert pattern in test methods
- Include `[SetUp]` and `[TearDown]` methods when needed
- Mock dependencies using Moq
- Ensure tests are isolated from external systems
- Example:

```csharp
[TestFixture]
public class DatabaseManagerServiceTests
{
    private DatabaseManagerService _service;
    
    [SetUp]
    public void Setup()
    {
        // Initialize for testing
    }
    
    [TestCase]
    public async Task GetCompositionAsync_ReturnsCompositions()
    {
        // Arrange
        // Act
        var result = await _service.GetCompositionAsync();
        // Assert
        Assert.That(result, Is.Not.Null);
    }
}
```

## Modern C# Coding Style

- Target .NET 10 in all project files
- Enable and use nullable reference types with appropriate null checks
- Use collection expressions where appropriate:

  ```csharp
  List<string> items = ["Test1", "Test2"];
  ```