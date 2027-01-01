using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGame.Core;

namespace SampleGame.OutGame.Application {
    /// <summary>出撃画面の撮影構図</summary>
    public enum SortieCameraShot {
        /// <summary>出撃トップの全身</summary>
        Top,
        /// <summary>兵科一覧の全身</summary>
        RoleSelection,
        /// <summary>兵科情報の上半身</summary>
        RoleDetail,
        /// <summary>武器一覧の中央に置く全身</summary>
        WeaponSelection
    }

    /// <summary>
    /// 出撃準備のキャラクターと撮影カメラを制御する
    /// </summary>
    public interface ISortiePreviewCoordinator {
        /// <summary>
        /// 指定の構図で装備付きキャラクターを表示する
        /// </summary>
        /// <param name="shot">撮影構図</param>
        /// <param name="player">キャラクター定義</param>
        /// <param name="weapon">武器定義</param>
        /// <param name="token">表示要求の寿命</param>
        UniTask<bool> ShowAsync(SortieCameraShot shot, IBattlePlayerMaster player, IBattleWeaponMaster weapon, CancellationToken token);

        /// <summary>
        /// キャラクターの描画とアニメーションを休止する
        /// </summary>
        void Hide();

        /// <summary>
        /// 出撃準備中に作成したカメラとモデルを解放する
        /// </summary>
        void Release();
    }
}
