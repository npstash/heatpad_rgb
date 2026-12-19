using HeatPad.Core;

namespace HeatPad.Core.Tests;

public sealed class ProductTests
{
    [Fact]
    public void Installer_has_the_upgrade_code_of_the_app()
    {
        string wxs = File.ReadAllText(Path.Combine(RepositoryRoot(), "installer", "Package.wxs"));

        Assert.Contains($"UpgradeCode=\"{Product.UpgradeCode}\"", wxs, StringComparison.Ordinal);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "installer", "Package.wxs")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException("The repository root is not above the tests.");
    }
}
