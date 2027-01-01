using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

internal static class Saving
{
    private const int Attempts = 10;

    /// <summary>A cloud drive or a virus scanner can hold a file for a moment, and an answer of the model took minutes.</summary>
    public static async Task RunAsync(Action save, TimeProvider time, CancellationToken cancellationToken)
    {
        for (int attempt = 1; attempt < Attempts; attempt++)
        {
            try
            {
                save();
                return;
            }
            catch (DataException)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100), time, cancellationToken);
            }
        }

        save();
    }
}
