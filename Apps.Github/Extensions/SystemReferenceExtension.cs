using Blackbird.Filters.Shared;

namespace Apps.GitHub.Extensions;

public static class SystemReferenceExtension
{
    public static void SetGithubFile(this SystemReference reference, string contentId, string contentName, string adminUrl)
    {
        reference.ContentId = contentId;
        reference.ContentName = contentName;
        reference.AdminUrl = adminUrl;
        reference.SystemName = "Github";
        reference.SystemRef = "https://github.com/";
    }
}
