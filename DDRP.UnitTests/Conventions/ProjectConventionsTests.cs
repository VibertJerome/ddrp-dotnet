using System.Text.RegularExpressions;
using System.Xml.Linq;
using static DDRP.UnitTests.Support.RepositoryPaths;

namespace DDRP.UnitTests.Conventions;

/// <summary>
/// Guards the file organisation and naming rules of AGENTS.md ("File organization and naming"):
/// project folder, project file and namespace agree; folders are PascalCase; project and solution roots
/// only hold entry, configuration and tooling files; the test project mirrors the tested code.
/// Each test lists every offending path in its failure message.
/// </summary>
public sealed partial class ProjectConventionsTests
{
    private const string Product = "DDRP";
    private const string TestProjectFolder = Product + ".UnitTests";

    // Build outputs, publish packages and local test results are not source.
    private static readonly HashSet<string> IgnoredFolders = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "artifacts", "TestResults" };

    // Folder names whose casing is imposed by ASP.NET or MSBuild.
    private static readonly HashSet<string> PlatformFolders = new(StringComparer.Ordinal) { "wwwroot", "Properties" };

    // EF Core migrations are generated with the namespace of their creation time and are never edited by hand.
    private const string GeneratedMigrationsFolder = "Migrations";

    // Golden data of the R parity harness: folder names are R species codes and degree-day method names.
    private const string TestDataFolder = "Reference";

    // Test project folders that do not mirror a tested project.
    private static readonly HashSet<string> TestSupportFolders = new(StringComparer.Ordinal) { "Conventions", "Support", TestDataFolder };

    private static readonly HashSet<string> AllowedProjectRootFiles = new(StringComparer.Ordinal)
    {
        "Program.cs", "GlobalUsings.cs", "DdrpContext.cs", "DesignTimeDdrpContextFactory.cs", "web.config"
    };

    private static readonly HashSet<string> AllowedSolutionRootFiles = new(StringComparer.Ordinal)
    {
        "README.md", "AGENTS.md", "CLAUDE.md", "LICENSE", "Directory.Build.props", "Directory.Packages.props",
        "global.json", SolutionFileName
    };

    // Root folders kept outside the rule: recaps/ is owned by the recap skill (same layout as the other CTIFL repositories);
    // artifacts/ and TestResults/ are local build outputs.
    private static readonly HashSet<string> RootFolderExceptions = new(StringComparer.Ordinal) { "recaps", "artifacts", "TestResults" };

    /// <summary>Each project sits in a DDRP or DDRP.Module folder, its project file repeats the folder name, and no AssemblyName or RootNamespace overrides it.</summary>
    [Test]
    public async Task SolutionProjects_FolderAndProjectFile_FollowProductNaming()
    {
        var violations = new List<string>();
        foreach (var project in SolutionProjects())
        {
            var folder = Path.GetFileName(Path.GetDirectoryName(project.FullPath)!);
            if (folder != Product && !folder.StartsWith(Product + ".", StringComparison.Ordinal))
                violations.Add($"{project.RelativePath}: folder must be '{Product}' or '{Product}.<Module>' (exact casing)");
            var expectedProjectFile = $"{folder}.csproj";
            if (!string.Equals(Path.GetFileName(project.FullPath), expectedProjectFile, StringComparison.Ordinal))
                violations.Add($"{project.RelativePath}: expected project file {expectedProjectFile}");

            var overrides = XDocument.Load(project.FullPath).Descendants()
                .Where(e => e.Name.LocalName is "AssemblyName" or "RootNamespace")
                .Select(e => e.Name.LocalName);
            foreach (var element in overrides)
                violations.Add($"{project.RelativePath}: remove <{element}>, the project file name is the assembly and root namespace");
        }

        await Assert.That(Report(violations)).IsEqualTo(string.Empty);
    }

    /// <summary>Every namespace declaration is the project name followed by the folder path (generated EF migrations excepted).</summary>
    [Test]
    public async Task SourceFiles_Namespace_MatchesProjectNameAndFolder()
    {
        var violations = new List<string>();
        foreach (var project in SolutionProjects())
        {
            var projectFolder = Path.GetDirectoryName(project.FullPath)!;
            var folders = new[] { projectFolder }.Concat(SourceFolders(projectFolder, GeneratedMigrationsFolder, TestDataFolder));
            foreach (var file in folders.SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs")))
            {
                var relativeFolder = Path.GetRelativePath(projectFolder, Path.GetDirectoryName(file)!);
                var expected = project.RootNamespace + (relativeFolder == "." ? "" : "." + relativeFolder.Replace(Path.DirectorySeparatorChar, '.'));
                foreach (Match match in NamespaceDeclaration().Matches(File.ReadAllText(file)))
                    if (!string.Equals(match.Groups[1].Value, expected, StringComparison.Ordinal))
                        violations.Add($"{Relative(file)}: namespace {match.Groups[1].Value}, expected {expected}");
            }
        }

        await Assert.That(Report(violations)).IsEqualTo(string.Empty);
    }

    /// <summary>Project folders and top-level solution folders start with an upper-case letter (platform, dot and listed folders excepted).</summary>
    [Test]
    public async Task Folders_Name_IsPascalCase()
    {
        var root = FindRepositoryRoot();
        var projectFolders = SolutionProjects()
            .SelectMany(p => SourceFolders(Path.GetDirectoryName(p.FullPath)!, TestDataFolder));
        var rootFolders = Directory.EnumerateDirectories(root)
            .Where(folder => !Path.GetFileName(folder).StartsWith('.') && !RootFolderExceptions.Contains(Path.GetFileName(folder)));
        var violations = projectFolders.Concat(rootFolders)
            .Where(folder => !PlatformFolders.Contains(Path.GetFileName(folder)) && !char.IsUpper(Path.GetFileName(folder)[0]))
            .Select(folder => $"{Relative(folder)}: rename it in PascalCase (svn move of the whole folder)")
            .ToList();

        await Assert.That(Report(violations)).IsEqualTo(string.Empty);
    }

    /// <summary>A project root only holds the project file, Program.cs, assembly-level files, the DbContext and its factory, settings and .http files.</summary>
    [Test]
    public async Task ProjectRoots_Files_AreEntryOrConfigurationFiles()
    {
        var violations = new List<string>();
        foreach (var project in SolutionProjects())
        {
            foreach (var file in Directory.EnumerateFiles(Path.GetDirectoryName(project.FullPath)!))
            {
                var name = Path.GetFileName(file);
                var allowed = AllowedProjectRootFiles.Contains(name)
                    || name.EndsWith(".csproj", StringComparison.Ordinal)
                    || name.EndsWith(".csproj.user", StringComparison.Ordinal)
                    || name.EndsWith(".http", StringComparison.Ordinal)
                    || AppSettingsFile().IsMatch(name);
                if (!allowed)
                    violations.Add($"{Relative(file)}: move it into a feature folder (code) or Docs/ (documentation)");
            }
        }

        await Assert.That(Report(violations)).IsEqualTo(string.Empty);
    }

    /// <summary>No documentation file lives inside a project: documentation goes to Docs/.</summary>
    [Test]
    public async Task Projects_DocumentationFiles_AreAbsent()
    {
        var violations = SolutionProjects()
            .Select(p => Path.GetDirectoryName(p.FullPath)!)
            .SelectMany(folder => new[] { folder }.Concat(SourceFolders(folder)))
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.md"))
            .Select(file => $"{Relative(file)}: move it into Docs/")
            .ToList();

        await Assert.That(Report(violations)).IsEqualTo(string.Empty);
    }

    /// <summary>Each test folder mirrors a folder of the tested project (Engine/Cohorts → DDRP.Engine/Cohorts), apart from Conventions, Support and Reference.</summary>
    [Test]
    public async Task TestProject_Folders_MirrorTestedCode()
    {
        var root = FindRepositoryRoot();
        var testRoot = Path.Combine(root, TestProjectFolder);
        var violations = new List<string>();
        foreach (var moduleFolder in Directory.EnumerateDirectories(testRoot))
        {
            var module = Path.GetFileName(moduleFolder);
            if (TestSupportFolders.Contains(module) || IgnoredFolders.Contains(module) || PlatformFolders.Contains(module) || module.StartsWith('.'))
                continue;
            var testedProject = Path.Combine(root, $"{Product}.{module}");
            if (!Directory.Exists(testedProject))
            {
                violations.Add($"{Relative(moduleFolder)}: no {Product}.{module} project; use the tested project's module name, Conventions/ or Support/");
                continue;
            }

            foreach (var folder in SourceFolders(moduleFolder))
            {
                var tested = Path.Combine(testedProject, Path.GetRelativePath(moduleFolder, folder));
                if (!Directory.Exists(tested))
                    violations.Add($"{Relative(folder)}: {Relative(tested)} does not exist");
            }
        }

        await Assert.That(Report(violations)).IsEqualTo(string.Empty);
    }

    /// <summary>The solution root only holds entry documents, the solution, build files and tooling files.</summary>
    [Test]
    public async Task SolutionRoot_Files_AreEntryDocumentsOrBuildFiles()
    {
        var violations = Directory.EnumerateFiles(FindRepositoryRoot())
            .Select(Path.GetFileName)
            .Where(name => !name!.StartsWith('.')
                && !AllowedSolutionRootFiles.Contains(name)
                && !name.EndsWith(".code-workspace", StringComparison.Ordinal))
            .Select(name => $"{name}: move it into Docs/, Review/, Changes/ or Operations/, or delete it if it is a local artefact")
            .ToList();

        await Assert.That(Report(violations)).IsEqualTo(string.Empty);
    }

    private sealed record SolutionProject(string FullPath, string RelativePath)
    {
        public string RootNamespace => Path.GetFileNameWithoutExtension(FullPath);
    }

    private static List<SolutionProject> SolutionProjects()
    {
        var root = FindRepositoryRoot();
        return XDocument.Load(Path.Combine(root, SolutionFileName)).Descendants("Project")
            .Select(e => (string)e.Attribute("Path")!)
            .Select(path => new SolutionProject(Path.GetFullPath(Path.Combine(root, path.Replace('\\', Path.DirectorySeparatorChar))), path))
            .ToList();
    }

    private static IEnumerable<string> SourceFolders(string folder, params string[] skipped)
    {
        foreach (var child in Directory.EnumerateDirectories(folder))
        {
            // Build outputs and dot-folders (.config, .vs, .svn) are tooling, not source.
            var name = Path.GetFileName(child);
            if (IgnoredFolders.Contains(name) || name.StartsWith('.') || skipped.Contains(name, StringComparer.Ordinal))
                continue;
            yield return child;
            foreach (var descendant in SourceFolders(child, skipped))
                yield return descendant;
        }
    }

    private static string Relative(string path) =>
        Path.GetRelativePath(FindRepositoryRoot(), path).Replace(Path.DirectorySeparatorChar, '/');

    private static string Report(List<string> violations) => string.Join(Environment.NewLine, violations.Order(StringComparer.Ordinal));

    // File-scoped or block namespaces at line start; commented-out declarations are ignored.
    [GeneratedRegex(@"^[ \t]*namespace[ \t]+([\w.]+)", RegexOptions.Multiline)]
    private static partial Regex NamespaceDeclaration();

    [GeneratedRegex(@"^appsettings(\.[\w-]+)?\.json$")]
    private static partial Regex AppSettingsFile();
}
