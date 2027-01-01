using GameFramework;
using GameFramework.ActorSystem;
using GameFramework.GimmickSystem;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// 敵機の姿勢と被弾時の装甲表示を制御する
    /// </summary>
    public sealed class BattleEnemyActorView : GameFramework.ActorSystem.ActorView {
        /// <summary>
        /// 敵機が表示する状態
        /// </summary>
        public interface IViewModel {
            /// <summary>被弾中か</summary>
            IReadOnlyObservableProperty<bool> IsFlashing { get; }
        }

        private const string ArmorGimmickKey = "armor_flash";
        private const string DefaultArmorState = "Default";
        private const string FlashArmorState = "Flash";

        /// <summary>
        /// 敵機の表示状態を購読する
        /// </summary>
        /// <param name="viewModel">敵機の表示値</param>
        /// <param name="scope">購読の有効期間</param>
        public void Bind(IViewModel viewModel, IScope scope) {
            var gimmickComponent = Body.GetBodyComponent<GimmickComponent>();
            foreach (var gimmick in gimmickComponent.GetGimmicks<MaterialSwapStateGimmick>(ArmorGimmickKey)) {
                scope.ExpiredEvent += () => gimmick.Change(DefaultArmorState, true);
                viewModel.IsFlashing.Subscribe(flash => gimmick.Change(flash ? FlashArmorState : DefaultArmorState, true)).RegisterTo(scope);
            }
        }

        /// <summary>
        /// 目標を向きながら機体ごとに位相をずらして傾ける
        /// </summary>
        /// <param name="position">機体の位置</param>
        /// <param name="target">機首を向ける位置</param>
        /// <param name="phase">機体ごとの位相</param>
        public void SetFlightPose(Vector3 position, Vector3 target, float phase) {
            var forward = Vector3.ProjectOnPlane(target - position, Vector3.up);
            var bank = Mathf.Sin(Time.time * 3.0f + phase) * 9.0f;
            var rotation = Quaternion.LookRotation(forward == Vector3.zero ? Vector3.forward : forward) * Quaternion.Euler(0.0f, 0.0f, bank);
            Transform.SetPositionAndRotation(position, rotation);
        }
    }
}
