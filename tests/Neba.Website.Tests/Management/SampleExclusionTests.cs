using Neba.TestFactory.Attributes;

namespace Neba.Website.Tests.Management;

/// <summary>
/// The sample pages are left out of the Sonar scan by path, which would outlive them. Delete this with the folder.
/// </summary>
[UnitTest]
[Component("Website.Management.SampleExclusions")]
public sealed class SampleExclusionTests
{
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (!File.Exists(Path.Combine(directory!.FullName, "Neba.Website.slnx")))
        {
            directory = directory.Parent;
        }

        return directory.FullName;
    }

    [Fact(DisplayName = "Sonar should leave out the sample pages only while they exist")]
    public async Task SonarExclusions_ShouldNameSamples_OnlyWhileTheyExist()
    {
        // Arrange
        var root = RepositoryRoot();
        var samplesExist = Directory.Exists(Path.Combine(root, "src", "Neba.Website.Server", "Management", "Samples"));

        // Act
        var workflow = await File.ReadAllTextAsync(
            Path.Combine(root, ".github", "workflows", "sonarcloud.yml"), TestContext.Current.CancellationToken);

        // Assert
        workflow.Contains("Management/Samples/**", StringComparison.Ordinal).ShouldBe(samplesExist);
    }
}