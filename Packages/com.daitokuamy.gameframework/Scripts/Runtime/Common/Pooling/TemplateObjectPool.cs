using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameFramework.Pooling {
    /// <summary>
    /// キーごとの Unity テンプレートから生成したコンポーネントを管理するプール
    /// </summary>
    /// <typeparam name="TKey">テンプレートのキーの型</typeparam>
    /// <typeparam name="T">テンプレートのコンポーネント型</typeparam>
    public sealed class TemplateObjectPool<TKey, T> : IDisposable
        where TKey : notnull
        where T : Component {
        /// <summary>
        /// キーに対応するテンプレートを取得する
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        public delegate T TemplateResolver(TKey key);

        private readonly KeyedObjectPool<TKey, T> _pool;
        private readonly TemplateResolver _templateResolver;
        private readonly Action<TKey, T> _actionOnGet;
        private readonly Action<TKey, T> _actionOnRelease;
        private readonly Action<TKey, T> _actionOnDestroy;
        private readonly bool _deactivateTemplate;

        /// <summary>内部にあるキー別プールの数</summary>
        public int PoolCount => _pool.PoolCount;

        /// <summary>
        /// テンプレートの解決方法とインスタンスの管理方法を指定する
        /// </summary>
        /// <param name="templateResolver">キーからテンプレートを取得する処理</param>
        /// <param name="actionOnGet">インスタンス取得時の処理</param>
        /// <param name="actionOnRelease">インスタンス返却時の処理</param>
        /// <param name="actionOnDestroy">インスタンス破棄時の処理</param>
        /// <param name="deactivateTemplate">使用時にテンプレート本体を非アクティブにするか</param>
        /// <param name="collectionCheck">二重返却を検出するか</param>
        /// <param name="defaultCapacity">キーごとの初期容量</param>
        /// <param name="maxSize">キーごとの返却済み要素の上限</param>
        /// <param name="initialKeyCapacity">キーの初期容量</param>
        /// <param name="comparer">キーの比較方法</param>
        public TemplateObjectPool(
            TemplateResolver templateResolver,
            Action<TKey, T> actionOnGet = null,
            Action<TKey, T> actionOnRelease = null,
            Action<TKey, T> actionOnDestroy = null,
            bool deactivateTemplate = true,
            bool collectionCheck = false,
            int defaultCapacity = 0,
            int maxSize = int.MaxValue,
            int initialKeyCapacity = 0,
            IEqualityComparer<TKey> comparer = null
        ) {
            _templateResolver = templateResolver ?? throw new ArgumentNullException(nameof(templateResolver));
            _actionOnGet = actionOnGet;
            _actionOnRelease = actionOnRelease;
            _actionOnDestroy = actionOnDestroy;
            _deactivateTemplate = deactivateTemplate;
            _pool = new KeyedObjectPool<TKey, T>(
                key => new ObjectPool<T, TKey>(key, CreateInstance, ActivateInstance, ReleaseInstance, DestroyInstance,
                    collectionCheck, defaultCapacity, maxSize),
                initialKeyCapacity, comparer);
        }

        /// <summary>
        /// キーに対応するインスタンスを取得する
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        public T Get(TKey key) => _pool.Get(key);

        /// <summary>
        /// キーを指定してインスタンスを返却する
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        /// <param name="instance">返却するインスタンス</param>
        public void Release(TKey key, T instance) => _pool.Release(key, instance);

        /// <summary>
        /// インスタンスを所属するプールへ返却する
        /// </summary>
        /// <param name="instance">返却するインスタンス</param>
        public void Release(T instance) => _pool.Release(instance);

        /// <summary>
        /// キーに対応するインスタンスを事前生成する
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        /// <param name="count">生成する最大件数</param>
        public void Prewarm(TKey key, int count) => _pool.Prewarm(key, count);

        /// <summary>
        /// 指定したキーのインスタンスを破棄する
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        /// <param name="clearActive">貸し出し中のインスタンスも破棄するか</param>
        public void Clear(TKey key, bool clearActive = false) => _pool.Clear(key, clearActive);

        /// <summary>
        /// すべてのキーのインスタンスを破棄する
        /// </summary>
        /// <param name="clearActive">貸し出し中のインスタンスも破棄するか</param>
        public void ClearAll(bool clearActive = false) => _pool.ClearAll(clearActive);

        /// <summary>
        /// 再利用の有効状態を切り替える
        /// </summary>
        /// <param name="enabled">再利用を行うか</param>
        /// <param name="clearInactive">無効化時に返却済みのインスタンスを破棄するか</param>
        public void SetPoolingEnabled(bool enabled, bool clearInactive = false) => _pool.SetPoolingEnabled(enabled, clearInactive);

        /// <inheritdoc/>
        public void Dispose() => _pool.Dispose();

        /// <summary>
        /// テンプレートの親に非アクティブなインスタンスを生成する
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        private T CreateInstance(TKey key) {
            var template = ResolveTemplate(key);
            if (_deactivateTemplate) {
                template.gameObject.SetActive(false);
            }

            var instance = Object.Instantiate(template, template.transform.parent);
            instance.gameObject.SetActive(false);
            return instance;
        }

        /// <summary>
        /// 取得したインスタンスを有効にする
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        /// <param name="instance">取得したインスタンス</param>
        private void ActivateInstance(TKey key, T instance) {
            instance.gameObject.SetActive(true);
            _actionOnGet?.Invoke(key, instance);
        }

        /// <summary>
        /// インスタンスをテンプレートの親へ戻して非アクティブにする
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        /// <param name="instance">返却されたインスタンス</param>
        private void ReleaseInstance(TKey key, T instance) {
            _actionOnRelease?.Invoke(key, instance);
            instance.gameObject.SetActive(false);
            var parent = ResolveTemplate(key).transform.parent;
            if (instance.transform.parent != parent) {
                instance.transform.SetParent(parent, false);
            }
        }

        /// <summary>
        /// インスタンスの GameObject を破棄する
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        /// <param name="instance">破棄するインスタンス</param>
        private void DestroyInstance(TKey key, T instance) {
            if (instance == null) {
                return;
            }

            var instanceObject = instance.gameObject;
            _actionOnDestroy?.Invoke(key, instance);
            Object.Destroy(instanceObject);
        }

        /// <summary>
        /// キーに対応するテンプレートを解決する
        /// </summary>
        /// <param name="key">テンプレートのキー</param>
        private T ResolveTemplate(TKey key) {
            var template = _templateResolver(key);
            if (template == null) {
                throw new InvalidOperationException($"Template is not found. key={key}");
            }

            return template;
        }
    }
}
