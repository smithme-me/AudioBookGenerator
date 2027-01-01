namespace AudioBookGenerator.Data;

/// <summary>TTS Server Manager, the app that installs, starts and stops the speech servers of this computer.</summary>
public interface IServerManager
{
    /// <summary>The list of the user. It takes some seconds, and can start WSL.</summary>
    /// <exception cref="DataException">The list cannot be read.</exception>
    Task<IReadOnlyList<ListedServer>> GetServersAsync(CancellationToken cancellationToken);

    /// <summary>Stops the other servers of the list first, and ends when the server answers.</summary>
    /// <exception cref="DataException">The server did not start.</exception>
    Task<ServerStart> StartAsync(string name, CancellationToken cancellationToken);

    /// <summary>Ends when the graphics card is free.</summary>
    /// <exception cref="DataException">The server did not stop.</exception>
    Task StopAsync(string name, CancellationToken cancellationToken);

    /// <summary>Shows the user what the servers do, with an icon in the tray.</summary>
    /// <returns>False when the icon was already there.</returns>
    /// <exception cref="DataException">The OS has no tray, or the app does not start.</exception>
    Task<bool> ShowIconAsync(CancellationToken cancellationToken);

    /// <summary>The icon stays while the user has the window open.</summary>
    /// <exception cref="DataException">The app did not end.</exception>
    Task HideIconAsync(CancellationToken cancellationToken);

    /// <summary>Opens the window, and ends when the user ends the app.</summary>
    /// <exception cref="DataException">The app does not start.</exception>
    Task OpenAsync(CancellationToken cancellationToken);
}
