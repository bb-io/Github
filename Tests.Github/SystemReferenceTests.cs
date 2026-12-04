using Apps.GitHub.Extensions;
using Blackbird.Filters.Enums;
using Blackbird.Filters.Extensions;
using Blackbird.Filters.Transformations;

namespace Tests.Github;

[TestClass]
public class SystemReferenceTests
{
    private const string SourceJson = """
                                      {
                                        "app.greeting": "Hello",
                                        "app.locale": "Locale"
                                      }
                                      """;

    private const string SourcePath = "lang/en.json";
    private const string TargetPath = "lang/de.json";
    private const string TargetAdminUrl = "https://github.com/owner/repo/blob/main/lang/de.json";

    [TestMethod]
    public void SetGithubFile_DownloadedContent_KeepsPathAsContentId()
    {
        var content = Transformation.Load(SourceJson.ToStream(), "en.json", "application/json").Source().Value;

        content.SystemReference.SetGithubFile(SourcePath, "en.json", "https://github.com/owner/repo/blob/main/lang/en.json");

        var reloaded = Transformation.Load(content.ToStream(), "en.json", "application/json").Source().Value;
        Assert.AreEqual(SourcePath, reloaded.SystemReference.ContentId);
        Assert.AreEqual("Github", reloaded.SystemReference.SystemName);
    }

    [TestMethod]
    public void SetGithubFile_UploadedBilingualFile_KeepsTargetPathAsContentId()
    {
        var transformation = CreateTranslatedTransformation();

        transformation.TargetSystemReference.SetGithubFile(TargetPath, "de.json", TargetAdminUrl);

        var reloaded = Transformation.Load(transformation.Serialize().ToStream(), transformation.BilingualFileName).Value;
        Assert.AreEqual(SourcePath, reloaded.SourceSystemReference.ContentId);
        Assert.AreEqual(TargetPath, reloaded.TargetSystemReference.ContentId);
        Assert.AreEqual(TargetAdminUrl, reloaded.TargetSystemReference.AdminUrl);
        Assert.AreEqual("Github", reloaded.TargetSystemReference.SystemName);
    }

    [TestMethod]
    public void SetGithubFile_UploadedMonolingualFile_KeepsTargetPathAsContentId()
    {
        var transformation = CreateTranslatedTransformation();
        transformation.TargetSystemReference.SetGithubFile(TargetPath, "de.json", TargetAdminUrl);

        var target = transformation.Target().Value;
        target.SystemReference = transformation.TargetSystemReference;

        var reloaded = Transformation.Load(target.ToStream(), "de.json", "application/json").Source().Value;
        Assert.AreEqual(TargetPath, reloaded.SystemReference.ContentId);
        Assert.AreEqual("de", reloaded.Language);
    }

    private static Transformation CreateTranslatedTransformation()
    {
        var content = Transformation.Load(SourceJson.ToStream(), "en.json", "application/json").Source().Value;
        content.Language = "en";
        content.SystemReference.SetGithubFile(SourcePath, "en.json", "https://github.com/owner/repo/blob/main/lang/en.json");

        var transformation = Transformation.Load(content.ToStream(), "en.json", "application/json").Value;
        transformation.TargetLanguage = "de";
        foreach (var segment in transformation.GetUnits().SelectMany(unit => unit.Segments).Where(segment => !segment.IsIgnorbale))
        {
            segment.SetTarget(segment.GetSource() + " DE");
            segment.State = SegmentState.Translated;
        }

        return transformation;
    }
}
