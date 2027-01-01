using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameFramework.AssetSystem {
    /// <summary>
    /// Resources用アセットローダー
    /// </summary>
    public sealed class ResourcesAssetLoader : IAssetLoader {
        /// <summary>
        /// アセット読み込みハンドル
        /// </summary>
        private sealed class AssetLoadHandle<TAsset> : IAssetLoadHandle<TAsset>
            where TAsset : Object {
            private readonly string _address;
            private readonly ResourceRequest _request;
            private readonly Exception _exception;
            private bool _isReleased;

            /// <inheritdoc/>
            public bool IsDone => _isReleased || _request == null || _request.isDone;
            /// <inheritdoc/>
            public TAsset Asset => _isReleased || _request == null || !_request.isDone
                ? null
                : _request.asset as TAsset;
            /// <inheritdoc/>
            public Exception Exception => _exception ?? (_request != null && _request.isDone && _request.asset == null
                ? new FileNotFoundException($"Not found asset. [{_address}]")
                : null);
            /// <inheritdoc/>
            public bool IsValid => !_isReleased && _request != null;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            public AssetLoadHandle(string address, ResourceRequest request) {
                _address = address;
                _request = request;
            }

            /// <summary>
            /// コンストラクタ
            /// </summary>
            public AssetLoadHandle(Exception exception) {
                _exception = exception;
            }

            /// <inheritdoc/>
            public void Release() {
                _isReleased = true;
            }

            /// <inheritdoc/>
            public void Dispose() {
                Release();
            }
        }

        /// <inheritdoc/>
        public bool CanLoad<TAsset>(string address)
            where TAsset : Object {
            if (string.IsNullOrEmpty(address)) {
                return false;
            }

            return Resources.Load(GetResourcesPath(address), typeof(TAsset)) != null;
        }

        /// <inheritdoc/>
        public IAssetLoadHandle<TAsset> LoadAsync<TAsset>(string address)
            where TAsset : Object {
            if (string.IsNullOrEmpty(address)) {
                return new AssetLoadHandle<TAsset>(new ArgumentException("Asset address is empty.", nameof(address)));
            }

            var resourcesPath = GetResourcesPath(address);
            var resourceRequest = Resources.LoadAsync<TAsset>(resourcesPath);
            return new AssetLoadHandle<TAsset>(address, resourceRequest);
        }

        /// <summary>
        /// Resources 用パスへ変換
        /// </summary>
        private string GetResourcesPath(string address) {
            var index = address.LastIndexOf("/Resources/", StringComparison.Ordinal);
            if (index >= 0) {
                address = address.Substring(index + "/Resources/".Length);
            }

            var extension = Path.GetExtension(address);
            if (!string.IsNullOrEmpty(extension)) {
                address = address.Substring(0, address.Length - extension.Length);
            }

            return address;
        }
    }
}
