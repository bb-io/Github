using System.Net;
using Apps.GitHub.Dtos;
using Blackbird.Applications.Sdk.Common.Exceptions;

namespace Apps.GitHub.Api;

public static class WorkflowDispatchErrorMapper
{
    public static Exception Map(GithubErrorException error)
    {
        if (error.ErrorCode == (int)HttpStatusCode.Forbidden)
        {
            return new PluginMisconfigurationException(
                $"{error.Message}. The connection is not allowed to trigger this workflow. " +
                "For a fine-grained personal access token, set the \"Actions\" repository permission to \"Read and write\". " +
                "For an OAuth connection or a classic personal access token, make sure it has the \"repo\" scope.");
        }

        return new PluginApplicationException(error.Message);
    }
}
