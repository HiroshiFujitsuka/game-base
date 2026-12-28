using System;
using System.Linq;
using System.Text;
using GameBase.DataProtection;
using NUnit.Framework;

namespace GameBase.Tests.Editor.DataProtection
{
    /// <summary>
    /// <see cref="DataEncryptor"/> の暗号化・復号と改ざん検知のテスト。
    /// </summary>
    public sealed class DataEncryptorTests
    {
        private const string DataName = "player";
        private const string OriginalText = "プレイヤー名:たろう / レベル:10 / コイン:500";

        private DataEncryptor _encryptor;

        /// <summary>
        /// テスト用の鍵で <see cref="DataEncryptor"/> を作る。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _encryptor = new DataEncryptor(TestKeys.CreateDefault());
        }

        /// <summary>
        /// 文字列が、暗号化と復号を経て元に戻る。
        /// </summary>
        [Test]
        public void 文字列を暗号化して復号すると元の文字列に戻る()
        {
            byte[] original = Encoding.UTF8.GetBytes(OriginalText);

            byte[] encrypted = _encryptor.Encrypt(DataName, original);
            byte[] decrypted = _encryptor.Decrypt(DataName, encrypted);

            Log(original, encrypted, decrypted);
            Assert.That(Encoding.UTF8.GetString(decrypted), Is.EqualTo(OriginalText));
        }

        /// <summary>
        /// 暗号化後のデータから、元の文字列を読み取れない。
        /// </summary>
        [Test]
        public void 暗号化後のデータを文字列にしても元の文字列は一部も含まれない()
        {
            byte[] original = Encoding.UTF8.GetBytes(OriginalText);

            byte[] encrypted = _encryptor.Encrypt(DataName, original);

            Log(original, encrypted, _encryptor.Decrypt(DataName, encrypted));
            string encryptedText = Encoding.UTF8.GetString(encrypted);
            Assert.That(encryptedText, Is.Not.EqualTo(OriginalText));
            foreach (var part in new[] { "プレイヤー名", "たろう", "レベル:10", "コイン:500" })
            {
                Assert.That(encryptedText, Does.Not.Contain(part));
            }
        }

        /// <summary>
        /// 同じ文字列でも、暗号化の結果は毎回変わる。
        /// </summary>
        [Test]
        public void 同じ文字列を2回暗号化すると結果が異なりどちらも元に戻る()
        {
            byte[] original = Encoding.UTF8.GetBytes(OriginalText);

            byte[] first = _encryptor.Encrypt(DataName, original);
            byte[] second = _encryptor.Encrypt(DataName, original);
            byte[] firstDecrypted = _encryptor.Decrypt(DataName, first);
            byte[] secondDecrypted = _encryptor.Decrypt(DataName, second);

            Log(original, first, firstDecrypted);
            Log(original, second, secondDecrypted);
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(Encoding.UTF8.GetString(firstDecrypted), Is.EqualTo(OriginalText));
            Assert.That(Encoding.UTF8.GetString(secondDecrypted), Is.EqualTo(OriginalText));
        }

        /// <summary>
        /// 空のデータも元に戻る。
        /// </summary>
        [Test]
        public void 空のデータを暗号化して復号すると空のデータに戻る()
        {
            var original = Array.Empty<byte>();

            byte[] encrypted = _encryptor.Encrypt(DataName, original);
            byte[] decrypted = _encryptor.Decrypt(DataName, encrypted);

            Log(original, encrypted, decrypted);
            Assert.That(decrypted, Is.Empty);
        }

        /// <summary>
        /// 文字列として扱えない値を含むデータも元に戻る。
        /// </summary>
        [Test]
        public void 全ての値0から255を含むデータを暗号化して復号すると元に戻る()
        {
            byte[] original = Enumerable.Range(0, 256).Select(value => (byte)value).ToArray();

            byte[] encrypted = _encryptor.Encrypt(DataName, original);
            byte[] decrypted = _encryptor.Decrypt(DataName, encrypted);

            Log(original, encrypted, decrypted);
            Assert.That(decrypted, Is.EqualTo(original));
        }

        /// <summary>
        /// どの位置の1バイトが変わっても検知する。
        /// </summary>
        [Test]
        public void どの位置の1バイトを変更しても復号に失敗する()
        {
            byte[] encrypted = EncryptOriginalText();
            for (var i = 0; i < encrypted.Length; i++)
            {
                var tampered = (byte[])encrypted.Clone();
                tampered[i] ^= 1;
                AssertDecryptionFails(_encryptor, DataName, tampered, $"{i}バイト目を変更");
            }
        }

        /// <summary>
        /// 末尾がどの長さで失われても検知する。
        /// </summary>
        [Test]
        public void 末尾を切り詰めると復号に失敗する()
        {
            byte[] encrypted = EncryptOriginalText();
            for (var length = 0; length < encrypted.Length; length++)
            {
                AssertDecryptionFails(_encryptor, DataName, encrypted.Take(length).ToArray(), $"{length}バイトに切り詰め");
            }
        }

        /// <summary>
        /// 暗号化したときと違う鍵では復号できない。
        /// </summary>
        [Test]
        public void 別の鍵では復号に失敗する()
        {
            var other = new DataEncryptor(TestKeys.CreateOther());
            AssertDecryptionFails(other, DataName, EncryptOriginalText(), "別の鍵");
        }

        /// <summary>
        /// 暗号化したときと違うデータ名では復号できない。
        /// </summary>
        [Test]
        public void 別のデータ名では復号に失敗する()
        {
            AssertDecryptionFails(_encryptor, "settings", EncryptOriginalText(), "別のデータ名");
        }

        private static void AssertDecryptionFails(DataEncryptor encryptor, string dataName, byte[] encrypted, string message)
        {
            Assert.That(() => encryptor.Decrypt(dataName, encrypted), Throws.TypeOf<DataDecryptionException>(), message);
        }

        private static void Log(byte[] original, byte[] encrypted, byte[] decrypted)
        {
            UnityEngine.Debug.Log(
                $"元の文字列: {ToLogText(original)}\n"
                + $"暗号化後（UTF-8の文字列）: {ToLogText(encrypted)}\n"
                + $"暗号化後（Base64）: {Convert.ToBase64String(encrypted)}\n"
                + $"復号後の文字列: {ToLogText(decrypted)}");
        }

        // NULなどの制御文字があるとログが途中で切れるため、\u0000 の形に置き換える
        private static string ToLogText(byte[] data)
        {
            string text = Encoding.UTF8.GetString(data);
            return string.Concat(text.Select(c => char.IsControl(c) ? $"\\u{(int)c:x4}" : c.ToString()));
        }

        private byte[] EncryptOriginalText()
        {
            return _encryptor.Encrypt(DataName, Encoding.UTF8.GetBytes(OriginalText));
        }
    }
}
