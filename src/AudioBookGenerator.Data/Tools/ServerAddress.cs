namespace AudioBookGenerator.Data.Tools;

internal static class ServerAddress
{
    /// <summary>The address for a tool, which adds the path of the API itself.</summary>
    /// <exception cref="DataException">It is not a web address, or it has a path that the tool would leave out.</exception>
    public static string Check(string address, string serverName)
    {
        bool isValid = Uri.TryCreate(address.Trim(), UriKind.Absolute, out Uri? server) && server.Scheme is "http" or "https";
        if (!isValid || server is null)
        {
            throw new DataException($"The address of the {serverName} must start with http:// or https://.", innerException: null);
        }

        return server.AbsolutePath.TrimEnd('/') is "" or "/v1"
            ? server.GetLeftPart(UriPartial.Authority)
            : throw new DataException($"The address of the {serverName} must have no path, such as {server.AbsolutePath}.", innerException: null);
    }
}
