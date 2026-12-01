using System.IO.Abstractions.TestingHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScreenChecker.DebugTools;
using ScreenChecker.Interfaces;
using ScreenChecker.Models;
using ScreenChecker.Services;

namespace ScreenChecker.UnitTests.ServicesTests
    {
    [TestFixture]
    public class SpecEvaluationServiceTests
        {
        private const string BaseDirectory = @"C:\App";
        private const string GeneratorPath = @"C:\App\Report Generator.exe";
        private const string Result = """{"schema": 1, "device": "PASS", "complete": true, "checks": []}""";

        private MockFileSystem _fileSystem;
        private Mock<IProcessRunner> _runner;
        private Mock<ILineProcessFactory> _factory;
        private SpecEvaluationService _service;

        [SetUp]
        public void Setup()
            {
            _fileSystem = new MockFileSystem();
            _fileSystem.AddFile(GeneratorPath, new MockFileData(string.Empty));
            _runner = new Mock<IProcessRunner>();
            _factory = new Mock<ILineProcessFactory>();
            _factory.Setup(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>())).Throws(new InvalidOperationException("no server"));
            var pathProvider = new Mock<IPathProvider>();
            pathProvider.SetupGet(p => p.BaseDirectory).Returns(BaseDirectory);
            _service = new SpecEvaluationService(_fileSystem, pathProvider.Object, _runner.Object, _factory.Object);
            }

        [TearDown]
        public void TearDown() => _service.Dispose();

        private void SetupRun(ProcessResult result) =>
            _runner.Setup(r => r.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);

        private Mock<ILineProcess> SetupServer(params string[] answers)
            {
            var server = new Mock<ILineProcess>();
            server.SetupGet(p => p.IsRunning).Returns(true);
            var queue = new Queue<string>(answers);
            server.Setup(p => p.RequestAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .Returns(() => Task.FromResult(queue.Dequeue()));
            _factory.Reset();
            _factory.Setup(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>())).Returns(server.Object);
            return server;
            }

        [Test]
        public async Task EvaluateAsync_ServerAvailable_SendsOneCompactLineAndReusesTheServer()
            {
            var answer = $$"""{"code": 0, "result": {{Result}}}""";
            var server = SetupServer(answer, answer);

            var first = await _service.EvaluateAsync("{\n  \"SerialNumber\": \"1\"\n}", CancellationToken.None);
            var second = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(first.Evaluation!.Verdict, Is.EqualTo(SpecVerdict.Pass));
            Assert.That(second.Error, Is.Null);
            _factory.Verify(f => f.Start(GeneratorPath, It.Is<IReadOnlyList<string>>(a => a.SequenceEqual(new[] { "--evaluate-server" })), BaseDirectory), Times.Once);
            server.Verify(p => p.RequestAsync("{\"SerialNumber\":\"1\"}", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
            _runner.VerifyNoOtherCalls();
            }

        [Test]
        public async Task EvaluateAsync_ServerReportsAnError_ReturnsTheGeneratorError()
            {
            SetupServer("""{"code": 3, "result": {"schema": 1, "error": "spec not found: X"}}""");

            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Evaluation, Is.Null);
            Assert.That(outcome.Error, Is.EqualTo("spec not found: X"));
            }

        [Test]
        public async Task EvaluateAsync_ServerEndedAfterAnswering_IsStartedAgain()
            {
            var answer = $$"""{"code": 0, "result": {{Result}}}""";
            var server = SetupServer(answer);
            await _service.EvaluateAsync("{}", CancellationToken.None);
            server.SetupGet(p => p.IsRunning).Returns(false);
            var restarted = SetupServer(answer);

            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Error, Is.Null);
            server.Verify(p => p.Dispose(), Times.Once);
            restarted.Verify(p => p.RequestAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
            }

        [Test]
        public async Task EvaluateAsync_ServerEndsBeforeAnswering_RunsOneShotAndDoesNotStartItAgain()
            {
            var server = new Mock<ILineProcess>();
            server.SetupGet(p => p.IsRunning).Returns(true);
            server.Setup(p => p.RequestAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("ended"));
            _factory.Reset();
            _factory.Setup(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>())).Returns(server.Object);
            SetupRun(new ProcessResult(0, Result, string.Empty));

            var first = await _service.EvaluateAsync("{}", CancellationToken.None);
            var second = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(first.Error, Is.Null);
            Assert.That(second.Error, Is.Null);
            _factory.Verify(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()), Times.Once);
            _runner.Verify(r => r.RunAsync(GeneratorPath, It.IsAny<IReadOnlyList<string>>(), BaseDirectory, "{}", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
            }

        [Test]
        public async Task EvaluateAsync_ServerCrashedAfterWorking_IsRestartedAndTheRequestRepeated()
            {
            var answer = $$"""{"code": 0, "result": {{Result}}}""";
            var crashing = new Mock<ILineProcess>();
            crashing.SetupGet(p => p.IsRunning).Returns(true);
            crashing.SetupSequence(p => p.RequestAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(answer)
                .ThrowsAsync(new IOException("crashed"));
            var restarted = new Mock<ILineProcess>();
            restarted.SetupGet(p => p.IsRunning).Returns(true);
            restarted.Setup(p => p.RequestAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ReturnsAsync(answer);
            _factory.Reset();
            _factory.SetupSequence(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()))
                .Returns(crashing.Object)
                .Returns(restarted.Object);

            await _service.EvaluateAsync("{}", CancellationToken.None);
            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Error, Is.Null);
            crashing.Verify(p => p.Dispose(), Times.Once);
            restarted.Verify(p => p.RequestAsync("{}", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
            _runner.VerifyNoOtherCalls();
            }

        [Test]
        public async Task EvaluateAsync_RestartedServerFailsToo_RunsOneShot()
            {
            var answer = $$"""{"code": 0, "result": {{Result}}}""";
            var first = new Mock<ILineProcess>();
            first.SetupGet(p => p.IsRunning).Returns(true);
            first.SetupSequence(p => p.RequestAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(answer)
                .ThrowsAsync(new IOException("crashed"));
            var second = new Mock<ILineProcess>();
            second.SetupGet(p => p.IsRunning).Returns(true);
            second.Setup(p => p.RequestAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("crashed"));
            _factory.Reset();
            _factory.SetupSequence(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()))
                .Returns(first.Object)
                .Returns(second.Object);
            SetupRun(new ProcessResult(0, Result, string.Empty));

            await _service.EvaluateAsync("{}", CancellationToken.None);
            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Error, Is.Null);
            _factory.Verify(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()), Times.Exactly(2));
            _runner.Verify(r => r.RunAsync(GeneratorPath, It.IsAny<IReadOnlyList<string>>(), BaseDirectory, "{}", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
            }

        [Test]
        public async Task EvaluateAsync_ServerTimeout_ReturnsAnErrorWithoutRunningOneShot()
            {
            var server = SetupServer();
            server.Setup(p => p.RequestAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException("Report Generator.exe did not answer within 5 s."));

            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Error, Does.Contain("did not answer"));
            _runner.VerifyNoOtherCalls();
            }

        [Test]
        public async Task Dispose_EndsTheServerOnceAndLaterRequestsReturnAnError()
            {
            var server = SetupServer($$"""{"code": 0, "result": {{Result}}}""");
            await _service.EvaluateAsync("{}", CancellationToken.None);

            _service.Dispose();
            _service.Dispose();
            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            server.Verify(p => p.Dispose(), Times.Once);
            Assert.That(outcome.Evaluation, Is.Null);
            Assert.That(outcome.Error, Is.Not.Null.And.Not.Empty);
            _factory.Verify(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()), Times.Once);
            }

        [Test]
        public void Dispose_ContainerDisposesTheTracedService()
            {
            var service = new Mock<ISpecEvaluationService>();
            var provider = new ServiceCollection()
                .AddSingleton(_ => TracingProxy.Wrap(service.Object))
                .BuildServiceProvider();
            provider.GetRequiredService<ISpecEvaluationService>();

            provider.Dispose();

            service.Verify(s => s.Dispose(), Times.Once);
            }

        [Test]
        public void Dispose_WithoutServer_DoesNothing()
            {
            Assert.DoesNotThrow(() => _service.Dispose());
            _factory.VerifyNoOtherCalls();
            }

        [Test]
        public async Task EvaluateAsync_OverlappingRequests_StartOneServer()
            {
            var answer = $$"""{"code": 0, "result": {{Result}}}""";
            SetupServer(Enumerable.Repeat(answer, 20).ToArray());

            var outcomes = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => _service.EvaluateAsync("{}", CancellationToken.None))));

            Assert.That(outcomes.All(o => o.Error is null), Is.True);
            _factory.Verify(f => f.Start(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()), Times.Once);
            }

        [Test]
        public async Task EvaluateAsync_InvalidJson_ReturnsAnErrorWithoutStartingAnything()
            {
            var outcome = await _service.EvaluateAsync("{not json", CancellationToken.None);

            Assert.That(outcome.Error, Does.StartWith("invalid input"));
            _factory.VerifyNoOtherCalls();
            _runner.VerifyNoOtherCalls();
            }

        [Test]
        public async Task EvaluateAsync_RunsTheGeneratorInEvaluateModeAndFeedsTheJsonThroughStdin()
            {
            SetupRun(new ProcessResult(0, Result, string.Empty));

            var outcome = await _service.EvaluateAsync("{\"SerialNumber\":\"1\"}", CancellationToken.None);

            Assert.That(outcome.Error, Is.Null);
            Assert.That(outcome.Evaluation!.Verdict, Is.EqualTo(SpecVerdict.Pass));
            _runner.Verify(r => r.RunAsync(GeneratorPath, It.Is<IReadOnlyList<string>>(a => a.SequenceEqual(new[] { "--evaluate", "-" })),
                BaseDirectory, "{\"SerialNumber\":\"1\"}", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
            }

        [Test]
        public async Task EvaluateAsync_GeneratorMissing_ReportsItWithoutRunningAnything()
            {
            _fileSystem.RemoveFile(GeneratorPath);

            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Evaluation, Is.Null);
            Assert.That(outcome.Error, Does.Contain("Report Generator.exe"));
            _runner.VerifyNoOtherCalls();
            }

        [Test]
        public async Task EvaluateAsync_NonZeroExit_ReturnsTheGeneratorError()
            {
            SetupRun(new ProcessResult(3, """{"schema": 1, "error": "spec not found: X"}""", string.Empty));

            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Evaluation, Is.Null);
            Assert.That(outcome.Error, Is.EqualTo("spec not found: X"));
            }

        [Test]
        public async Task EvaluateAsync_NonZeroExitWithoutJson_ReturnsTheExitCode()
            {
            SetupRun(new ProcessResult(1, "Traceback...", "boom"));

            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Error, Does.Contain("code 1"));
            }

        [Test]
        public async Task EvaluateAsync_UnreadableAnswer_ReturnsAnError()
            {
            SetupRun(new ProcessResult(0, "garbage", string.Empty));

            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Evaluation, Is.Null);
            Assert.That(outcome.Error, Is.Not.Null.And.Not.Empty);
            }

        [Test]
        public async Task EvaluateAsync_Timeout_ReturnsAnErrorInsteadOfThrowing()
            {
            _runner.Setup(r => r.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new TimeoutException("Report Generator.exe did not finish within 5 s."));

            var outcome = await _service.EvaluateAsync("{}", CancellationToken.None);

            Assert.That(outcome.Error, Does.Contain("did not finish"));
            }

        [Test]
        public void EvaluateAsync_Cancellation_Propagates()
            {
            _runner.Setup(r => r.RunAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new OperationCanceledException());

            Assert.CatchAsync<OperationCanceledException>(() => _service.EvaluateAsync("{}", new CancellationToken(true)));
            }
        }
    }
