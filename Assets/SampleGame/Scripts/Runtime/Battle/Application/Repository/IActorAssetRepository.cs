using System.Threading;
using Cysharp.Threading.Tasks;
using SampleGameEngine;
using UnityEngine;

namespace SampleGame.Battle.Application {
    /// <summary>
    /// バトルで使うActorデータを取得する
    /// </summary>
    public interface IActorAssetRepository {
        /// <summary>
        /// バトルステージを加算ロードしてActorBodyのルートを取得する
        /// </summary>
        /// <param name="request">ステージシーンの読み込み要求</param>
        /// <param name="cancellationToken">読み込みを取り消すトークン</param>
        UniTask<GameObject> LoadStageBodyRootAsync(BattleStageSceneRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// 指定したステージシーンを解放する
        /// </summary>
        /// <param name="request">ロード時に使用した要求</param>
        void UnloadStageScene(BattleStageSceneRequest request);

        /// <summary>
        /// ステージのActorデータを読み込む
        /// </summary>
        /// <param name="request">ステージの読み込み要求</param>
        /// <param name="cancellationToken">この呼び出しの待機を取り消すトークン</param>
        UniTask<BattleStageActorData> LoadStageDataAsync(BattleStageActorDataRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// キャラクターのActorデータを読み込む
        /// </summary>
        /// <param name="request">キャラクターの読み込み要求</param>
        /// <param name="cancellationToken">この呼び出しの待機を取り消すトークン</param>
        UniTask<BattleCharacterActorData> LoadCharacterDataAsync(BattleCharacterActorDataRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// キャラクターの Prefab を読み込む
        /// </summary>
        /// <param name="request">キャラクター Prefab の読み込み要求</param>
        /// <param name="cancellationToken">この呼び出しの待機を取り消すトークン</param>
        UniTask<GameObject> LoadCharacterPrefabAsync(CharacterPrefabAssetRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// 敵機の Prefab を読み込む
        /// </summary>
        /// <param name="request">敵機 Prefab の読み込み要求</param>
        /// <param name="cancellationToken">この呼び出しの待機を取り消すトークン</param>
        UniTask<GameObject> LoadEnemyPrefabAsync(EnemyPrefabAssetRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// 武器の ActorData を読み込む
        /// </summary>
        /// <param name="request">武器 ActorData の読み込み要求</param>
        /// <param name="cancellationToken">この呼び出しの待機を取り消すトークン</param>
        UniTask<BattleWeaponActorData> LoadWeaponDataAsync(BattleWeaponActorDataRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// 武器の Prefab を読み込む
        /// </summary>
        /// <param name="request">武器 Prefab の読み込み要求</param>
        /// <param name="cancellationToken">この呼び出しの待機を取り消すトークン</param>
        UniTask<GameObject> LoadWeaponPrefabAsync(WeaponPrefabAssetRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// カメラの Prefab を読み込む
        /// </summary>
        /// <param name="request">カメラ Prefab の読み込み要求</param>
        /// <param name="cancellationToken">この呼び出しの待機を取り消すトークン</param>
        UniTask<GameObject> LoadCameraPrefabAsync(CameraPrefabAssetRequest request, CancellationToken cancellationToken = default);
    }
}
