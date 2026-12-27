using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GameFramework.ActorSystem;
using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>
    /// ActorActionPlayerの切り替えと再生待機を検証する
    /// </summary>
    public sealed class ActorActionPlayerTests {
        private class Idle : IBaseState {
            private readonly List<string> _calls;

            public Idle(List<string> calls) => _calls = calls;

            public void Enter() => _calls.Add(GetType().Name);
            public void Tick(float deltaTime) { }
            public void Exit() => _calls.Add("Exit " + GetType().Name);
        }

        private sealed class Run : Idle {
            public Run(List<string> calls) : base(calls) { }
        }

        private sealed class Timed : IActionState<(float duration, string name)> {
            private readonly List<string> _calls;

            private float _remaining;

            public Timed(List<string> calls) => _calls = calls;

            public void Enter((float duration, string name) args) {
                _remaining = args.duration;
                _calls.Add(args.name);
            }

            public bool Tick(float deltaTime) {
                _remaining -= deltaTime;
                return _remaining <= 0;
            }

            public void Exit(ActionPlaybackResult result) => _calls.Add(result.ToString());
        }

        private sealed class Pending : IParameterlessActionState {
            public void Enter() { }
            public bool Tick(float deltaTime) => false;
            public void Exit(ActionPlaybackResult result) { }
        }

        /// <summary>
        /// 差し替え中はBaseを挟まず、完了時に最新のBaseを適用することを検証する
        /// </summary>
        [Test]
        public void PlayActionAsync_ReplacesWithoutEnteringBaseAndRestoresLatestBase() {
            var calls = new List<string>();
            using var player = new ActorActionPlayer();
            player.RegisterBaseState(new Idle(calls));
            player.RegisterBaseState(new Run(calls));
            player.RegisterActionState(new Timed(calls));
            player.SetBase<Idle>();

            var first = player.PlayActionAsync<Timed, (float duration, string name)>((1.0f, "First"));
            var wait = first;
            player.SetBase<Run>();
            player.SetBase<Idle>();
            player.SetBase<Run>();
            var second = player.PlayActionAsync<Timed, (float duration, string name)>((0.5f, "Second"));
            Assert.That(wait.GetAwaiter().GetResult(), Is.EqualTo(ActionPlaybackResult.Replaced));
            Assert.That(first.IsPlaying, Is.False);
            player.Tick(0.25f);
            Assert.That(second.IsPlaying, Is.True);
            player.Tick(0.25f);

            Assert.That(second.Result, Is.EqualTo(ActionPlaybackResult.Completed));
            Assert.That(calls, Is.EqualTo(new[] { "Idle", "Exit Idle", "First", "Replaced", "Second", "Completed", "Run" }));
        }

        /// <summary>
        /// キャンセル通知から開始した再生が継続し、破棄で待機が終了することを検証する
        /// </summary>
        [Test]
        public void CancelAction_AllowsWaiterToStartNextAction() {
            using var player = new ActorActionPlayer();
            player.RegisterActionState(new Pending());
            var wait = player.PlayActionAsync<Pending>();
            var next = StartNextAfterCanceledAsync();
            player.CancelAction();

            var handle = next.GetAwaiter().GetResult();
            Assert.That(handle.IsPlaying, Is.True);
            var completion = handle;
            player.Dispose();
            Assert.That(completion.GetAwaiter().GetResult(), Is.EqualTo(ActionPlaybackResult.Disposed));

            async UniTask<ActionHandle> StartNextAfterCanceledAsync() {
                Assert.That(await wait, Is.EqualTo(ActionPlaybackResult.Canceled));
                return player.PlayActionAsync<Pending>();
            }
        }

        /// <summary>
        /// awaitとIEnumeratorが同じ再生の終了を観測することを検証する
        /// </summary>
        [Test]
        public void ActionHandle_AwaitAndCoroutineWaitObserveTheSamePlayback() {
            using var player = new ActorActionPlayer();
            player.RegisterActionState(new Pending());
            var handle = player.PlayActionAsync<Pending>();
            IEnumerator enumerator = handle;
            var pending = AwaitAsync(handle);
            Assert.That(pending.GetAwaiter().IsCompleted, Is.False);
            Assert.That(enumerator.MoveNext(), Is.True);
            Assert.That(enumerator.Current, Is.Null);

            player.PlayActionAsync<Pending>();
            Assert.That(pending.GetAwaiter().GetResult(), Is.EqualTo(ActionPlaybackResult.Replaced));
            enumerator.Reset();
            Assert.That(enumerator.MoveNext(), Is.False);
            Assert.That(AwaitAsync(handle).GetAwaiter().GetResult(), Is.EqualTo(ActionPlaybackResult.Replaced));

            static async UniTask<ActionPlaybackResult> AwaitAsync(ActionHandle actionHandle) {
                return await actionHandle;
            }
        }
    }
}
