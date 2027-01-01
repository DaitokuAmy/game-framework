using System.Collections.Generic;
using System.Collections.Specialized;
using NUnit.Framework;

namespace GameFramework.Tests {
    /// <summary>監視可能なコレクションの差分を検証する</summary>
    public sealed class ObservableCollectionTests {
        /// <summary>
        /// 辞書への再入更新を即時反映し、差分は変更順に配信することを検証する
        /// </summary>
        [Test]
        public void Dictionary_ReentrantReplacement_DeliversChangesInOrder() {
            var dictionary = new ObservableDictionary<string, int>();
            IReadOnlyObservableDictionary<string, int> readOnly = dictionary;
            var changes = new List<ObservableCollectionChange<KeyValuePair<string, int>>>();

            using var writer = readOnly.Subscribe(change => {
                if (change.Action == NotifyCollectionChangedAction.Add) {
                    dictionary["key"] = 2;
                }
            });
            using var reader = readOnly.Subscribe(changes.Add);

            dictionary.Add("key", 1);
            Assert.That(dictionary.TryAdd("key", 3), Is.False);

            Assert.That(changes.Count, Is.EqualTo(2));
            Assert.That(changes[0].Action, Is.EqualTo(NotifyCollectionChangedAction.Add));
            Assert.That(changes[0].NewItem.Value, Is.EqualTo(1));
            Assert.That(changes[1].Action, Is.EqualTo(NotifyCollectionChangedAction.Replace));
            Assert.That(changes[1].OldItem.Value, Is.EqualTo(1));
            Assert.That(changes[1].NewItem.Value, Is.EqualTo(readOnly["key"]));
        }

        /// <summary>
        /// リストの差分から通知順に同じ要素を復元できることを検証する
        /// </summary>
        [Test]
        public void List_ReentrantClearAndAdd_CanReplayChanges() {
            var list = new ObservableList<int>();
            IReadOnlyObservableList<int> readOnly = list;
            var copy = new List<int>();

            using var writer = readOnly.Subscribe(change => {
                if (change.Action == NotifyCollectionChangedAction.Add && change.NewItem == 1) {
                    list.Clear();
                    list.Add(2);
                }
            });
            using var reader = readOnly.Subscribe(change => {
                switch (change.Action) {
                    case NotifyCollectionChangedAction.Add:
                        copy.Insert(change.Index, change.NewItem);
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        copy[change.Index] = change.NewItem;
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        copy.RemoveAt(change.Index);
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        copy.Clear();
                        break;
                }
            });

            list.Add(1);
            list.Insert(0, 3);
            list[1] = 4;
            list.Remove(3);

            Assert.That(copy, Is.EqualTo(new[] { 4 }));
            Assert.That(copy, Is.EqualTo(readOnly));
        }

        /// <summary>
        /// 集合の削除差分が実際に格納されていた要素を返すことを検証する
        /// </summary>
        [Test]
        public void HashSet_RemoveEqualItem_ReportsStoredItem() {
            var set = new ObservableHashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            set.Add("Stored");
            IReadOnlyObservableHashSet<string> readOnly = set;
            var changes = new List<ObservableCollectionChange<string>>();
            using var subscription = readOnly.Subscribe(changes.Add);

            Assert.That(readOnly.Contains("stored"), Is.True);
            Assert.That(set.Add("stored"), Is.False);
            Assert.That(set.Remove("stored"), Is.True);
            Assert.That(set.Remove("stored"), Is.False);
            set.Clear();

            Assert.That(readOnly.Count, Is.Zero);
            Assert.That(changes.Count, Is.EqualTo(1));
            Assert.That(changes[0].Action, Is.EqualTo(NotifyCollectionChangedAction.Remove));
            Assert.That(changes[0].OldItem, Is.EqualTo("Stored"));
        }
    }
}