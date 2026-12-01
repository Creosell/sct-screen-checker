using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using ScreenChecker.Interfaces;

namespace ScreenChecker.Wrappers
    {
    /// <summary>
    /// <see cref="ILineProcessFactory"/> implementation over <see cref="Process"/>.
    /// </summary>
    public class LineProcessFactory : ILineProcessFactory
        {
        /// <inheritdoc/>
        public ILineProcess Start(string fileName, IReadOnlyList<string> arguments, string workingDirectory) =>
            new LineProcess(ProcessRunner.CreateStartInfo(fileName, arguments, workingDirectory));
        }

    /// <summary>
    /// <see cref="ILineProcess"/> implementation over <see cref="Process"/>. A reader loop hands every stdout line
    /// to the oldest unanswered request, so the answers match the requests by order. The process is released by
    /// the reader loop when the output ends, after <see cref="Dispose"/> closed or killed it.
    /// </summary>
    public sealed class LineProcess : ILineProcess
        {
        private static readonly TimeSpan _graceTime = TimeSpan.FromSeconds(1);

        private readonly Process _process;
        private readonly Queue<TaskCompletionSource<string>> _pending = new();
        private readonly object _gate = new();
        private readonly SemaphoreSlim _writeLock = new(1, 1);
        private readonly string _name;
        private bool _ended;
        private bool _stopped;

        /// <summary>
        /// Starts the process and begins reading its output.
        /// </summary>
        /// <param name="startInfo">Start info with redirected standard streams.</param>
        public LineProcess(ProcessStartInfo startInfo)
            {
            _name = Path.GetFileName(startInfo.FileName);
            _process = new Process { StartInfo = startInfo };
            _process.Start();
            _process.ErrorDataReceived += (_, _) => { };
            _process.BeginErrorReadLine();
            _ = Task.Run(ReadAnswersAsync);
            }

        /// <inheritdoc/>
        public bool IsRunning
            {
            get
                {
                lock (_gate)
                    {
                    return !_ended && !_stopped;
                    }
                }
            }

        /// <inheritdoc/>
        public async Task<string> RequestAsync(string requestLine, TimeSpan timeout, CancellationToken cancellationToken)
            {
            var answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

            await _writeLock.WaitAsync(cancellationToken);
            try
                {
                lock (_gate)
                    {
                    if (_ended || _stopped)
                        {
                        throw new IOException($"{_name} has ended.");
                        }

                    cancellationToken.ThrowIfCancellationRequested();
                    _pending.Enqueue(answer);
                    }

                // The write ignores the cancellation: a line that is queued but never written would shift the answers.
                await _process.StandardInput.WriteLineAsync(requestLine).WaitAsync(timeout);
                }
            catch (TimeoutException)
                {
                Stop(graceful: false);
                throw new TimeoutException($"{_name} did not accept the request within {timeout.TotalSeconds:0.#} s.");
                }
            catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
                {
                throw new IOException($"{_name} has ended.", ex);
                }
            finally
                {
                _writeLock.Release();
                }

            try
                {
                return await answer.Task.WaitAsync(timeout, cancellationToken);
                }
            catch (TimeoutException)
                {
                Stop(graceful: false);
                throw new TimeoutException($"{_name} did not answer within {timeout.TotalSeconds:0.#} s.");
                }
            }

        /// <summary>
        /// Closes the input so the program ends by itself, kills the process tree when it does not end within a second.
        /// Safe to call repeatedly and while requests are running (they fail with <see cref="IOException"/>).
        /// </summary>
        public void Dispose() => Stop(graceful: true);

        /// <summary>
        /// Ends the process once: gracefully (close the input, wait) or at once (kill the process tree).
        /// </summary>
        private void Stop(bool graceful)
            {
            lock (_gate)
                {
                if (_stopped)
                    {
                    return;
                    }

                _stopped = true;
                }

            try
                {
                if (graceful)
                    {
                    _process.StandardInput.Close();
                    if (_process.WaitForExit(_graceTime))
                        {
                        return;
                        }
                    }

                _process.Kill(entireProcessTree: true);
                }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or IOException or ObjectDisposedException)
                {
                }
            }

        /// <summary>
        /// Gives every stdout line to the oldest waiting request; when the output ends, fails the waiting ones and
        /// releases the process.
        /// </summary>
        private async Task ReadAnswersAsync()
            {
            try
                {
                while (await _process.StandardOutput.ReadLineAsync() is { } line)
                    {
                    TaskCompletionSource<string>? request;
                    lock (_gate)
                        {
                        _pending.TryDequeue(out request);
                        }

                    request?.TrySetResult(line);
                    }
                }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
                {
                }
            finally
                {
                lock (_gate)
                    {
                    _ended = true;
                    foreach (var request in _pending)
                        {
                        request.TrySetException(new IOException($"{_name} ended before it answered."));
                        _ = request.Task.Exception;
                        }

                    _pending.Clear();
                    }

                Stop(graceful: false);
                _process.Dispose();
                }
            }
        }
    }
