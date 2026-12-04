using Apps.Github.Models.Commit.Requests;
using Apps.Github.Models.Respository.Requests;
using Apps.GitHub.Actions;
using Apps.GitHub.Models.Branch.Requests;
using Apps.GitHub.Models.File.Requests;
using Blackbird.Applications.Sdk.Common.Files;
using Blackbird.Filters.Constants;
using Blackbird.Filters.Enums;
using Blackbird.Filters.Transformations;
using Tests.Github.Base;

namespace Tests.Github;

[TestClass]
[DoNotParallelize]
public class BlacklakeRoundtripTests : TestBase
{
    private const string RepositoryId = "1097187029";
    private const string Folder = "blacklake-test/lang";
    private const string TestFilePrefix = "blacklake-roundtrip";
    private const string SourcePath = "blacklake-test/lang/blacklake-roundtrip-en.json";
    private const string TargetPath = "blacklake-test/lang/de.json";

    private const string SourceJson = """
                                      {
                                        "app.greeting": "Hello",
                                        "app.locale": "Locale"
                                      }
                                      """;

    private readonly GetRepositoryRequest _repository = new() { RepositoryId = RepositoryId };
    private readonly GetOptionalBranchRequest _branch = new();

    [TestCleanup]
    public void DeleteLocalTestFiles()
    {
        var projectDirectory = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)!.Parent!.Parent!.Parent!.FullName;
        var testFilesDirectory = Path.Combine(projectDirectory, "TestFiles");
        foreach (var file in Directory.GetFiles(testFilesDirectory, $"{TestFilePrefix}*", SearchOption.AllDirectories))
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public async Task DownloadFile_WithoutContentId_UsesFilePathAsContentId()
    {
        var actions = new FileActions(InvocationContext, FileManager);
        await UploadSourceFile(actions);

        var downloaded = await actions.DownloadFile(_repository, _branch, new DownloadFileRequest { FilePath = "/" + SourcePath }, new FileMetaRequest { LanguageCode = "en" });

        var content = LoadOutputTransformation(downloaded.Content).Source().Value;
        Assert.AreEqual(SourcePath, content.SystemReference.ContentId);
        Assert.AreEqual("Github", content.SystemReference.SystemName);
    }

    [TestMethod]
    public async Task DownloadFile_WithContentId_KeepsGivenContentId()
    {
        var actions = new FileActions(InvocationContext, FileManager);
        await UploadSourceFile(actions);

        var downloaded = await actions.DownloadFile(_repository, _branch, new DownloadFileRequest { FilePath = SourcePath }, new FileMetaRequest { LanguageCode = "en", ContentId = "custom-id" });

        var content = LoadOutputTransformation(downloaded.Content).Source().Value;
        Assert.AreEqual("custom-id", content.SystemReference.ContentId);
    }

    [TestMethod]
    public async Task CreateOrUpdateFile_TranslatedXliff_ReturnsSourceAndTargetPathsAsContentIds()
    {
        var actions = new FileActions(InvocationContext, FileManager);
        await UploadSourceFile(actions);
        var downloaded = await actions.DownloadFile(_repository, _branch, new DownloadFileRequest { FilePath = SourcePath }, new FileMetaRequest { LanguageCode = "en" });

        var transformation = LoadOutputTransformation(downloaded.Content);
        transformation.TargetLanguage = "de";
        foreach (var segment in transformation.GetUnits().SelectMany(unit => unit.Segments).Where(segment => !segment.IsIgnorbale))
        {
            segment.SetTarget(segment.GetSource() + " DE");
            segment.State = SegmentState.Translated;
        }

        var translatedFile = FileManager.CreateFileReferenceFromString(transformation.Serialize(), MediaTypes.Xliff2, "blacklake-roundtrip.xlf");
        var uploaded = await actions.CreateOrUpdateFile(_repository, _branch, new CreateOrUpdateFileRequest
        {
            File = translatedFile,
            FolderPath = Folder,
            NewFileName = "de",
            CommitMessage = "Blacklake roundtrip test: upload translation"
        });

        var returned = LoadOutputTransformation(uploaded.Content);
        Assert.AreEqual(SourcePath, returned.SourceSystemReference.ContentId);
        Assert.AreEqual(TargetPath, returned.TargetSystemReference.ContentId);
        Assert.AreEqual("de.json", returned.TargetSystemReference.ContentName);
        Assert.AreEqual("Github", returned.TargetSystemReference.SystemName);
    }

    [TestMethod]
    public async Task CreateOrUpdateFile_ExternalIdAsFileName_ReturnsTargetPathAsContentId()
    {
        var actions = new FileActions(InvocationContext, FileManager);
        await UploadSourceFile(actions);
        var downloaded = await actions.DownloadFile(_repository, _branch, new DownloadFileRequest { FilePath = SourcePath }, new FileMetaRequest { LanguageCode = "en" });

        var transformation = LoadOutputTransformation(downloaded.Content);
        transformation.TargetLanguage = "de";
        foreach (var segment in transformation.GetUnits().SelectMany(unit => unit.Segments).Where(segment => !segment.IsIgnorbale))
        {
            segment.SetTarget(segment.GetSource() + " DE draft");
            segment.State = SegmentState.Translated;
        }

        var translatedFile = FileManager.CreateFileReferenceFromString(transformation.Serialize(), MediaTypes.Xliff2, "blacklake-roundtrip.xlf");
        var uploaded = await actions.CreateOrUpdateFile(_repository, _branch, new CreateOrUpdateFileRequest
        {
            File = translatedFile,
            NewFileName = TargetPath,
            CommitMessage = "Blacklake roundtrip test: upload by external ID"
        });

        var returned = LoadOutputTransformation(uploaded.Content);
        Assert.AreEqual(TargetPath, returned.TargetSystemReference.ContentId);
    }

    [TestMethod]
    public async Task CreateOrUpdateFile_MonolingualFile_ReturnsTargetPathAsContentId()
    {
        var actions = new FileActions(InvocationContext, FileManager);
        await UploadSourceFile(actions);
        var downloaded = await actions.DownloadFile(_repository, _branch, new DownloadFileRequest { FilePath = SourcePath }, new FileMetaRequest { LanguageCode = "de" });

        var monolingualFile = FileManager.CreateFileReferenceFromString(FileManager.ReadOutputAsString(downloaded.Content), "application/json", "blacklake-roundtrip.json");
        var uploaded = await actions.CreateOrUpdateFile(_repository, _branch, new CreateOrUpdateFileRequest
        {
            File = monolingualFile,
            NewFileName = TargetPath,
            CommitMessage = "Blacklake roundtrip test: upload monolingual file"
        });

        var returned = LoadOutputTransformation(uploaded.Content).Source().Value;
        Assert.AreEqual(TargetPath, returned.SystemReference.ContentId);
    }

    private Transformation LoadOutputTransformation(FileReference file)
    {
        using var stream = FileManager.ReadOutputAsStream(file);
        return Transformation.Load(stream, file.Name).Value;
    }

    private async Task UploadSourceFile(FileActions actions)
    {
        var sourceFile = FileManager.CreateFileReferenceFromString(SourceJson, "application/json", "blacklake-roundtrip-source.json");
        await actions.CreateOrUpdateFile(_repository, _branch, new CreateOrUpdateFileRequest
        {
            File = sourceFile,
            NewFileName = SourcePath,
            CommitMessage = "Blacklake roundtrip test: upload source"
        });
    }
}
