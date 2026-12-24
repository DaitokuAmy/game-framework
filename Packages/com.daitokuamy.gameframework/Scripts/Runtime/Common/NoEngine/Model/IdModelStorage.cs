using System;
using System.Collections.Generic;
using GameFramework.Pooling;

namespace GameFramework {
    /// <summary>
    /// 指定 ID でモデルを生成・保持・解放するストレージ
    /// </summary>
    /// <typeparam name="TKey">モデルの ID の型</typeparam>
    /// <typeparam name="TModel">保持するモデルの型</typeparam>
    public sealed class IdModelStorage<TKey, TModel> : IDisposable
        where TModel : class, IIdModel<TKey> {
        private readonly Dictionary<TKey, (TModel Model, ObjectPool<TModel> Pool)> _entries = new();
        private readonly List<TModel> _models = new();
        private readonly IReadOnlyList<TModel> _items;

        private bool _disposed;

        /// <summary>登録順のモデル一覧</summary>
        public IReadOnlyList<TModel> Items => _items;

        /// <summary>
        /// 空のストレージを生成する
        /// </summary>
        public IdModelStorage() {
            _items = _models.AsReadOnly();
        }

        /// <summary>
        /// 指定した ID でモデルを生成し、登録する
        /// </summary>
        /// <typeparam name="TConcrete">生成するモデルの型</typeparam>
        /// <param name="id">モデルに割り当てる ID</param>
        public TConcrete Create<TConcrete>(TKey id) where TConcrete : TModel, new() {
            EnsureIdAvailable(id);
            var model = new TConcrete();
            Register(id, model, null);
            return model;
        }

        /// <summary>
        /// プールからモデルを取得し、指定した ID で登録する
        /// </summary>
        /// <param name="id">モデルに割り当てる ID</param>
        /// <param name="pool">削除時にモデルを返すプール</param>
        public TModel Create(TKey id, ObjectPool<TModel> pool) {
            EnsureIdAvailable(id);
            if (pool == null) {
                throw new ArgumentNullException(nameof(pool));
            }

            var model = pool.Get();
            Register(id, model, pool);
            return model;
        }

        /// <summary>
        /// 指定した ID でモデルを登録する
        /// </summary>
        /// <param name="id">モデルに割り当てる ID</param>
        /// <param name="model">所有権をストレージへ渡すモデル</param>
        public void Add(TKey id, TModel model) {
            EnsureIdAvailable(id);
            Register(id, model, null);
        }

        /// <summary>
        /// 指定した ID のモデルを取得する
        /// </summary>
        /// <param name="id">取得するモデルの ID</param>
        public TModel Get(TKey id) => _entries.TryGetValue(id, out var entry) ? entry.Model : null;

        /// <summary>
        /// 指定した ID のモデルが登録済みかを調べる
        /// </summary>
        /// <param name="id">調べるモデルの ID</param>
        public bool Contains(TKey id) => _entries.ContainsKey(id);

        /// <summary>
        /// 指定した ID のモデルを削除し、解放する
        /// </summary>
        /// <param name="id">削除するモデルの ID</param>
        public void Delete(TKey id) {
            if (!_entries.Remove(id, out var entry)) {
                return;
            }

            var index = _models.FindIndex(model => ReferenceEquals(model, entry.Model));
            _models.RemoveAt(index);

            if (entry.Pool == null && entry.Model is IDisposable disposable) {
                disposable.Dispose();
            }

            entry.Pool?.Release(entry.Model);
        }

        /// <summary>
        /// 登録済みのモデルをすべて解放する
        /// </summary>
        public void Clear() {
            foreach (var id in new List<TKey>(_entries.Keys)) {
                Delete(id);
            }
        }

        /// <inheritdoc/>
        public void Dispose() {
            _disposed = true;
            Clear();
        }

        /// <summary>
        /// 同じストレージに ID が登録済みである場合はエラーにする
        /// </summary>
        /// <param name="id">登録予定の ID</param>
        private void EnsureIdAvailable(TKey id) {
            if (_disposed) {
                throw new ObjectDisposedException(nameof(IdModelStorage<TKey, TModel>));
            }

            if (_entries.ContainsKey(id)) {
                throw new ArgumentException($"Model ID '{id}' is already in use.", nameof(id));
            }
        }

        /// <summary>
        /// モデルを ID と一覧に登録する
        /// </summary>
        /// <param name="id">モデルに割り当てる ID</param>
        /// <param name="model">登録するモデル</param>
        /// <param name="pool">削除時の返却先</param>
        private void Register(TKey id, TModel model, ObjectPool<TModel> pool) {
            if (model == null) {
                throw new ArgumentNullException(nameof(model));
            }

            if (model.Id is not null && _entries.TryGetValue(model.Id, out var existing) && ReferenceEquals(existing.Model, model)) {
                throw new ArgumentException("The model is already registered.", nameof(model));
            }

            model.SetId(id);
            _entries.Add(id, (model, pool));
            _models.Add(model);
        }
    }
}
