using UnityEngine;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// 素体が受け付けるキーと初期状態を定義する
    /// </summary>
    public abstract class AvatarSlot : MonoBehaviour {
        [SerializeField, Tooltip("素体内で一意なスロットのキー")]
        private string _key;

        /// <summary>スロットの識別キー</summary>
        public string Key => _key;

        /// <summary>
        /// 初期状態を適用するResolverを毎回生成する。未設定の場合はnullを返す
        /// </summary>
        public abstract AvatarComponent.IResolver CreateDefaultResolver();
    }
}
