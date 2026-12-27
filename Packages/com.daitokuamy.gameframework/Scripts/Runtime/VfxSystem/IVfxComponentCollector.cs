using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.VfxSystem {
    /// <summary>
    /// プール用インスタンスの追加 Vfx コンポーネントを収集する
    /// </summary>
    public interface IVfxComponentCollector {
        /// <summary>
        /// 生成されたインスタンスから未収集の再生対象を追加する
        /// </summary>
        /// <param name="instance">生成された Prefab インスタンス</param>
        /// <param name="components">Collector が追加する再生対象の格納先</param>
        void Collect(GameObject instance, ICollection<IVfxComponent> components);
    }
}
