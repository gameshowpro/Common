namespace GameshowPro.Common.Blazor.Test;

/// <summary>The About dialog's notice mode: opened by the app with its dismiss button locked, and a deliberate open unchanged.</summary>
[TestClass]
public class AboutNoticeTests
{
    private const string DialogModule = "./_content/GameshowPro.Common.Blazor/gsp-dialog.js";

    /// <summary>A clock the test moves by hand; timers fire when it is advanced past them.</summary>
    private sealed class ManualTimeProvider : TimeProvider
    {
        private readonly List<ManualTimer> _timers = [];
        private DateTimeOffset _now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            ManualTimer timer = new(this, callback, state);
            timer.Change(dueTime, period);
            lock (_timers)
            {
                _timers.Add(timer);
            }
            return timer;
        }

        /// <summary>Waits until some timer is pending, so a clock move cannot race the component arming its next delay.</summary>
        public void AdvanceWhenArmed(TimeSpan by)
        {
            Assert.IsTrue(SpinWait.SpinUntil(() =>
            {
                lock (_timers)
                {
                    return _timers.Any(t => t.Due is not null);
                }
            }, TimeSpan.FromSeconds(5)), "the component armed no timer");
            Advance(by);
        }

        public void Advance(TimeSpan by)
        {
            // The clock reads the target while the timers fire, as a real clock that woke late would.
            DateTimeOffset target = _now + by;
            _now = target;
            while (true)
            {
                ManualTimer? next;
                lock (_timers)
                {
                    next = _timers.Where(t => t.Due is not null && t.Due <= target).OrderBy(t => t.Due).FirstOrDefault();
                }
                if (next is null)
                {
                    break;
                }
                next.Fire();
            }
        }

        private sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
        {
            public DateTimeOffset? Due { get; private set; }
            private TimeSpan _period = Timeout.InfiniteTimeSpan;

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : owner._now + dueTime;
                _period = period;
                return true;
            }

            public void Fire()
            {
                Due = _period == Timeout.InfiniteTimeSpan || _period == TimeSpan.Zero ? null : Due + _period;
                callback(state);
            }

            public void Dispose() => Due = null;
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private static BunitContext CreateContext(ManualTimeProvider? time = null)
    {
        BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddGspHouseStyle();
        context.Services.AddSingleton(sp => GspAppInfo.Resolve(sp.GetRequiredService<GspHouseOptions>(), typeof(AboutNoticeTests).Assembly));
        if (time is not null)
        {
            context.Services.AddSingleton<TimeProvider>(time);
        }
        return context;
    }

    private static string ButtonText(IRenderedComponent<GspAboutDialog> cut) => cut.Find(".gsp-dialog-foot button").TextContent.Trim();

    private static bool ButtonDisabled(IRenderedComponent<GspAboutDialog> cut) => cut.Find(".gsp-dialog-foot button").HasAttribute("disabled");

    private static IRenderedComponent<GspAboutDialog> RenderDialog(BunitContext context) =>
        context.Render<GspAboutDialog>(p => p.Add(d => d.Notice, b => b.AddMarkupContent(0, "<p id=\"notice\">Evaluation</p>")));

    [TestMethod]
    public async Task A_deliberate_open_is_unchanged()
    {
        await using BunitContext context = CreateContext();
        BunitJSModuleInterop module = context.JSInterop.SetupModule(DialogModule);
        module.SetupVoid("showModal", _ => true).SetVoidResult();
        IRenderedComponent<GspAboutDialog> cut = RenderDialog(context);
        GspRuntimeState state = context.Services.GetRequiredService<GspRuntimeState>();

        state.RequestAbout();

        cut.WaitForAssertion(() => Assert.IsTrue(state.AboutOpen));
        Assert.AreEqual("Close", ButtonText(cut));
        Assert.IsFalse(ButtonDisabled(cut));
        Assert.IsTrue(cut.Find(".gsp-dialog-foot button").HasAttribute("autofocus"));
        Assert.IsEmpty(cut.FindAll(".gsp-about-notice"), "the notice only shows for a notice");
        Assert.AreEqual(false, module.Invocations["showModal"].Single().Arguments[1]);
    }

    [TestMethod]
    public async Task A_notice_shows_a_disabled_button_with_the_remaining_seconds_and_passes_the_locked_flag()
    {
        ManualTimeProvider time = new();
        await using BunitContext context = CreateContext(time);
        BunitJSModuleInterop module = context.JSInterop.SetupModule(DialogModule);
        module.SetupVoid("showModal", _ => true).SetVoidResult();
        IRenderedComponent<GspAboutDialog> cut = RenderDialog(context);
        GspRuntimeState state = context.Services.GetRequiredService<GspRuntimeState>();

        state.RequestAboutNotice(TimeSpan.FromSeconds(30));

        cut.WaitForAssertion(() => Assert.IsTrue(state.AboutOpen));
        Assert.AreEqual("OK (30)", ButtonText(cut));
        Assert.IsTrue(ButtonDisabled(cut));
        Assert.AreEqual("button", cut.Find(".gsp-dialog-foot button").GetAttribute("type"));
        Assert.AreEqual("Evaluation", cut.Find(".gsp-about-notice #notice").TextContent);
        Assert.AreEqual("-1", cut.Find(".gsp-about-notice").GetAttribute("tabindex"));
        Assert.IsEmpty(cut.FindAll("[aria-live]"), "the countdown is not a live region");
        Assert.AreEqual(true, module.Invocations["showModal"].Single().Arguments[1]);
    }

    [TestMethod]
    public async Task The_countdown_ticks_and_the_button_enables_when_the_time_has_passed()
    {
        ManualTimeProvider time = new();
        await using BunitContext context = CreateContext(time);
        BunitJSModuleInterop module = context.JSInterop.SetupModule(DialogModule);
        module.SetupVoid("showModal", _ => true).SetVoidResult();
        module.SetupVoid("setLocked", _ => true).SetVoidResult();
        module.SetupVoid("focusDismiss", _ => true).SetVoidResult();
        IRenderedComponent<GspAboutDialog> cut = RenderDialog(context);
        GspRuntimeState state = context.Services.GetRequiredService<GspRuntimeState>();
        state.RequestAboutNotice(TimeSpan.FromSeconds(30));
        cut.WaitForAssertion(() => Assert.AreEqual("OK (30)", ButtonText(cut)));

        // One second per step, waiting for the component to arm its next one-second delay before moving the clock again.
        for (int remaining = 29; remaining >= 27; remaining--)
        {
            time.AdvanceWhenArmed(TimeSpan.FromSeconds(1));
            cut.WaitForAssertion(() => Assert.AreEqual($"OK ({remaining})", ButtonText(cut)));
        }
        Assert.IsTrue(ButtonDisabled(cut));

        // A late wake-up skips ahead: the end time is absolute, so the button unlocks all the same.
        time.AdvanceWhenArmed(TimeSpan.FromSeconds(27));
        cut.WaitForAssertion(() => Assert.AreEqual("OK", ButtonText(cut)));
        Assert.IsFalse(ButtonDisabled(cut));
        Assert.AreEqual("submit", cut.Find(".gsp-dialog-foot button").GetAttribute("type"));
        Assert.AreEqual(false, module.Invocations["setLocked"].Single().Arguments[1]);
        cut.WaitForAssertion(() => module.VerifyInvoke("focusDismiss"));
    }

    [TestMethod]
    public async Task Releasing_the_lock_enables_the_button_early()
    {
        ManualTimeProvider time = new();
        await using BunitContext context = CreateContext(time);
        BunitJSModuleInterop module = context.JSInterop.SetupModule(DialogModule);
        module.SetupVoid("showModal", _ => true).SetVoidResult();
        module.SetupVoid("setLocked", _ => true).SetVoidResult();
        IRenderedComponent<GspAboutDialog> cut = RenderDialog(context);
        GspRuntimeState state = context.Services.GetRequiredService<GspRuntimeState>();
        state.RequestAboutNotice(TimeSpan.FromSeconds(30));
        cut.WaitForAssertion(() => Assert.IsTrue(ButtonDisabled(cut)));

        state.ReleaseAboutLock();

        cut.WaitForAssertion(() => Assert.AreEqual("OK", ButtonText(cut)));
        Assert.IsFalse(ButtonDisabled(cut));
        Assert.IsNotEmpty(cut.FindAll(".gsp-about-notice"), "the notice stays until the dialog closes");
    }

    [TestMethod]
    public async Task Closed_reports_whether_the_dialog_was_a_notice_and_open_tracks_the_state()
    {
        ManualTimeProvider time = new();
        await using BunitContext context = CreateContext(time);
        BunitJSModuleInterop module = context.JSInterop.SetupModule(DialogModule);
        module.SetupVoid("showModal", _ => true).SetVoidResult();
        IRenderedComponent<GspAboutDialog> cut = RenderDialog(context);
        GspRuntimeState state = context.Services.GetRequiredService<GspRuntimeState>();
        List<bool> closed = [];
        state.AboutClosed += closed.Add;
        Assert.IsFalse(state.AboutOpen);

        state.RequestAboutNotice(TimeSpan.Zero);
        cut.WaitForAssertion(() => Assert.IsTrue(state.AboutOpen));
        Assert.AreEqual("OK", ButtonText(cut), "a zero lock opens an unlocked notice");
        await cut.InvokeAsync(cut.Instance.OnDialogClosed);
        Assert.IsFalse(state.AboutOpen);
        Assert.AreSequenceEqual([true], closed);

        state.RequestAbout();
        cut.WaitForAssertion(() => Assert.IsTrue(state.AboutOpen));
        Assert.AreEqual("Close", ButtonText(cut));
        await cut.InvokeAsync(cut.Instance.OnDialogClosed);
        Assert.IsFalse(state.AboutOpen);
        Assert.AreSequenceEqual([true, false], closed);
    }

    [TestMethod]
    public async Task A_notice_requested_while_about_is_open_deliberately_locks_it_in_place()
    {
        ManualTimeProvider time = new();
        await using BunitContext context = CreateContext(time);
        BunitJSModuleInterop module = context.JSInterop.SetupModule(DialogModule);
        module.SetupVoid("showModal", _ => true).SetVoidResult();
        IRenderedComponent<GspAboutDialog> cut = RenderDialog(context);
        GspRuntimeState state = context.Services.GetRequiredService<GspRuntimeState>();
        List<bool> closed = [];
        state.AboutClosed += closed.Add;
        state.RequestAbout();
        cut.WaitForAssertion(() => Assert.AreEqual("Close", ButtonText(cut)));

        state.RequestAboutNotice(TimeSpan.FromSeconds(10));

        cut.WaitForAssertion(() => Assert.AreEqual("OK (10)", ButtonText(cut)));
        Assert.IsTrue(state.AboutOpen);
        Assert.IsEmpty(closed);
        await cut.InvokeAsync(cut.Instance.OnDialogClosed);
        Assert.AreSequenceEqual([true], closed);
    }
}
