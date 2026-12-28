using System;
using System.IO;
using System.Text;
using GameBase.DataProtection;
using NUnit.Framework;

namespace GameBase.Tests.Editor.DataProtection
{
    /// <summary>
    /// <see cref="SaveDataStorage"/> の保存、読み込み、復元のテスト。
    /// </summary>
    public sealed class SaveDataStorageTests
    {
        private const string DataName = "player";
        private const string FirstText = "プレイヤー名:たろう / レベル:10 / コイン:500";
        private const string SecondText = "プレイヤー名:たろう / レベル:11 / コイン:800";
        private const string ThirdText = "プレイヤー名:たろう / レベル:12 / コイン:900";

        private string _folderPath;
        private SaveDataStorage _storage;

        /// <summary>
        /// 一時フォルダを保存先にして <see cref="SaveDataStorage"/> を作る。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _folderPath = Path.Combine(Path.GetTempPath(), "GameBaseTests_" + Guid.NewGuid().ToString("N"));
            _storage = new SaveDataStorage(_folderPath, new DataEncryptor(TestKeys.CreateDefault()));
        }

        /// <summary>
        /// 一時フォルダを削除する。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folderPath))
            {
                Directory.Delete(_folderPath, true);
            }
        }

        /// <summary>
        /// 保存した文字列をそのまま読み込める。
        /// </summary>
        [Test]
        public void 文字列を保存して読み込むと元の文字列に戻る()
        {
            Save(FirstText);

            AssertLoaded(SaveDataLoadStatus.Success, FirstText);
        }

        /// <summary>
        /// 上書き保存すると、最後に保存した内容になり、一時ファイルは残らない。
        /// </summary>
        [Test]
        public void 上書き保存すると最後に保存した文字列を読み込み一時ファイルは残らない()
        {
            Save(FirstText);
            Save(SecondText);
            Save(ThirdText);

            AssertLoaded(SaveDataLoadStatus.Success, ThirdText);
            Assert.That(
                Directory.GetFiles(_folderPath),
                Is.EquivalentTo(new[] { _storage.GetFilePath(DataName), _storage.GetBackupFilePath(DataName) }));
        }

        /// <summary>
        /// 本体が壊れた場合は、1つ前の内容に戻る。
        /// </summary>
        [Test]
        public void 本体を壊すとバックアップから1つ前の文字列が復元される()
        {
            Save(FirstText);
            Save(SecondText);
            Corrupt(_storage.GetFilePath(DataName));

            AssertLoaded(SaveDataLoadStatus.RestoredFromBackup, FirstText);
        }

        /// <summary>
        /// 本体のファイルがなくなった場合も、1つ前の内容に戻る。
        /// </summary>
        [Test]
        public void 本体がなくなるとバックアップから1つ前の文字列が復元される()
        {
            Save(FirstText);
            Save(SecondText);
            File.Delete(_storage.GetFilePath(DataName));

            AssertLoaded(SaveDataLoadStatus.RestoredFromBackup, FirstText);
        }

        /// <summary>
        /// 本体のファイルを開けない場合も、1つ前の内容に戻る。
        /// </summary>
        [Test]
        public void 本体のファイルを開けないとバックアップから1つ前の文字列が復元される()
        {
            Save(FirstText);
            Save(SecondText);

            using (new FileStream(_storage.GetFilePath(DataName), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                AssertLoaded(SaveDataLoadStatus.RestoredFromBackup, FirstText);
            }
        }

        /// <summary>
        /// 壊れた本体で、正常なバックアップを上書きしない。
        /// </summary>
        [Test]
        public void 本体が壊れた状態で保存しても正常なバックアップは残る()
        {
            Save(FirstText);
            Save(SecondText);
            Corrupt(_storage.GetFilePath(DataName));

            Save(ThirdText);

            AssertLoaded(SaveDataLoadStatus.Success, ThirdText);
            Corrupt(_storage.GetFilePath(DataName));
            AssertLoaded(SaveDataLoadStatus.RestoredFromBackup, FirstText);
        }

        /// <summary>
        /// 本体もバックアップも壊れている場合は、復元できない。
        /// </summary>
        [Test]
        public void 本体とバックアップの両方を壊すと破損または改ざんになる()
        {
            Save(FirstText);
            Save(SecondText);
            Corrupt(_storage.GetFilePath(DataName));
            Corrupt(_storage.GetBackupFilePath(DataName));

            AssertNotLoaded(SaveDataLoadStatus.Corrupted);
        }

        /// <summary>
        /// 保存する前は、データがない状態になる。
        /// </summary>
        [Test]
        public void 一度も保存していなければデータなしになる()
        {
            AssertNotLoaded(SaveDataLoadStatus.NotFound);
        }

        /// <summary>
        /// ファイルを開けない場合は、保存していない場合と区別する。
        /// </summary>
        [Test]
        public void 本体もバックアップも開けないとデータなしにならず例外が発生する()
        {
            // 同名のフォルダは、権限不足と同じく File.Exists が false になり、開くと例外になる
            Directory.CreateDirectory(_storage.GetFilePath(DataName));
            Directory.CreateDirectory(_storage.GetBackupFilePath(DataName));

            Assert.That(() => _storage.Load(DataName), Throws.InstanceOf<UnauthorizedAccessException>());
        }

        private static void Corrupt(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            bytes[bytes.Length / 2] ^= 1;
            File.WriteAllBytes(path, bytes);
        }

        private void Save(string text)
        {
            _storage.Save(DataName, Encoding.UTF8.GetBytes(text));
        }

        private void AssertLoaded(SaveDataLoadStatus status, string text)
        {
            SaveDataLoadResult result = _storage.Load(DataName);
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(Encoding.UTF8.GetString(result.Data), Is.EqualTo(text));
        }

        private void AssertNotLoaded(SaveDataLoadStatus status)
        {
            SaveDataLoadResult result = _storage.Load(DataName);
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.Data, Is.Null);
        }
    }
}
