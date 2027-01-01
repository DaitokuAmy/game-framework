using ActionSequencer;
using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.VfxSystem;
using SampleGameEngine;

namespace SampleGame.Presentation {
    /// <summary>
    /// Presenter がシーケンスの通知を表示や音声の処理へ接続する
    /// </summary>
    internal static class SequencePlayerExtensions {
        /// <summary>
        /// SE イベントを音声再生へ接続する
        /// </summary>
        /// <param name="source">通知を購読するシーケンスプレイヤー</param>
        /// <param name="audioManager">SE の再生先</param>
        /// <param name="scope">購読の有効期間</param>
        /// <returns>購読元のシーケンスプレイヤー</returns>
        public static IReadOnlySequencePlayer BindSE(this IReadOnlySequencePlayer source, AudioManager audioManager, IScope scope) {
            source.BindSignalEventHandler<SESignalEvent>(signal => {
                var cue = signal.Cue;
                if (cue.IsAssigned) {
                    audioManager.Play(cue.SheetName, cue.CueId);
                }
            }).RegisterTo(scope);
            return source;
        }

        /// <summary>
        /// Body のロケーターを使う VFX イベントを接続する
        /// </summary>
        /// <param name="source">通知を購読するシーケンスプレイヤー</param>
        /// <param name="body">ロケーターを提供する Body</param>
        /// <param name="vfxManager">VFX の再生先</param>
        /// <param name="scope">購読の有効期間</param>
        /// <returns>購読元のシーケンスプレイヤー</returns>
        public static IReadOnlySequencePlayer BindBodyEffect(this IReadOnlySequencePlayer source, ActorBody body, VfxManager vfxManager, IScope scope) {
            source.BindRangeEventHandler<BodyEffectRangeEvent, BodyEffectRangeEventHandler>(handler => handler.Setup(vfxManager, body)).RegisterTo(scope);
            source.BindSignalEventHandler<BodyEffectSignalEvent, BodyEffectSignalEventHandler>(handler => handler.Setup(vfxManager, body)).RegisterTo(scope);
            return source;
        }
    }
}
