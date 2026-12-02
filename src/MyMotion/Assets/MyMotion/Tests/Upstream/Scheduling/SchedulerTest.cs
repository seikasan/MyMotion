using MyMotion.Extensions;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyMotion.Tests.Upstream
{
    public class SchedulerTest
    {
        const float Duration = 0.2f;

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1;
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_Initialization()
        {
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.Initialization)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_Initialization_IgnoreTimeScale()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.InitializationIgnoreTimeScale)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_Initialization_Realtime()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.InitializationRealtime)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_EarlyUpdate()
        {
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.EarlyUpdate)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_EarlyUpdate_IgnoreTimeScale()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.EarlyUpdateIgnoreTimeScale)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_EarlyUpdate_Realtime()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.EarlyUpdateRealtime)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_FixedUpdate()
        {
            int bindingCount = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.FixedUpdate)
                .WithImmediateBind(false)
                .Bind(x =>
                {
                    Assert.IsTrue(Time.inFixedTimeStep);
                    bindingCount++;
                })
                .ToYieldInstruction();
            Assert.That(bindingCount, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_Update()
        {
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.Update)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_Update_WithHalfTimeScale()
        {
            Time.timeScale = 0.5f;
            var t = Time.unscaledTimeAsDouble;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.Update)
                .RunWithoutBinding()
                .ToYieldInstruction();
            Assert.That(Time.unscaledTimeAsDouble - t, Is.GreaterThan(Duration * 2f));
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_Update_IgnoreTimeScale()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_Update_Realtime()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.UpdateRealtime)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_PreLateUpdate()
        {
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.PreLateUpdate)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_PreLateUpdate_IgnoreTimeScale()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.PreLateUpdateIgnoreTimeScale)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_PreLateUpdate_Realtime()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.PreLateUpdateRealtime)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_PostLateUpdate()
        {
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.PostLateUpdate)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_PostLateUpdate_IgnoreTimeScale()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.PostLateUpdateIgnoreTimeScale)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_PostLateUpdate_Realtime()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.PostLateUpdateRealtime)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_TimeUpdate()
        {
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.TimeUpdate)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_TimeUpdate_IgnoreTimeScale()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.TimeUpdateIgnoreTimeScale)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }

        [UnityTest]
        public IEnumerator Test_Scheduler_TimeUpdate_Realtime()
        {
            Time.timeScale = 0;
            yield return MMotion.Create(0f, 10f, Duration)
                .WithScheduler(MotionScheduler.TimeUpdateRealtime)
                .RunWithoutBinding()
                .ToYieldInstruction();
        }
    }
}
