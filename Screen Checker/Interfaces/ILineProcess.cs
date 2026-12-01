namespace ScreenChecker.Interfaces
    {
    /// <summary>
    /// A running console program that answers every line written to its stdin with exactly one line on its stdout,
    /// in the order of the requests.
    /// </summary>
    public interface ILineProcess : IDisposable
        {
        /// <summary>
        /// True until the process has ended or was killed.
        /// </summary>
        bool IsRunning { get; }

        /// <summary>
        /// Writes the request line and waits for its answer line. Requests may overlap; an abandoned request
        /// (cancelled by the caller) does not disturb the answers of the others.
        /// </summary>
        /// <param name="requestLine">One line of text (UTF-8, no line break inside).</param>
        /// <param name="timeout">Maximum wait for the answer; the process tree is killed when it is exceeded.</param>
        /// <param name="cancellationToken">Token that abandons the wait for the answer.</param>
        /// <returns>The answer line.</returns>
        /// <exception cref="TimeoutException">Thrown when no answer arrives within the timeout.</exception>
        /// <exception cref="IOException">Thrown when the process ended before it answered.</exception>
        Task<string> RequestAsync(string requestLine, TimeSpan timeout, CancellationToken cancellationToken);
        }

    /// <summary>
    /// Starts <see cref="ILineProcess"/> instances.
    /// </summary>
    public interface ILineProcessFactory
        {
        /// <summary>
        /// Starts the program and keeps it running.
        /// </summary>
        /// <param name="fileName">Executable path.</param>
        /// <param name="arguments">Command line arguments.</param>
        /// <param name="workingDirectory">Working directory of the process.</param>
        /// <returns>The running process.</returns>
        ILineProcess Start(string fileName, IReadOnlyList<string> arguments, string workingDirectory);
        }
    }
