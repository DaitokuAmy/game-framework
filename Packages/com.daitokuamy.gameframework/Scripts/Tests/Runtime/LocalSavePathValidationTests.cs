using System;
using System.Collections;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameFramework.Tests {
    /// <summary>
    /// LocalSave のパス検証テスト
    /// </summary>
    public sealed class LocalSavePathValidationTests {
        private const string DefaultEncryptionKey = "ThisIsA32ByteLongEncryptionKey!!";

        private string _relativeSaveDirectory;
        private string _fullSaveDirectory;

        [SetUp]
        public void SetUp() {
            _relativeSaveDirectory = Path.Combine("LocalSaveTests", Guid.NewGuid().ToString("N"));
            _fullSaveDirectory = Path.GetFullPath(Path.Combine(Application.persistentDataPath, _relativeSaveDirectory));

            if (Directory.Exists(_fullSaveDirectory)) {
                Directory.Delete(_fullSaveDirectory, true);
            }
        }

        [TearDown]
        public void TearDown() {
            if (Directory.Exists(_fullSaveDirectory)) {
                Directory.Delete(_fullSaveDirectory, true);
            }
        }

        /// <summary>
        /// 正常な相対フォルダ配下へ保存できることを検証
        /// </summary>
        [Test]
        public void Save_WithValidRelativeFolderPath_WritesUnderPersistentDataPath() {
            using var localSave = new LocalSave(DefaultEncryptionKey, null, _relativeSaveDirectory);

            var data = new SavePayload { Value = 42 };
            localSave.Save(data, "profile");

            var saveFilePath = Path.Combine(_fullSaveDirectory, "profile.sav");
            Assert.That(File.Exists(saveFilePath), Is.True);

            var loaded = localSave.Load<SavePayload>("profile");
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.Value, Is.EqualTo(42));
        }

        /// <summary>
        /// 既存のセーブを置き換えて一時ファイルを残さないことを検証
        /// </summary>
        [Test]
        public void Save_WithExistingFile_ReplacesContents() {
            using var localSave = new LocalSave(DefaultEncryptionKey, null, _relativeSaveDirectory);
            localSave.Save(new SavePayload { Value = 1 }, "profile");
            localSave.Save(new SavePayload { Value = 2 }, "profile");

            Assert.That(localSave.Load<SavePayload>("profile").Value, Is.EqualTo(2));
            Assert.That(Directory.GetFiles(_fullSaveDirectory, "*.tmp"), Is.Empty);
        }

        /// <summary>
        /// 保存先への移動に失敗したときに一時ファイルを削除することを検証
        /// </summary>
        [Test]
        public void Save_WhenDestinationIsDirectory_RemovesTemporaryFile() {
            using var localSave = new LocalSave(DefaultEncryptionKey, null, _relativeSaveDirectory);
            var destination = Path.Combine(_fullSaveDirectory, "profile.sav");
            Directory.CreateDirectory(destination);

            Assert.That(() => localSave.Save(new byte[] { 1 }, "profile"), Throws.InstanceOf<IOException>());
            Assert.That(Directory.Exists(destination), Is.True);
            Assert.That(Directory.GetFiles(_fullSaveDirectory, "*.tmp"), Is.Empty);
        }

        /// <summary>
        /// 保存先から逸脱する folderPath を拒否することを検証
        /// </summary>
        [Test]
        public void Constructor_WithEscapingFolderPath_ThrowsArgumentException() {
            var escapingFolderPath = Path.Combine("..", Guid.NewGuid().ToString("N"));

            Assert.Throws<ArgumentException>(() => {
                using var _ = new LocalSave(DefaultEncryptionKey, null, escapingFolderPath);
            });
        }

        /// <summary>
        /// パス区切りを含む fileName を拒否することを検証
        /// </summary>
        [TestCase("nested/file")]
        [TestCase("nested\\file")]
        public void Save_WithPathSeparatedFileName_ThrowsArgumentException(string fileName) {
            using var localSave = new LocalSave(DefaultEncryptionKey, null, _relativeSaveDirectory);

            Assert.Throws<ArgumentException>(() => localSave.Save(new SavePayload { Value = 1 }, fileName));
        }

        /// <summary>
        /// コピー元の有無と既存のコピー先の上書き指定を検証
        /// </summary>
        [UnityTest]
        public IEnumerator TryCopyAsync_RespectsOverwriteAndMissingSource() {
            return UniTask.ToCoroutine(async () => {
                using var localSave = new LocalSave(DefaultEncryptionKey, null, _relativeSaveDirectory);
                localSave.Save(new byte[] { 1 }, "profile");

                Assert.That(await localSave.TryCopyAsync("missing", "backup"), Is.False);
                Assert.That(localSave.Exists("backup"), Is.False);
                Assert.That(await localSave.TryCopyAsync("profile", "backup"), Is.True);

                localSave.Save(new byte[] { 2 }, "profile");
                Assert.That(await localSave.TryCopyAsync("profile", "backup"), Is.False);
                Assert.That(localSave.LoadForBytes("backup"), Is.EqualTo(new byte[] { 1 }));
                Assert.That(await localSave.TryCopyAsync("profile", "backup", overwrite: true), Is.True);
                Assert.That(localSave.LoadForBytes("backup"), Is.EqualTo(new byte[] { 2 }));
                Assert.That(Directory.GetFiles(_fullSaveDirectory, "*.tmp"), Is.Empty);
            });
        }

        /// <summary>
        /// キャンセル済みのコピーで既存のコピー先を変更しないことを検証
        /// </summary>
        [UnityTest]
        public IEnumerator TryCopyAsync_WhenCanceled_PreservesExistingDestination() {
            return UniTask.ToCoroutine(async () => {
                using var localSave = new LocalSave(DefaultEncryptionKey, null, _relativeSaveDirectory);
                localSave.Save(new byte[] { 1 }, "profile");
                localSave.Save(new byte[] { 2 }, "backup");

                var result = await localSave.TryCopyAsync("profile", "backup", overwrite: true, ct: new CancellationToken(true))
                    .SuppressCancellationThrow();

                Assert.That(result.IsCanceled, Is.True);
                Assert.That(localSave.LoadForBytes("backup"), Is.EqualTo(new byte[] { 2 }));
                Assert.That(Directory.GetFiles(_fullSaveDirectory, "*.tmp"), Is.Empty);
            });
        }

        /// <summary>
        /// 読み込み成功と失敗の種別を結果から判別できることを検証
        /// </summary>
        [UnityTest]
        public IEnumerator LoadWithResultAsync_ReportsStatusAndData() {
            return UniTask.ToCoroutine(async () => {
                using var localSave = new LocalSave(DefaultEncryptionKey, null, _relativeSaveDirectory);
                localSave.Save(new SavePayload { Value = 42 }, "valid");
                localSave.Save(Array.Empty<byte>(), "empty");
                File.WriteAllBytes(Path.Combine(_fullSaveDirectory, "corrupt.sav"), new byte[] { 1 });

                var valid = await localSave.LoadWithResultAsync<SavePayload>("valid");
                Assert.That(valid.Status, Is.EqualTo(LocalSaveLoadStatus.Success));
                Assert.That(valid.Data.Value, Is.EqualTo(42));
                Assert.That((await localSave.LoadWithResultAsync<SavePayload>("missing")).Status, Is.EqualTo(LocalSaveLoadStatus.NotFound));
                Assert.That((await localSave.LoadWithResultAsync<SavePayload>("corrupt")).Status, Is.EqualTo(LocalSaveLoadStatus.DecryptFailed));
                Assert.That((await localSave.LoadWithResultAsync<SavePayload>("empty")).Status, Is.EqualTo(LocalSaveLoadStatus.DeserializeFailed));
            });
        }

#if UNITY_EDITOR
        /// <summary>
        /// 最終検査前と置換直後の取消で、完了結果と保存内容が一致することを確認する
        /// </summary>
        [UnityTest]
        public IEnumerator SaveAsync_CancellationMatchesCommittedFile() {
            return UniTask.ToCoroutine(async () => {
                using var localSave = new LocalSave(DefaultEncryptionKey, null, _relativeSaveDirectory);
                var checkpoint = typeof(LocalSave).GetField("_commitCheckpoint",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                foreach (var (typed, existing) in new[] { (true, true), (false, true), (true, false), (false, false) }) {
                    foreach (var afterCommit in new[] { false, true }) {
                        using var cancellation = new CancellationTokenSource();
                        checkpoint.SetValue(localSave, null);
                        var slot = Guid.NewGuid().ToString("N");
                        if (existing) {
                            localSave.Save(new byte[] { 1 }, slot);
                        }
                        Action<bool> cancel = committed => {
                            if (committed == afterCommit) {
                                cancellation.Cancel();
                            }
                        };
                        checkpoint.SetValue(localSave, cancel);
                        var operation = typed
                            ? localSave.SaveAsync(new SavePayload { Value = 2 }, slot, cancellation.Token)
                            : localSave.SaveAsync(new byte[] { 2 }, slot, cancellation.Token);
                        var canceled = await operation.SuppressCancellationThrow();
                        Assert.That(cancellation.IsCancellationRequested, Is.True);
                        Assert.That(canceled, Is.EqualTo(!afterCommit));
                        if (!existing && !afterCommit) {
                            Assert.That(File.Exists(Path.Combine(_fullSaveDirectory, slot + ".sav")), Is.False);
                        }
                        else if (typed && afterCommit) {
                            Assert.That(localSave.Load<SavePayload>(slot).Value, Is.EqualTo(2));
                        }
                        else {
                            Assert.That(localSave.LoadForBytes(slot), Is.EqualTo(new byte[] { afterCommit ? (byte)2 : (byte)1 }));
                        }
                        Assert.That(Directory.GetFiles(_fullSaveDirectory, "*.tmp"), Is.Empty);
                    }
                }
            });
        }
#endif

        /// <summary>
        /// テスト用保存データ
        /// </summary>
        [Serializable]
        private sealed class SavePayload {
            public int Value;
        }
    }
}
