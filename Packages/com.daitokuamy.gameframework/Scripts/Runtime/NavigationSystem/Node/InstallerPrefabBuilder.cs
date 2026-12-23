using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.NavigationSystem {
    /// <summary>
    /// Session のサービス登録に使用する Prefab を指定する
    /// </summary>
    public sealed class InstallerPrefabBuilder {
        private readonly List<GameObject> _prefabs = new();

        /// <summary>Session が登録順に生成する Prefab アセット</summary>
        internal IReadOnlyList<GameObject> Prefabs => _prefabs;

        /// <summary>
        /// Session が生成する Installer Prefab を追加する
        /// </summary>
        /// <param name="prefab">ServiceInstaller を含む Prefab アセット</param>
        public void AddPrefab(GameObject prefab) {
            if (prefab == null || prefab.scene.IsValid()) {
                throw new ArgumentException("An installer prefab asset is required.", nameof(prefab));
            }

            _prefabs.Add(prefab);
        }
    }
}
