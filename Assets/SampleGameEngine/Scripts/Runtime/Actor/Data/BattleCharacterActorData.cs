using System;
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
            [SerializeField, Tooltip("再生開始時のブレンド時間")]
            private float _inBlend = 0.2f;
            [SerializeField, Tooltip("基礎モーションへ戻る際のブレンド時間")]
            private float _outBlend = 0.2f;

            /// <summary>再生するクリップ</summary>
            public AnimationClip Clip => _clip;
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
        [SerializeField, Tooltip("射撃の表示設定")]
        private ClipActionInfo _shootAction = new();
        [SerializeField, Tooltip("射撃の加算レイヤーに適用するマスク")]
        private AvatarMask _shootMask;

        /// <summary>移動用AnimatorController</summary>
        public RuntimeAnimatorController LocomotionController => _locomotionController;
        /// <summary>最大水平移動速度</summary>
        public float MoveSpeed => _moveSpeed;
        /// <summary>ジャンプの表示設定</summary>
        public ClipActionInfo JumpAction => _jumpAction;
        /// <summary>射撃の表示設定</summary>
        public ClipActionInfo ShootAction => _shootAction;
        /// <summary>射撃の加算レイヤーに適用するマスク</summary>
        public AvatarMask ShootMask => _shootMask;
    }
}
