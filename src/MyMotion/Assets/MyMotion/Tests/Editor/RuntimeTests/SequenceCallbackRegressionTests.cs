using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyMotion.Tests
{
    public sealed class SequenceCallbackRegressionTests
    {
        [SetUp]
        public void SetUp() => MMotion.Reset();

        [TearDown]
        public void TearDown() => MMotion.Reset();

        [TestCase(0.25f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void Sequence_JoinAfterInsertStartsWithInsertedMotion(float insertPosition)
        {
            using var dispatcher = new ManualMotionDispatcher();
            float insertedValue = -1f;
            float joinedValue = -1f;
            MotionHandle root = MMotion.Create(0f, 1f, 2f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .RunWithoutBinding();
            MotionHandle inserted = MMotion.Create(0f, 1f, 0.25f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(value => insertedValue = value);
            MotionHandle joined = MMotion.Create(0f, 1f, 0.25f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(value => joinedValue = value);

            MSequence.Create()
                .Append(root)
                .Insert(insertPosition, inserted)
                .Join(joined)
                .Run(builder => builder.WithScheduler(dispatcher.Scheduler).WithImmediateBind(false));

            dispatcher.Update(insertPosition + 0.125d);

            Assert.That(insertedValue, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(joinedValue, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void Sequence_JoinAfterIntervalStartsAtTheIntervalPosition()
        {
            using var dispatcher = new ManualMotionDispatcher();
            float value = -1f;
            MotionHandle joined = MMotion.Create(0f, 1f, 0.5f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(next => value = next);

            MSequence.Create()
                .AppendInterval(1f)
                .Join(joined)
                .Run(builder => builder.WithScheduler(dispatcher.Scheduler).WithImmediateBind(false));

            dispatcher.Update(0.25d);

            Assert.That(value, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [TestCase(2f, 1f)]
        [TestCase(0.5f, 2f)]
        [TestCase(0f, 2f)]
        public void Sequence_AppendAfterInsertStartsAtTheCurrentEnd(float insertPosition, float insertDuration)
        {
            using var dispatcher = new ManualMotionDispatcher();
            float value = -1f;
            MotionHandle root = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .RunWithoutBinding();
            MotionHandle inserted = MMotion.Create(0f, 1f, insertDuration)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .RunWithoutBinding();
            MotionHandle appended = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(next => value = next);
            double appendStart = Math.Max(1d, insertPosition + insertDuration);

            MSequence.Create()
                .Append(root)
                .Insert(insertPosition, inserted)
                .Append(appended)
                .Run(builder => builder.WithScheduler(dispatcher.Scheduler).WithImmediateBind(false));

            dispatcher.Update(appendStart + 0.5d);

            Assert.That(value, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void Sequence_AppendIntervalAfterInsertStartsAtTheCurrentEnd()
        {
            using var dispatcher = new ManualMotionDispatcher();
            float value = -1f;
            MotionHandle root = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .RunWithoutBinding();
            MotionHandle inserted = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .RunWithoutBinding();
            MotionHandle appended = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(next => value = next);

            MSequence.Create()
                .Append(root)
                .Insert(2f, inserted)
                .AppendInterval(0.5f)
                .Append(appended)
                .Run(builder => builder.WithScheduler(dispatcher.Scheduler).WithImmediateBind(false));

            dispatcher.Update(4d);

            Assert.That(value, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void Seek_BindingRewindAtLoopBoundaryDoesNotNotifyStaleLoop()
        {
            using var dispatcher = new ManualMotionDispatcher();
            MotionHandle handle = default;
            bool rewound = false;
            int loopCount = 0;
            handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithLoops(3)
                .WithOnLoopComplete(loop => loopCount += loop)
                .Bind(value =>
                {
                    if (!rewound && handle.CompletedLoops == 1)
                    {
                        rewound = true;
                        handle.Time = 0.25d;
                    }
                });

            handle.Time = 1d;

            Assert.That(handle.Time, Is.EqualTo(0.25d));
            Assert.That(handle.CompletedLoops, Is.Zero);
            Assert.That(loopCount, Is.Zero);
            Assert.That(handle.IsActive(), Is.True);
        }

        [Test]
        public void Seek_BindingForwardSeekAtLoopBoundaryNotifiesCurrentLoopOnly()
        {
            using var dispatcher = new ManualMotionDispatcher();
            MotionHandle handle = default;
            bool advanced = false;
            var loops = new System.Collections.Generic.List<int>();
            handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithLoops(4)
                .WithOnLoopComplete(loops.Add)
                .Bind(value =>
                {
                    if (!advanced && handle.CompletedLoops == 1)
                    {
                        advanced = true;
                        handle.Time = 1.25d;
                    }
                });

            handle.Time = 1d;

            Assert.That(handle.Time, Is.EqualTo(1.25d));
            Assert.That(loops, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void Seek_BindingCancellationAtLoopBoundarySuppressesLoopNotification()
        {
            using var dispatcher = new ManualMotionDispatcher();
            MotionHandle handle = default;
            int cancelCount = 0;
            int loopCount = 0;
            handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithLoops(3)
                .WithOnCancel(() => cancelCount++)
                .WithOnLoopComplete(_ => loopCount++)
                .Bind(_ =>
                {
                    if (handle.CompletedLoops == 1) handle.TryCancel();
                });

            handle.Time = 1d;

            Assert.That(cancelCount, Is.EqualTo(1));
            Assert.That(loopCount, Is.Zero);
            Assert.That(handle.IsActive(), Is.False);
        }

        [Test]
        public void Seek_BindingRewindAtCompletionKeepsRewoundStateAndSkipsCompletion()
        {
            using var dispatcher = new ManualMotionDispatcher();
            MotionHandle handle = default;
            bool rewound = false;
            int completionCount = 0;
            handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnComplete(() => completionCount++)
                .Bind(value =>
                {
                    if (!rewound && value >= 1f)
                    {
                        rewound = true;
                        handle.Time = 0.5d;
                    }
                });

            handle.Time = 1d;

            Assert.That(handle.Time, Is.EqualTo(0.5d));
            Assert.That(completionCount, Is.Zero);
            Assert.That(handle.IsActive(), Is.True);
            dispatcher.Update(0.5d);
            Assert.That(completionCount, Is.EqualTo(1));
        }

        [Test]
        public void Seek_BindingCanPreserveMotionWhileBindingItsFinalValue()
        {
            using var dispatcher = new ManualMotionDispatcher();
            MotionHandle handle = default;
            handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(value =>
                {
                    if (value >= 1f) handle = handle.Preserve();
                });

            handle.Time = 1d;

            Assert.That(handle.IsValid(), Is.True);
            Assert.That(handle.IsActive(), Is.True);
            Assert.That(handle.IsPreserved, Is.True);
        }

        [Test]
        public void TryComplete_BindingExceptionWithCancelOnErrorCancelsInsteadOfCompleting()
        {
            using var dispatcher = new ManualMotionDispatcher();
            int cancelCount = 0;
            int completeCount = 0;
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("forced completion binding sentinel"));
            MotionHandle handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithCancelOnError()
                .WithOnCancel(() => cancelCount++)
                .WithOnComplete(() => completeCount++)
                .Bind(_ => throw new InvalidOperationException("forced completion binding sentinel"));

            Assert.That(handle.TryComplete(), Is.True);
            dispatcher.Update(0d);

            Assert.That(cancelCount, Is.EqualTo(1));
            Assert.That(completeCount, Is.Zero);
            Assert.That(handle.IsValid(), Is.False);
        }

        [Test]
        public void TryComplete_BindingRewindKeepsTheLatestTimeAndDefersCompletion()
        {
            using var dispatcher = new ManualMotionDispatcher();
            MotionHandle handle = default;
            bool rewound = false;
            int completionCount = 0;
            int loopCount = 0;
            handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithLoops(2)
                .WithOnLoopComplete(_ => loopCount++)
                .WithOnComplete(() => completionCount++)
                .Bind(value =>
                {
                    if (!rewound && value >= 1f)
                    {
                        rewound = true;
                        handle.Time = 0.5d;
                    }
                });

            Assert.That(handle.TryComplete(), Is.True);

            Assert.That(handle.Time, Is.EqualTo(0.5d));
            Assert.That(handle.IsActive(), Is.True);
            Assert.That(loopCount, Is.Zero);
            Assert.That(completionCount, Is.Zero);
            dispatcher.Update(1.5d);
            Assert.That(loopCount, Is.EqualTo(1));
            Assert.That(completionCount, Is.EqualTo(1));
        }

        [Test]
        public void TryComplete_LoopCallbackRewindSuppressesThePendingCompletion()
        {
            using var dispatcher = new ManualMotionDispatcher();
            MotionHandle handle = default;
            int loopCount = 0;
            int completionCount = 0;
            handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnLoopComplete(_ =>
                {
                    loopCount++;
                    handle.Time = 0.5d;
                })
                .WithOnComplete(() => completionCount++)
                .RunWithoutBinding();

            Assert.That(handle.TryComplete(), Is.True);

            Assert.That(handle.Time, Is.EqualTo(0.5d));
            Assert.That(handle.IsActive(), Is.True);
            Assert.That(loopCount, Is.EqualTo(1));
            Assert.That(completionCount, Is.Zero);
        }

        [TestCase("Update")]
        [TestCase("Seek")]
        [TestCase("TryComplete")]
        public void CancelOnError_CancelsBindingFailuresFromEveryControlPath(string controlPath)
        {
            using var dispatcher = new ManualMotionDispatcher();
            int cancelCount = 0;
            int completeCount = 0;
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("cancel-on-error path sentinel"));
            MotionHandle handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithCancelOnError()
                .WithOnCancel(() => cancelCount++)
                .WithOnComplete(() => completeCount++)
                .Bind(_ => throw new InvalidOperationException("cancel-on-error path sentinel"));

            switch (controlPath)
            {
                case "Update": dispatcher.Update(0.5d); break;
                case "Seek": handle.Time = 0.5d; break;
                case "TryComplete": Assert.That(handle.TryComplete(), Is.True); break;
                default: Assert.Fail($"Unknown control path: {controlPath}"); break;
            }
            dispatcher.Update(0d);

            Assert.That(cancelCount, Is.EqualTo(1));
            Assert.That(completeCount, Is.Zero);
            Assert.That(handle.IsValid(), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void Callbacks_StayWithTheirHandlesAfterDenseRemoval(int canceledIndex)
        {
            using var dispatcher = new ManualMotionDispatcher();
            const int count = 5;
            var completed = new int[count];
            var canceled = new int[count];
            var handles = new MotionHandle[count];
            for (int i = 0; i < count; i++)
            {
                int capturedIndex = i;
                handles[i] = MMotion.Create(0f, 1f, 1f)
                    .WithScheduler(dispatcher.Scheduler)
                    .WithImmediateBind(false)
                    .WithOnComplete(() => completed[capturedIndex]++)
                    .WithOnCancel(() => canceled[capturedIndex]++)
                    .RunWithoutBinding();
            }

            Assert.That(handles[canceledIndex].TryCancel(), Is.True);
            dispatcher.Update(0d);
            for (int i = 0; i < count; i++)
            {
                if (i != canceledIndex) Assert.That(handles[i].TryComplete(), Is.True);
            }
            dispatcher.Update(0d);

            for (int i = 0; i < count; i++)
            {
                Assert.That(canceled[i], Is.EqualTo(i == canceledIndex ? 1 : 0), $"cancel callback for handle {i}");
                Assert.That(completed[i], Is.EqualTo(i == canceledIndex ? 0 : 1), $"complete callback for handle {i}");
            }
        }

        [Test]
        public void Callbacks_HandleRegistrationReplacesBuilderCallbackAndCanBeCleared()
        {
            using var dispatcher = new ManualMotionDispatcher();
            int builderCount = 0;
            int registeredCount = 0;
            MotionHandle handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnComplete(() => builderCount++)
                .RunWithoutBinding();
            handle.OnComplete(() => registeredCount++);

            Assert.That(handle.TryComplete(), Is.True);
            Assert.That(builderCount, Is.Zero);
            Assert.That(registeredCount, Is.EqualTo(1));
            dispatcher.Update(0d);

            int canceledBuilderCount = 0;
            MotionHandle canceled = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnCancel(() => canceledBuilderCount++)
                .RunWithoutBinding();
            canceled.OnCancel(null);
            Assert.That(canceled.TryCancel(), Is.True);
            Assert.That(canceledBuilderCount, Is.Zero);
        }

        [Test]
        public void Cancel_CancelCallbackCanRetryWithoutDuplicatingNotification()
        {
            using var dispatcher = new ManualMotionDispatcher();
            MotionHandle handle = default;
            int cancelCount = 0;
            bool retryResult = true;
            handle = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnCancel(() =>
                {
                    cancelCount++;
                    retryResult = handle.TryCancel();
                })
                .RunWithoutBinding();

            Assert.That(handle.TryCancel(), Is.True);

            Assert.That(retryResult, Is.False);
            Assert.That(cancelCount, Is.EqualTo(1));
            dispatcher.Update(0d);
            Assert.That(handle.IsValid(), Is.False);
        }

        [Test]
        public void Sequence_ThrowingCompletionCallbackStillReleasesCompletedChildren()
        {
            using var dispatcher = new ManualMotionDispatcher();
            int childCompleteCount = 0;
            MotionHandle child = MMotion.Create(0f, 1f, 0.25f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnComplete(() => childCompleteCount++)
                .RunWithoutBinding();
            MSequence.Create()
                .Append(child)
                .Run(builder => builder
                    .WithScheduler(dispatcher.Scheduler)
                    .WithImmediateBind(false)
                    .WithOnComplete(() => throw new InvalidOperationException("sequence completion sentinel")));
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("sequence completion sentinel"));

            dispatcher.Update(0.25d);
            dispatcher.Update(0d);

            Assert.That(childCompleteCount, Is.EqualTo(1));
            Assert.That(child.IsValid(), Is.False);
            Assert.That(dispatcher.ActiveCount, Is.Zero);
        }

        [Test]
        public void Sequence_ThrowingCancelCallbackStillCancelsEveryChild()
        {
            using var dispatcher = new ManualMotionDispatcher();
            int firstCancelCount = 0;
            int secondCancelCount = 0;
            MotionHandle first = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnCancel(() => firstCancelCount++)
                .RunWithoutBinding();
            MotionHandle second = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnCancel(() => secondCancelCount++)
                .RunWithoutBinding();
            MotionHandle sequence = MSequence.Create()
                .Append(first)
                .Append(second)
                .Run(builder => builder
                    .WithScheduler(dispatcher.Scheduler)
                    .WithImmediateBind(false)
                    .WithOnCancel(() => throw new InvalidOperationException("sequence cancellation sentinel")));
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("sequence cancellation sentinel"));

            Assert.That(sequence.TryCancel(), Is.True);
            dispatcher.Update(0d);

            Assert.That(firstCancelCount, Is.EqualTo(1));
            Assert.That(secondCancelCount, Is.EqualTo(1));
            Assert.That(dispatcher.ActiveCount, Is.Zero);
        }

        [Test]
        public void Sequence_ThrowingChildCancelCallbackDoesNotStopReleasingOtherChildren()
        {
            using var dispatcher = new ManualMotionDispatcher();
            int firstCancelCount = 0;
            int secondCancelCount = 0;
            MotionHandle first = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnCancel(() =>
                {
                    firstCancelCount++;
                    throw new InvalidOperationException("child cancellation sentinel");
                })
                .RunWithoutBinding();
            MotionHandle second = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnCancel(() => secondCancelCount++)
                .RunWithoutBinding();
            MotionHandle sequence = MSequence.Create()
                .Append(first)
                .Append(second)
                .Run(builder => builder.WithScheduler(dispatcher.Scheduler).WithImmediateBind(false));
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("child cancellation sentinel"));

            Assert.That(sequence.TryCancel(), Is.True);
            dispatcher.Update(0d);

            Assert.That(firstCancelCount, Is.EqualTo(1));
            Assert.That(secondCancelCount, Is.EqualTo(1));
            Assert.That(dispatcher.ActiveCount, Is.Zero);
        }

        [Test]
        public void Sequence_RunConfigurationFailureRestoresChildren()
        {
            using var dispatcher = new ManualMotionDispatcher();
            float value = -1f;
            MotionHandle child = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(next => value = next);
            MotionSequenceBuilder builder = MSequence.Create();
            builder.Append(child);

            Assert.Throws<InvalidOperationException>(() => builder.Run(_ => throw new InvalidOperationException("configuration sentinel")));

            Assert.That(child.IsInSequence, Is.False);
            dispatcher.Update(0.5d);
            Assert.That(value, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(child.IsActive(), Is.True);
            builder.Dispose();
        }

        [Test]
        public void Sequence_DuplicateChildAppendFailsWithoutPoisoningExistingBuilder()
        {
            using var dispatcher = new ManualMotionDispatcher();
            float value = -1f;
            MotionHandle child = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .Bind(next => value = next);
            MotionSequenceBuilder builder = MSequence.Create();
            builder.Append(child);

            Assert.Throws<InvalidOperationException>(() => builder.Append(child));
            MotionHandle sequence = builder.Run(configuration => configuration
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false));
            dispatcher.Update(0.5d);

            Assert.That(value, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(sequence.IsActive(), Is.True);
            sequence.TryCancel();
            dispatcher.Update(0d);
        }

        [Test]
        public void Sequence_OnCompleteAssignedAfterRunStillReleasesChildren()
        {
            using var dispatcher = new ManualMotionDispatcher();
            int childCompleteCount = 0;
            int sequenceCompleteCount = 0;
            MotionHandle child = MMotion.Create(0f, 1f, 0.25f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnComplete(() => childCompleteCount++)
                .RunWithoutBinding();
            MotionHandle sequence = MSequence.Create()
                .Append(child)
                .Run(builder => builder.WithScheduler(dispatcher.Scheduler).WithImmediateBind(false));
            sequence.OnComplete(() => sequenceCompleteCount++);

            dispatcher.Update(0.25d);
            dispatcher.Update(0d);

            Assert.That(sequenceCompleteCount, Is.EqualTo(1));
            Assert.That(childCompleteCount, Is.EqualTo(1));
            Assert.That(child.IsValid(), Is.False);
            Assert.That(dispatcher.ActiveCount, Is.Zero);
        }

        [Test]
        public void Sequence_OnCancelAssignedAfterRunStillReleasesChildren()
        {
            using var dispatcher = new ManualMotionDispatcher();
            int childCancelCount = 0;
            int sequenceCancelCount = 0;
            MotionHandle child = MMotion.Create(0f, 1f, 1f)
                .WithScheduler(dispatcher.Scheduler)
                .WithImmediateBind(false)
                .WithOnCancel(() => childCancelCount++)
                .RunWithoutBinding();
            MotionHandle sequence = MSequence.Create()
                .Append(child)
                .Run(builder => builder.WithScheduler(dispatcher.Scheduler).WithImmediateBind(false));
            sequence.OnCancel(() => sequenceCancelCount++);

            Assert.That(sequence.TryCancel(), Is.True);
            dispatcher.Update(0d);

            Assert.That(sequenceCancelCount, Is.EqualTo(1));
            Assert.That(childCancelCount, Is.EqualTo(1));
            Assert.That(child.IsValid(), Is.False);
            Assert.That(dispatcher.ActiveCount, Is.Zero);
        }
    }
}
