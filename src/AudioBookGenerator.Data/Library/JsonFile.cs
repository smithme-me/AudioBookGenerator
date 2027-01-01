using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace AudioBookGenerator.Data.Library;

internal static class JsonFile
{
    // The files are never put in a web page, so the names in them stay readable.
    public static LibraryJson Types { get; } =
        new(new JsonSerializerOptions(LibraryJson.Default.Options) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    public static T Read<T>(string file, JsonTypeInfo<T> type)
        where T : class
    {
        try
        {
            using FileStream stream = File.OpenRead(file);
            return JsonSerializer.Deserialize(stream, type) ?? throw new DataException($"The file {file} is empty.", innerException: null);
        }
        catch (JsonException ex)
        {
            throw new DataException($"The file {file} is damaged: {ex.Message}", ex);
        }
    }

    public static void Write<T>(string file, T value, JsonTypeInfo<T> type)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file) ?? throw new InvalidOperationException($"The file {file} has no folder."));
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(value, type));
        File.Move(file + ".tmp", file, overwrite: true);
    }
}
