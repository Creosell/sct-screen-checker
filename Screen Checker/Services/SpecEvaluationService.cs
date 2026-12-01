using System.IO;
using System.IO.Abstractions;
using System.Text.Json;
using ScreenChecker.Interfaces;
using ScreenChecker.Models;

namespace ScreenChecker.Services
    {
    /// <summary>
    /// Evaluates a device with <c>Report Generator.exe --evaluate-server</c>, a process that stays alive between
    /// the requests (no interpreter start and no imports after every measurement), and parses its answer.
    /// When the server cannot be used (an older generator, a start failure) every request runs
    /// <c>Report Generator.exe --evaluate -</c> instead.
    /// </summary>
    public sealed class SpecEvaluationService : ISpecEvaluationService
        {
        private const string GeneratorFileName = ExternalApps.ReportGenerator;
        private const int MaxServerAttempts = 2;
        private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

        private readonly IFileSystem _fileSystem;
        private readonly IPathProvider _pathProvider;
        private readonly IProcessRunner _processRunner;
        private readonly ILineProcessFactory _lineProcessFactory;
        private readonly object _gate = new();
        private ILineProcess? _server;
        private bool _serverAnswered;
        private bool _serverUnsupported;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of SpecEvaluationService.
        /// </summary>
        /// <param name="fileSystem">File system abstraction.</param>
        /// <param name="pathProvider">Path provider used to locate the generator next to the application.</param>
        /// <param name="processRunner">Runner of the one-shot generator process (the fallback).</param>
        /// <param name="lineProcessFactory">Starter of the generator server process.</param>
        public SpecEvaluationService(IFileSystem fileSystem, IPathProvider pathProvider, IProcessRunner processRunner, ILineProcessFactory lineProcessFactory)
            {
            _fileSystem = fileSystem;
            _pathProvider = pathProvider;
            _processRunner = processRunner;
            _lineProcessFactory = lineProcessFactory;
            }

        /// <inheritdoc/>
        public async Task<SpecEvaluationOutcome> EvaluateAsync(string deviceJson, CancellationToken cancellationToken)
            {
            var generatorPath = _fileSystem.Path.Combine(_pathProvider.BaseDirectory, GeneratorFileName);
            if (!_fileSystem.File.Exists(generatorPath))
                {
                return new(null, $"{GeneratorFileName} not found");
                }

            try
                {
                if (await TryEvaluateOnServerAsync(generatorPath, deviceJson, cancellationToken) is { } served)
                    {
                    return served;
                    }

                var result = await _processRunner.RunAsync(generatorPath, ["--evaluate", "-"], _pathProvider.BaseDirectory, deviceJson, _timeout, cancellationToken);
                return Interpret(result);
                }
            catch (OperationCanceledException)
                {
                throw;
                }
            catch (Exception ex)
                {
                return new(null, ex.Message);
                }
            }

        /// <summary>
        /// Sends the device to the generator server, starting it when it is not running.
        /// </summary>
        /// <returns>
        /// The outcome; null when the server is not available and the request has to run one-shot. A server that
        /// ended after it had worked is started again and the request is repeated once.
        /// </returns>
        private async Task<SpecEvaluationOutcome?> TryEvaluateOnServerAsync(string generatorPath, string deviceJson, CancellationToken cancellationToken)
            {
            string request;
            try
                {
                using var document = JsonDocument.Parse(deviceJson);
                request = JsonSerializer.Serialize(document.RootElement);
                }
            catch (JsonException ex)
                {
                return new(null, $"invalid input: {ex.Message}");
                }

            for (var attempt = 0; attempt < MaxServerAttempts; attempt++)
                {
                var server = GetServer(generatorPath);
                if (server is null)
                    {
                    return null;
                    }

                try
                    {
                    var answer = await server.RequestAsync(request, _timeout, cancellationToken);
                    MarkAnswered(server);
                    return InterpretAnswer(answer);
                    }
                catch (IOException)
                    {
                    Discard(server);
                    }
                }

            return null;
            }

        /// <summary>
        /// Returns the running generator server, starting a new one when there is none or it has ended.
        /// </summary>
        /// <returns>The server; null when it is not supported or cannot be started.</returns>
        /// <exception cref="ObjectDisposedException">Thrown after the service was disposed.</exception>
        private ILineProcess? GetServer(string generatorPath)
            {
            lock (_gate)
                {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_serverUnsupported)
                    {
                    return null;
                    }

                if (_server is { IsRunning: true })
                    {
                    return _server;
                    }

                _server?.Dispose();
                _serverAnswered = false;
                try
                    {
                    _server = _lineProcessFactory.Start(generatorPath, ["--evaluate-server"], _pathProvider.BaseDirectory);
                    }
                catch (Exception)
                    {
                    _server = null;
                    }

                return _server;
                }
            }

        /// <summary>
        /// Remembers that the server delivered an answer, so its later end counts as a crash, not as a missing feature.
        /// </summary>
        private void MarkAnswered(ILineProcess server)
            {
            lock (_gate)
                {
                if (ReferenceEquals(_server, server))
                    {
                    _serverAnswered = true;
                    }
                }
            }

        /// <summary>
        /// Drops a server that ended. One that ended before its first answer is an older generator without the
        /// server mode, so the service stops starting it.
        /// </summary>
        private void Discard(ILineProcess server)
            {
            lock (_gate)
                {
                if (ReferenceEquals(_server, server))
                    {
                    _serverUnsupported = !_serverAnswered;
                    _server = null;
                    }
                }

            server.Dispose();
            }

        /// <inheritdoc/>
        public void Dispose()
            {
            ILineProcess? server;
            lock (_gate)
                {
                if (_disposed)
                    {
                    return;
                    }

                _disposed = true;
                server = _server;
                _server = null;
                }

            server?.Dispose();
            }

        private static SpecEvaluationOutcome InterpretAnswer(string answer)
            {
            using var document = JsonDocument.Parse(answer);
            var code = document.RootElement.GetProperty("code").GetInt32();
            var result = document.RootElement.GetProperty("result").GetRawText();
            return Interpret(new ProcessResult(code, result, string.Empty));
            }

        private static SpecEvaluationOutcome Interpret(ProcessResult result) =>
            result.ExitCode == 0
                ? new(SpecEvaluation.Parse(result.StandardOutput), null)
                : new(null, ReadError(result));

        private static string ReadError(ProcessResult result)
            {
            try
                {
                using var document = JsonDocument.Parse(result.StandardOutput);
                if (document.RootElement.TryGetProperty("error", out var error) && error.GetString() is { } message)
                    {
                    return message;
                    }
                }
            catch (JsonException)
                {
                }

            return $"{GeneratorFileName} exited with code {result.ExitCode}";
            }
        }
    }
