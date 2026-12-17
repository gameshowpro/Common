namespace GameshowPro.Common.Blazor.Test;

/// <summary>The display version gets a conventional prefix without changing supplied labels.</summary>
[TestClass]
public class GspVersionTextTests
{
    [TestMethod]
    [DataRow(null, "")]
    [DataRow("", "")]
    [DataRow("   ", "")]
    [DataRow("1.2.3", "v1.2.3")]
    [DataRow("1.2.3-beta+abc", "v1.2.3-beta+abc")]
    [DataRow("  1.2.3  ", "v1.2.3")]
    [DataRow("v1.2.3", "v1.2.3")]
    [DataRow("V1.2.3", "V1.2.3")]
    [DataRow("version", "version")]
    [DataRow("beta-1", "beta-1")]
    [DataRow(" Release Candidate ", "Release Candidate")]
    public void Display_trims_and_prefixes_only_digit_leading_versions(string? version, string expected)
    {
        Assert.AreEqual(expected, GspVersionText.Display(version));
    }
}
