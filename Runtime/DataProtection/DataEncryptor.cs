using System;
using System.Security.Cryptography;
using System.Text;

namespace GameBase.DataProtection
{
    /// <summary>
    /// AES-256-CBCによる暗号化と、HMAC-SHA256による改ざん検知を行う（Encrypt-then-MAC）。
    /// 出力の形式は「識別子(4) + バージョン(1) | IV(16) | 暗号文 | HMAC(32)」。
    /// </summary>
    public sealed class DataEncryptor
    {
        private const int IVSize = 16;
        private const int BlockSize = 16;
        private const int MacSize = 32;

        private const string EncryptionPurpose = "GameBase.DataProtection.Encryption";
        private const string AuthenticationPurpose = "GameBase.DataProtection.Authentication";

        // 識別子 "GBDP" + 形式のバージョン
        private static readonly byte[] s_header = { 0x47, 0x42, 0x44, 0x50, 1 };

        // 不正な文字を置き換えず例外にする（異なるデータ名から同じ鍵が作られるのを防ぐ）
        private static readonly UTF8Encoding s_strictUtf8 = new UTF8Encoding(false, true);

        private readonly byte[] _secretKey;

        /// <summary>
        /// 秘密鍵を指定して作成する。
        /// </summary>
        /// <param name="secretKey">32バイトの秘密鍵。内部に複製して保持する。</param>
        /// <exception cref="ArgumentNullException"><paramref name="secretKey"/> が <c>null</c> の場合。</exception>
        /// <exception cref="ArgumentException"><paramref name="secretKey"/> が32バイトでない場合。</exception>
        public DataEncryptor(byte[] secretKey)
        {
            SecretKey.Validate(secretKey, nameof(secretKey));
            _secretKey = (byte[])secretKey.Clone();
        }

        /// <summary>
        /// データを暗号化する。同じデータでも、結果は呼び出すたびに異なる。
        /// </summary>
        /// <param name="dataName">データ名。復号時にも同じ名前が必要になる。</param>
        /// <param name="plainData">暗号化するデータ。空でもよい。</param>
        /// <returns>暗号化したデータ。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="plainData"/> が <c>null</c> の場合。</exception>
        /// <exception cref="ArgumentException"><paramref name="dataName"/> が空か、不正な文字を含む場合。</exception>
        public byte[] Encrypt(string dataName, byte[] plainData)
        {
            ValidateDataName(dataName);
            if (plainData == null)
            {
                throw new ArgumentNullException(nameof(plainData));
            }

            var iv = new byte[IVSize];
            using (var random = new RNGCryptoServiceProvider())
            {
                random.GetBytes(iv);
            }

            byte[] cipherText;
            using (var aes = CreateAes(dataName, iv))
            using (var transform = aes.CreateEncryptor())
            {
                cipherText = transform.TransformFinalBlock(plainData, 0, plainData.Length);
            }

            var authenticatedSize = s_header.Length + IVSize + cipherText.Length;
            var result = new byte[authenticatedSize + MacSize];
            Buffer.BlockCopy(s_header, 0, result, 0, s_header.Length);
            Buffer.BlockCopy(iv, 0, result, s_header.Length, IVSize);
            Buffer.BlockCopy(cipherText, 0, result, s_header.Length + IVSize, cipherText.Length);

            byte[] mac = ComputeMac(dataName, result, authenticatedSize);
            Buffer.BlockCopy(mac, 0, result, authenticatedSize, MacSize);
            return result;
        }

        /// <summary>
        /// 改ざんされていないことを確認してから、データを復号する。
        /// </summary>
        /// <param name="dataName">暗号化したときのデータ名。</param>
        /// <param name="encryptedData"><see cref="Encrypt"/> で暗号化したデータ。</param>
        /// <returns>復号したデータ。</returns>
        /// <exception cref="DataDecryptionException">破損、改ざん、鍵やデータ名の不一致により復号できない場合。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="encryptedData"/> が <c>null</c> の場合。</exception>
        /// <exception cref="ArgumentException"><paramref name="dataName"/> が空か、不正な文字を含む場合。</exception>
        public byte[] Decrypt(string dataName, byte[] encryptedData)
        {
            ValidateDataName(dataName);
            if (encryptedData == null)
            {
                throw new ArgumentNullException(nameof(encryptedData));
            }

            // PKCS7では、空のデータでも暗号文が1ブロックになる
            if (encryptedData.Length < s_header.Length + IVSize + BlockSize + MacSize)
            {
                throw new DataDecryptionException("データが短すぎます。");
            }

            if (!encryptedData.AsSpan(0, s_header.Length).SequenceEqual(s_header))
            {
                throw new DataDecryptionException("識別子またはバージョンが対応する形式と一致しません。");
            }

            var authenticatedSize = encryptedData.Length - MacSize;
            byte[] expectedMac = ComputeMac(dataName, encryptedData, authenticatedSize);
            if (!CryptographicOperations.FixedTimeEquals(expectedMac, encryptedData.AsSpan(authenticatedSize)))
            {
                throw new DataDecryptionException("データが破損または改ざんされているか、鍵またはデータ名が一致しません。");
            }

            byte[] iv = encryptedData.AsSpan(s_header.Length, IVSize).ToArray();
            var cipherOffset = s_header.Length + IVSize;
            using (var aes = CreateAes(dataName, iv))
            using (var transform = aes.CreateDecryptor())
            {
                return transform.TransformFinalBlock(encryptedData, cipherOffset, authenticatedSize - cipherOffset);
            }
        }

        private static void ValidateDataName(string dataName)
        {
            if (string.IsNullOrEmpty(dataName))
            {
                throw new ArgumentException("データ名を指定してください。", nameof(dataName));
            }
        }

        // Aes.Create() は実装クラスを名前で探すため、IL2CPPのコードストリッピングで失敗しうる。型を直接参照する。
        private Aes CreateAes(string dataName, byte[] iv)
        {
            return new AesManaged
            {
                KeySize = 256,
                Mode = CipherMode.CBC,
                Padding = PaddingMode.PKCS7,
                Key = DeriveKey(EncryptionPurpose, dataName),
                IV = iv,
            };
        }

        private byte[] ComputeMac(string dataName, byte[] buffer, int count)
        {
            using (var hmac = new HMACSHA256(DeriveKey(AuthenticationPurpose, dataName)))
            {
                return hmac.ComputeHash(buffer, 0, count);
            }
        }

        private byte[] DeriveKey(string purpose, string dataName)
        {
            // 用途は固定の文字列なので、区切り文字で用途とデータ名の境界が一意に決まる
            byte[] info = s_strictUtf8.GetBytes(purpose + "\0" + dataName);
            using (var hmac = new HMACSHA256(_secretKey))
            {
                return hmac.ComputeHash(info);
            }
        }
    }
}
