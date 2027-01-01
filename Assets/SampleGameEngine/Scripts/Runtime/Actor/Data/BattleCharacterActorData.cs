using System;
using ActionSequencer;
using UnityEngine;

namespace SampleGameEngine {
    /// <summary>
    /// バトルキャラクターの移動とアクション表示に使うデータ
    /// </summary>
    [CreateAssetMenu(fileName = "dat_act_battle_character", menuName = "Sample Engine/Actor/Battle Character Actor Data")]
    public sealed class BattleCharacterActorData : ScriptableObject {
        /// <summary>
        /// アクションのクリップとブレンド設定
        /// </summary>
        [Serializable]
        public sealed class ClipActionInfo {
            [SerializeField, Tooltip("再生するクリップ")]
            private AnimationClip _clip;
            [SerializeField, Tooltip("モーションと同時に開始するシーケンス")]
            private SequenceClip _sequence;
            [SerializeField, Tooltip("再生開始時のブレンド時間")]
            private float _inBlend = 0.2f;
            [SerializeField, Tooltip("基礎モーションへ戻る際のブレンド時間")]
            private float _outBlend = 0.2f;

            /// <summary>再生するクリップ</summary>
            public AnimationClip Clip => _clip;
            /// <summary>モーションに同期するイベント列</summary>
            public SequenceClip Sequence => _sequence;
            /// <summary>再生開始時のブレンド時間</summary>
            public float InBlend => _inBlend;
            /// <summary>基礎モーションへ戻る際のブレンド時間</summary>
            public float OutBlend => _outBlend;
        }

        [SerializeField, Tooltip("移動用AnimatorController")]
        private RuntimeAnimatorController _locomotionController;
        [SerializeField, Tooltip("最大水平移動速度")]
        private float _moveSpeed = 4.0f;
        [SerializeField, Tooltip("ジャンプの表示設定")]
        private ClipActionInfo _jumpAction = new();
        [SerializeField, Tooltip("回避の表示設定")]
        private ClipActionInfo _dodgeRollAction = new();
        [SerializeField, Tooltip("射撃の表示設定")]
        private ClipActionInfo _shootAction = new();
        [SerializeField, Tooltip("装填の表示設定")]
        private ClipActionInfo _reloadAction = new();
        [SerializeField, Tooltip("防衛成功の表示設定")]
        private ClipActionInfo _victoryMotion = new();
        [SerializeField, Tooltip("作戦失敗の表示設定")]
        private ClipActionInfo _defeatMotion = new();
        [SerializeField, Tooltip("被弾の表示設定")]
        private ClipActionInfo _hitReactionAction = new();
        [SerializeField, Tooltip("拘束開始の倒れ込み")]
        private AnimationClip _restraintEnter;
        [SerializeField, Tooltip("拘束中のループ")]
        private AnimationClip _restraintLoop;
        [SerializeField, Tooltip("拘束解除後の起き上がり")]
        private ClipActionInfo _restraintReleaseAction = new();
        [SerializeField, Tooltip("武器操作と被弾の加算レイヤーに適用する上半身マスク")]
        [UnityEngine.Serialization.FormerlySerializedAs("_shootMask")]
        private AvatarMask _upperBodyMask;

        /// <summary>移動用AnimatorController</summary>
        public RuntimeAnimatorController LocomotionController => _locomotionController;
        /// <summary>最大水平移動速度</summary>
        public float MoveSpeed => _moveSpeed;
        /// <summary>ジャンプの表示設定</summary>
        public ClipActionInfo JumpAction => _jumpAction;
        /// <summary>回避の表示設定</summary>
        public ClipActionInfo DodgeRollAction => _dodgeRollAction;
        /// <summary>射撃の表示設定</summary>
        public ClipActionInfo ShootAction => _shootAction;
        /// <summary>装填の表示設定</summary>
        public ClipActionInfo ReloadAction => _reloadAction;
        /// <summary>防衛成功の表示設定</summary>
        public ClipActionInfo VictoryMotion => _victoryMotion;
        /// <summary>作戦失敗の表示設定</summary>
        public ClipActionInfo DefeatMotion => _defeatMotion;
        /// <summary>被弾の表示設定</summary>
        public ClipActionInfo HitReactionAction => _hitReactionAction;
        /// <summary>拘束開始の倒れ込み</summary>
        public AnimationClip RestraintEnter => _restraintEnter;
        /// <summary>拘束中のループ</summary>
        public AnimationClip RestraintLoop => _restraintLoop;
        /// <summary>拘束解除後の起き上がり</summary>
        public ClipActionInfo RestraintReleaseAction => _restraintReleaseAction;
        /// <summary>武器操作と被弾の加算レイヤーに適用する上半身マスク</summary>
        public AvatarMask UpperBodyMask => _upperBodyMask;
    }
}
