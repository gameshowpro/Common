namespace GameshowPro.Common.Test;

#if WPF
// The Windows configurations target a Windows-only TFM, so every test class is platform-specific (MSTEST0084).
[OSCondition(OperatingSystems.Windows)]
#endif
[TestClass]
public class TestRandomTriggerer
{
    /// <summary>
    /// The starting state is sent again a fixed delay after the last test edge, however late in the sequence that edge falls. It used to wait
    /// that delay plus the last edge's offset from the start, so a later edge meant a longer wait.
    /// </summary>
    [TestMethod]
    [DataRow(100)]
    [DataRow(900)]
    public void RestoreStepFollowsTheLastTestEdgeByTheRestoreDelay(int pressMilliseconds)
    {
        EdgeReport[] startingState = [new(1, 0, null, null, false, false, null)];
        TimeSpan press = TimeSpan.FromMilliseconds(pressMilliseconds);
        TriggerRandomRequest request = new([new TriggerDefinition(0, true)], press, press);
        Stopwatch clock = Stopwatch.StartNew();
        TimeSpan lastEdge = TimeSpan.Zero;
        int edges = 0;
        using ManualResetEventSlim finished = new();
        TimeSpan finishedAt = TimeSpan.Zero;
        EdgeReport[]? restored = null;

        RandomTriggerer triggerer = new(startingState, request, out bool success, out string? message);
        triggerer.ReportCallback += _ =>
        {
            lastEdge = clock.Elapsed;
            Interlocked.Increment(ref edges);
        };
        triggerer.Finished += state =>
        {
            finishedAt = clock.Elapsed;
            restored = state;
            finished.Set();
        };

        Assert.IsTrue(success, message);
        Assert.IsTrue(finished.Wait(TimeSpan.FromSeconds(10)), "The restore step never ran.");
        Assert.AreEqual(2, edges, "One press and one release are expected.");
        Assert.AreSame(startingState, restored);
        TimeSpan wait = finishedAt - lastEdge;
        // Timer callbacks can run late on a busy machine, never meaningfully early.
        Assert.IsTrue(wait >= RandomTriggerer.RestoreDelay - TimeSpan.FromMilliseconds(100) && wait <= RandomTriggerer.RestoreDelay + TimeSpan.FromMilliseconds(500),
            $"The restore step ran {wait.TotalMilliseconds:0} ms after the last test edge; expected about {RandomTriggerer.RestoreDelay.TotalMilliseconds:0} ms.");
        GC.KeepAlive(triggerer);
    }
}
