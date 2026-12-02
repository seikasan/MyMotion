using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MyMotion.Tests
{
    public sealed class LoopCompletionBoundaryTests
    {
        [Test]
        public void MotionData_Uses80BytesPerEntry()
        {
            Assert.That(Internal.MotionWorld.DataStrideBytes, Is.EqualTo(80));
        }

        private static IEnumerable<TestCaseData> LoopCompletionCases()
        {
            foreach (LoopType loopType in new[]
            {
                LoopType.Restart,
                LoopType.Flip,
                LoopType.Incremental,
                LoopType.Yoyo
            })
            {
                for (int loops = 1; loops <= 25; loops++)
                {
                    yield return new TestCaseData(loopType, loops)
                        .SetName($"LoopCompletion_{loopType}_{loops}Loops");
                }
            }
        }

        [TestCaseSource(nameof(LoopCompletionCases))]
        public void EveryLoopType_CompletesAtItsFinalBoundary(LoopType loopType, int loops)
        {
            using var dispatcher = new ManualMotionDispatcher();
            const float start = 2f;
            const float end = 5f;
            const float duration = 0.75f;
            const float delay = 0.25f;
            const double finalTime = duration + delay;
            int loopCallbackCount = 0;
            int lastReportedLoop = 0;
            int completeCallbackCount = 0;
            int bindingCount = 0;
            float value = float.NaN;

            MotionHandle handle = MMotion.Create(start, end, duration)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithDelay(delay, DelayType.EveryLoop, skipValuesDuringDelay: false)
                .WithLoops(loops, loopType)
                .WithOnLoopComplete(completed =>
                {
                    loopCallbackCount++;
                    lastReportedLoop = completed;
                })
                .WithOnComplete(() => completeCallbackCount++)
                .Bind(next =>
                {
                    value = next;
                    bindingCount++;
                })
                .Preserve();

            dispatcher.Update(finalTime * loops - 0.0001d);

            Assert.That(handle.Time, Is.EqualTo(finalTime * loops - 0.0001d).Within(1e-9d));
            Assert.That(handle.CompletedLoops, Is.EqualTo(loops - 1));
            Assert.That(handle.IsPlaying(), Is.True);
            Assert.That(completeCallbackCount, Is.Zero);
            if (loops > 1)
            {
                Assert.That(loopCallbackCount, Is.EqualTo(1));
                Assert.That(lastReportedLoop, Is.EqualTo(loops - 1));
            }

            dispatcher.Update(0.0001d);

            float expectedFinalValue = loopType switch
            {
                LoopType.Restart => end,
                LoopType.Flip or LoopType.Yoyo => loops % 2 == 0 ? start : end,
                LoopType.Incremental => start + (end - start) * loops,
                _ => end
            };
            Assert.That(handle.Time, Is.EqualTo(finalTime * loops).Within(1e-9d));
            Assert.That(handle.CompletedLoops, Is.EqualTo(loops));
            Assert.That(handle.IsActive(), Is.True);
            Assert.That(handle.IsPlaying(), Is.False);
            Assert.That(value, Is.EqualTo(expectedFinalValue).Within(0.001f));
            Assert.That(loopCallbackCount, Is.EqualTo(loops == 1 ? 1 : 2));
            Assert.That(lastReportedLoop, Is.EqualTo(loops));
            Assert.That(completeCallbackCount, Is.EqualTo(1));

            int bindingCountAtCompletion = bindingCount;
            dispatcher.Update(0d);
            Assert.That(bindingCount, Is.EqualTo(bindingCountAtCompletion + 1));
            Assert.That(loopCallbackCount, Is.EqualTo(loops == 1 ? 1 : 2));
            Assert.That(completeCallbackCount, Is.EqualTo(1));
        }

        [TestCase(65535, 65535d)]
        [TestCase(65536, 65536d)]
        [TestCase(65537, 65537d)]
        [TestCase(int.MaxValue, 2147483648d)]
        public void Update_ReportsFullLoopCountAtCompletion(int loops, double elapsed)
        {
            using var dispatcher = new ManualMotionDispatcher();
            int lastReportedLoop = 0;
            int completeCallbackCount = 0;
            MotionHandle handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithLoops(loops)
                .WithOnLoopComplete(completed => lastReportedLoop = completed)
                .WithOnComplete(() => completeCallbackCount++)
                .RunWithoutBinding()
                .Preserve();

            dispatcher.Update(elapsed);

            Assert.That(handle.IsActive(), Is.True);
            Assert.That(handle.IsPlaying(), Is.False);
            Assert.That(handle.CompletedLoops, Is.EqualTo(loops));
            Assert.That(lastReportedLoop, Is.EqualTo(loops));
            Assert.That(completeCallbackCount, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Update_CustomIncrementalEaseKeepsItsValueAcross65536Loops(bool useAdapter)
        {
            using var dispatcher = new ManualMotionDispatcher();
            var notifications = new List<int>();
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            float value = -1f;
            MotionHandle handle = useAdapter
                ? MMotion.Create<float, NoOptions, LinearAdapter>(0f, 1f, 1f)
                    .WithScheduler(dispatcher.Scheduler)
                    .WithImmediateBind(false)
                    .WithEase(curve)
                    .WithLoops(65537, LoopType.Incremental)
                    .WithOnLoopComplete(notifications.Add)
                    .Bind(next => value = next)
                    .Preserve()
                : MMotion.Create(0f, 1f, 1f)
                    .WithScheduler(dispatcher.Scheduler)
                    .WithImmediateBind(false)
                    .WithEase(curve)
                    .WithLoops(65537, LoopType.Incremental)
                    .WithOnLoopComplete(notifications.Add)
                    .Bind(next => value = next)
                    .Preserve();

            dispatcher.Update(65535.5d);
            Assert.That(handle.CompletedLoops, Is.EqualTo(65535));
            Assert.That(value, Is.EqualTo(65535.5f));

            dispatcher.Update(1d);
            Assert.That(handle.CompletedLoops, Is.EqualTo(65536));
            Assert.That(value, Is.EqualTo(65536.5f));

            dispatcher.Update(0.5d);
            Assert.That(handle.CompletedLoops, Is.EqualTo(65537));
            Assert.That(value, Is.EqualTo(65537f));
            Assert.That(notifications, Is.EqualTo(new[] { 65535, 65536, 65537 }));
        }

        [Test]
        public void Seek_ReportsLoopAdvanceWithoutBindingAndDuringSkippedDelay()
        {
            using var dispatcher = new ManualMotionDispatcher();
            var unboundNotifications = new List<int>();
            var delayedNotifications = new List<int>();
            int bindingCount = 0;
            MotionBuilder<float> builder = MMotion.Create(0f, 1f, 0.75f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithDelay(0.25f, DelayType.EveryLoop, skipValuesDuringDelay: true)
                .WithLoops(65537);
            MotionHandle unbound = builder.WithOnLoopComplete(unboundNotifications.Add).RunWithoutBinding();
            MotionHandle delayed = builder.WithOnLoopComplete(delayedNotifications.Add).Bind(_ => bindingCount++);

            unbound.Time = 65536d;
            delayed.Time = 65536d;
            Assert.That(unbound.CompletedLoops, Is.EqualTo(65536));
            Assert.That(delayed.CompletedLoops, Is.EqualTo(65536));
            Assert.That(unboundNotifications, Is.EqualTo(new[] { 65536 }));
            Assert.That(delayedNotifications, Is.EqualTo(new[] { 65536 }));
            Assert.That(bindingCount, Is.Zero);

            unbound.Time = 65536.5d;
            delayed.Time = 65536.5d;
            Assert.That(unboundNotifications, Has.Count.EqualTo(1));
            Assert.That(delayedNotifications, Has.Count.EqualTo(1));
            Assert.That(bindingCount, Is.EqualTo(1));
        }

        [Test]
        public void Seek_FromAnotherMotionsBindingDoesNotRepeatLoopNotificationInUpdate()
        {
            using var dispatcher = new ManualMotionDispatcher();
            var notifications = new List<int>();
            MotionHandle target = default;
            MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(_ => target.Time = 65536d);
            target = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithLoops(65537)
                .WithOnLoopComplete(notifications.Add)
                .RunWithoutBinding();

            dispatcher.Update(0.5d);

            Assert.That(target.CompletedLoops, Is.EqualTo(65536));
            Assert.That(notifications, Is.EqualTo(new[] { 65536 }));
        }

        [TestCase(65536)]
        [TestCase(65537)]
        public void TryComplete_ReportsFinalLoopOnce(int loops)
        {
            using var dispatcher = new ManualMotionDispatcher();
            var notifications = new List<string>();
            float value = -1f;
            MotionHandle handle = MMotion.Create(2f, 5f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithLoops(loops, LoopType.Yoyo)
                .WithOnLoopComplete(loop => notifications.Add($"loop {loop}"))
                .WithOnComplete(() => notifications.Add("complete"))
                .Bind(next => value = next)
                .Preserve();
            dispatcher.Update(65535.5d);
            notifications.Clear();

            Assert.That(handle.TryComplete(), Is.True);
            Assert.That(handle.CompletedLoops, Is.EqualTo(loops));
            Assert.That(value, Is.EqualTo(loops % 2 == 0 ? 2f : 5f));
            Assert.That(handle.TryComplete(), Is.False);
            dispatcher.Update(0d);
            Assert.That(notifications, Is.EqualTo(new[] { $"loop {loops}", "complete" }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Rewind_ReportsOnlyForwardCrossingsAndCanCompleteAgain(bool rewindBySeek)
        {
            using var dispatcher = new ManualMotionDispatcher();
            var notifications = new List<int>();
            int completeCount = 0;
            MotionHandle handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithLoops(65537)
                .WithOnLoopComplete(notifications.Add)
                .WithOnComplete(() => completeCount++)
                .RunWithoutBinding()
                .Preserve();
            dispatcher.Update(65537d);

            handle.Time = 65537d;
            dispatcher.Update(0d);
            Assert.That(completeCount, Is.EqualTo(1));

            if (rewindBySeek)
            {
                handle.Time = 65535.5d;
            }
            else
            {
                dispatcher.Update(-1.5d);
            }

            Assert.That(handle.CompletedLoops, Is.EqualTo(65535));
            Assert.That(handle.IsPlaying(), Is.True);
            Assert.That(notifications, Is.EqualTo(new[] { 65537 }));
            Assert.That(completeCount, Is.EqualTo(1));

            dispatcher.Update(0.5d);
            Assert.That(handle.CompletedLoops, Is.EqualTo(65536));
            Assert.That(completeCount, Is.EqualTo(1));

            dispatcher.Update(1d);
            Assert.That(handle.CompletedLoops, Is.EqualTo(65537));
            Assert.That(notifications, Is.EqualTo(new[] { 65537, 65536, 65537 }));
            Assert.That(completeCount, Is.EqualTo(2));
        }

        private struct LinearAdapter : IMotionAdapter<float, NoOptions>
        {
            public float Evaluate(ref float startValue, ref float endValue, ref NoOptions options, in MotionEvaluationContext context)
            {
                return startValue + (endValue - startValue) * context.Progress;
            }
        }
    }
}
