using ScreenChecker.Interfaces;
using ScreenChecker.Wrappers;

namespace ScreenChecker.UnitTests.ServicesTests
    {
    /// <summary>
    /// Tests of <see cref="LineProcess"/> against a real console program (a PowerShell loop that answers every line).
    /// </summary>
    [TestFixture]
    public class LineProcessTests
        {
        private const string EchoLoop = "while (($line = [Console]::In.ReadLine()) -ne $null) { [Console]::Out.WriteLine('echo:' + $line) }";
        private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

        private ILineProcess Start(string script) =>
            new LineProcessFactory().Start("powershell.exe", ["-NoProfile", "-NonInteractive", "-Command", script], Environment.CurrentDirectory);

        [Test]
        public async Task RequestAsync_OverlappingRequests_AreAnsweredInOrder()
            {
            using var process = Start(EchoLoop);

            var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => process.RequestAsync($"line{i}", _timeout, CancellationToken.None)));

            Assert.That(answers, Is.EqualTo(Enumerable.Range(0, 5).Select(i => $"echo:line{i}")));
            Assert.That(process.IsRunning, Is.True);
            }

        [Test]
        public async Task RequestAsync_AbandonedRequest_DoesNotShiftTheNextAnswer()
            {
            using var process = Start(EchoLoop);
            using var cancelled = new CancellationTokenSource();

            var abandoned = process.RequestAsync("first", _timeout, cancelled.Token);
            await cancelled.CancelAsync();
            var next = await process.RequestAsync("second", _timeout, CancellationToken.None);

            Assert.That(next, Is.EqualTo("echo:second"));
            Assert.That(abandoned.IsCompleted, Is.True);
            }

        [Test]
        public void RequestAsync_ProcessEndsWithoutAnswering_ThrowsIOException()
            {
            using var process = Start("[Console]::In.ReadLine() | Out-Null");

            Assert.ThrowsAsync<IOException>(() => process.RequestAsync("x", _timeout, CancellationToken.None));
            Assert.That(process.IsRunning, Is.False);
            }

        [Test]
        public async Task Dispose_ClosesTheInputSoTheProgramEndsByItself()
            {
            var process = Start(EchoLoop);
            await process.RequestAsync("warm", _timeout, CancellationToken.None);

            process.Dispose();
            process.Dispose();

            Assert.That(process.IsRunning, Is.False);
            Assert.ThrowsAsync<IOException>(() => process.RequestAsync("late", _timeout, CancellationToken.None));
            }

        [Test]
        public async Task Dispose_WhileRequestsAreRunning_EveryRequestEndsWithAnAnswerOrAnIOException()
            {
            var process = Start(EchoLoop);
            await process.RequestAsync("warm", _timeout, CancellationToken.None);

            var requests = Enumerable.Range(0, 50).Select(i => Task.Run(async () =>
                {
                try
                    {
                    return await process.RequestAsync($"line{i}", _timeout, CancellationToken.None);
                    }
                catch (IOException)
                    {
                    return null;
                    }
                })).ToList();
            process.Dispose();

            await Task.WhenAny(Task.WhenAll(requests), Task.Delay(_timeout));

            Assert.That(requests.All(r => r.IsCompleted), Is.True, "a request is still waiting after Dispose");
            Assert.That(requests.Select(r => r.Result).OfType<string>(), Has.All.StartWith("echo:line"));
            }

        [Test]
        public void RequestAsync_NoAnswerInTime_KillsTheProcessAndThrowsTimeout()
            {
            using var process = Start("Start-Sleep -Seconds 60");

            Assert.ThrowsAsync<TimeoutException>(() => process.RequestAsync("x", TimeSpan.FromMilliseconds(500), CancellationToken.None));
            Assert.That(() => process.IsRunning, Is.False.After(10000, 100));
            }
        }
    }
