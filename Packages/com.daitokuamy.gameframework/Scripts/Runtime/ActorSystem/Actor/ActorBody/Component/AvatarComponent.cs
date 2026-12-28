using System;
using System.Collections.Generic;
using System.Linq;

namespace GameFramework.ActorSystem {
    /// <summary>
    /// 素体に定義されたスロットごとにアバターの適用と解除を管理する
    /// </summary>
    public sealed class AvatarComponent : ActorBodyComponent {
        /// <summary>
        /// スロットに適用する処理とその解除を定義する
        /// </summary>
        public interface IResolver {
            /// <summary>対象スロットのキー</summary>
            string Key { get; }

            /// <summary>
            /// パーツを適用する
            /// </summary>
            /// <param name="owner">適用先の素体</param>
            void Setup(ActorBody owner);

            /// <summary>
            /// 適用したパーツを解除する
            /// </summary>
            /// <param name="owner">解除対象の素体</param>
            void Cleanup(ActorBody owner);
        }

        /// <summary>
        /// 指定された値で初期化できるResolver
        /// </summary>
        /// <typeparam name="TValue">適用する値の型</typeparam>
        public interface IResolver<in TValue> : IResolver {
            /// <summary>
            /// 対象スロットと適用する値を設定する
            /// </summary>
            /// <param name="key">対象スロットのキー</param>
            /// <param name="value">適用する値</param>
            void Initialize(string key, TValue value);
        }

        private readonly Dictionary<string, AvatarSlot> _slots = new();
        private readonly Dictionary<string, IResolver> _resolvers = new();

        /// <inheritdoc/>
        public override int ExecutionOrder => 17;

        /// <summary>
        /// 未設定を含むすべてのスロットのキーを取得する
        /// </summary>
        public string[] GetSlotKeys() {
            return _slots.Keys.ToArray();
        }

        /// <summary>
        /// 現在パーツが適用されているキーを取得する
        /// </summary>
        public string[] GetPartKeys() {
            return _resolvers.Keys.ToArray();
        }

        /// <summary>
        /// 指定した型のResolverを生成してパーツを差し替える
        /// </summary>
        /// <typeparam name="TResolver">適用処理の型</typeparam>
        /// <typeparam name="TValue">適用する値の型</typeparam>
        /// <param name="key">対象スロットのキー</param>
        /// <param name="value">適用する値</param>
        public void ChangePart<TResolver, TValue>(string key, TValue value) where TResolver : IResolver<TValue>, new() {
            var slot = GetSlot(key);
            var resolver = new TResolver();
            resolver.Initialize(key, value);
            ApplyPart(slot, resolver);
        }

        /// <summary>
        /// 指定したResolverでパーツを差し替える
        /// </summary>
        /// <param name="resolver">適用するResolver</param>
        public void ChangePart(IResolver resolver) {
            if (resolver == null) {
                throw new ArgumentNullException(nameof(resolver));
            }

            ApplyPart(GetSlot(resolver.Key), resolver);
        }

        /// <summary>
        /// 初期状態にかかわらずスロットを空にする
        /// </summary>
        /// <param name="key">対象スロットのキー</param>
        public void RemovePart(string key) {
            ApplyPart(GetSlot(key), null);
        }

        /// <summary>
        /// スロットを初期状態に戻す
        /// </summary>
        /// <param name="key">対象スロットのキー</param>
        public void ResetPart(string key) {
            var slot = GetSlot(key);
            ApplyPart(slot, slot.CreateDefaultResolver());
        }

        /// <summary>
        /// 空のスロットも含めて全スロットを初期状態に戻す
        /// </summary>
        public void ResetParts() {
            foreach (var slot in _slots.Values) {
                ApplyPart(slot, slot.CreateDefaultResolver());
            }
        }

        /// <inheritdoc/>
        protected override void InitializeInternal(IScope scope) {
            foreach (var slot in Body.GetComponentsInChildren<AvatarSlot>(true)) {
                if (string.IsNullOrWhiteSpace(slot.Key) || !_slots.TryAdd(slot.Key, slot)) {
                    throw new InvalidOperationException($"Invalid or duplicate avatar slot '{slot.Key}' on {Body.GameObject.name}.");
                }
            }

            ResetParts();
        }

        /// <inheritdoc/>
        protected override void DisposeInternal() {
            foreach (var resolver in _resolvers.Values) {
                resolver.Cleanup(Body);
            }

            _resolvers.Clear();
            _slots.Clear();
        }

        /// <summary>
        /// 素体に定義済みのスロットを取得する
        /// </summary>
        /// <param name="key">対象スロットのキー</param>
        internal AvatarSlot GetSlot(string key) {
            if (!_slots.TryGetValue(key, out var slot)) {
                throw new ArgumentException($"Unknown avatar slot '{key}'.", nameof(key));
            }

            return slot;
        }

        /// <summary>
        /// 対象キーを検証してから現在のパーツを解除し、新しい状態を適用する
        /// </summary>
        /// <param name="slot">変更するスロット</param>
        /// <param name="resolver">適用するResolver。空にする場合はnull</param>
        private void ApplyPart(AvatarSlot slot, IResolver resolver) {
            if (resolver != null && resolver.Key != slot.Key) {
                throw new InvalidOperationException($"Resolver key '{resolver.Key}' does not match avatar slot '{slot.Key}'.");
            }

            if (_resolvers.Remove(slot.Key, out var current)) {
                current.Cleanup(Body);
            }

            if (resolver != null) {
                resolver.Setup(Body);
                _resolvers.Add(slot.Key, resolver);
            }
        }
    }
}
