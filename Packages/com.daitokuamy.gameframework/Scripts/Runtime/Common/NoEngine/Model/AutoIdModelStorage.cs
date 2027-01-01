using System;
using System.Collections.Generic;
using GameFramework.Pooling;

namespace GameFramework {
    /// <summary>
    /// 実行時に採番した ID でモデルを生成・保持・解放するストレージ
    /// </summary>
    /// <typeparam name="TModel">保持するモデルの型</typeparam>
    public sealed class AutoIdModelStorage<TModel> : IDisposable
        where TModel : class, IIdModel<int> {
        private readonly IdModelStorage<int, TModel> _storage = new();
        private readonly int _startId;

        private long _nextId;

        /// <summary>登録順のモデル一覧</summary>
        public IReadOnlyList<TModel> Items => _storage.Items;

        /// <summary>
        /// 採番の開始 ID を指定してストレージを生成する
        /// </summary>
        /// <param name="startId">最初に割り当てる ID</param>
        public AutoIdModelStorage(int startId = 1) {
            _startId = startId;
            _nextId = startId;
        }

        /// <summary>
        /// モデルを生成し、ID を採番して登録する
        /// </summary>
        /// <typeparam name="TConcrete">生成するモデルの型</typeparam>
        public TConcrete Create<TConcrete>() where TConcrete : TModel, new() => _storage.Create<TConcrete>(AllocateId());

        /// <summary>
        /// プールからモデルを取得し、ID を採番して登録する
        /// </summary>
        /// <param name="pool">削除時にモデルを返すプール</param>
        public TModel Create(ObjectPool<TModel> pool) => _storage.Create(AllocateId(), pool);

        /// <summary>
        /// ID を採番してモデルを登録する
        /// </summary>
        /// <param name="model">所有権をストレージへ渡すモデル</param>
        public void Add(TModel model) => _storage.Add(AllocateId(), model);

        /// <summary>
        /// 指定した ID のモデルを取得する
        /// </summary>
        /// <param name="id">取得するモデルの ID</param>
        public TModel Get(int id) => _storage.Get(id);

        /// <summary>
        /// 指定した ID のモデルが登録済みかを調べる
        /// </summary>
        /// <param name="id">調べるモデルの ID</param>
        public bool Contains(int id) => _storage.Contains(id);

        /// <summary>
        /// 指定した ID のモデルを削除し、解放する
        /// </summary>
        /// <param name="id">削除するモデルの ID</param>
        public void Delete(int id) => _storage.Delete(id);

        /// <summary>
        /// 登録済みのモデルをすべて解放し、採番を初期状態に戻す
        /// </summary>
        public void Clear() {
            _storage.Clear();
            _nextId = _startId;
        }

        /// <inheritdoc/>
        public void Dispose() => _storage.Dispose();

        /// <summary>
        /// 次の ID を採番する
        /// </summary>
        private int AllocateId() {
            var id = checked((int)_nextId);
            _nextId++;
            return id;
        }
    }
}
