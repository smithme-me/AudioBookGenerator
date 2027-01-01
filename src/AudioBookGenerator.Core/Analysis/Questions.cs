using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

internal static class Questions
{
    /// <summary>Asks again after an answer that is not usable: the same question often gets a good one the second time.</summary>
    public static async Task<T> AskAsync<T>(
        ILanguageModel model, ModelServer server, ModelQuestion question, Func<string, T> read, CancellationToken cancellationToken)
    {
        try
        {
            return read(await model.AskAsync(server, question, cancellationToken));
        }
        catch (DataException ex) when (!ex.IsFinal)
        {
            return read(await model.AskAsync(server, question, cancellationToken));
        }
    }
}
