using System.Diagnostics;
using System.IO;
using System.Text;
using ScreenChecker.Interfaces;

namespace ScreenChecker.Wrappers
    {
    /// <summary>
    /// <see cref="IProcessRunner"/> implementation over <see cref="Process"/>.
    /// </summary>
    public class ProcessRunner : IProcessRunner
        {
        /// <inheritdoc/>
        public async Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, string standardInput, TimeSpan timeout, CancellationToken cancellationToken)
            {
            using var process = new Process { StartInfo = CreateStartInfo(fileName, arguments, workingDirectory) };
            process.Start();

            using var timeoutSource = new CancellationTokenSource(timeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
            try
                {
                var output = process.StandardOutput.ReadToEndAsync(linked.Token);
                var error = process.StandardError.ReadToEndAsync(linked.Token);
                await process.StandardInput.WriteAsync(standardInput.AsMemory(), linked.Token);
                process.StandardInput.Close();
                await process.WaitForExitAsync(linked.Token);
                return new ProcessResult(process.ExitCode, await output, await error);
                }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                Kill(process);
                throw new TimeoutException($"{Path.GetFileName(fileName)} did not finish within {timeout.TotalSeconds:0.#} s.");
                }
            catch (OperationCanceledException)
                {
                Kill(process);
                throw;
                }
            }

        /// <summary>
        /// Builds the start info of a hidden console program whose standard streams are redirected and read as UTF-8
        /// (the input is written without a BOM).
        /// </summary>
        /// <param name="fileName">Executable path.</param>
        /// <param name="arguments">Command line arguments.</param>
        /// <param name="workingDirectory">Working directory of the process.</param>
        /// <returns>The start info.</returns>
        internal static ProcessStartInfo CreateStartInfo(string fileName, IReadOnlyList<string> arguments, string workingDirectory)
            {
            var startInfo = new ProcessStartInfo(fileName)
                {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false),
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
                };
            foreach (var argument in arguments)
                {
                startInfo.ArgumentList.Add(argument);
                }

            return startInfo;
            }

        private static void Kill(Process process)
            {
            try
                {
                process.Kill(entireProcessTree: true);
                }
            catch (InvalidOperationException)
                {
                }
            }
        }
    }
