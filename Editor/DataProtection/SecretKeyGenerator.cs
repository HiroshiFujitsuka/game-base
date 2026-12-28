using System.Security.Cryptography;
using GameBase.DataProtection;

namespace GameBase.Editor.DataProtection
{
    /// <summary>
    /// 秘密鍵を安全な乱数で生成し、2つの値に分割する。
    /// </summary>
    public static class SecretKeyGenerator
    {
        /// <summary>
        /// 新しい秘密鍵を生成し、2つに分割した値を返す。<see cref="SecretKey.Combine"/> で元の鍵に戻る。
        /// </summary>
        /// <returns>分割した2つの値（それぞれ32バイト）。片方だけでは鍵を求められない。</returns>
        public static (byte[] PartA, byte[] PartB) GenerateParts()
        {
            var key = new byte[SecretKey.Size];
            var partA = new byte[SecretKey.Size];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(key);
                random.GetBytes(partA);
            }

            // key ^ partA をもう片方にすると、partA ^ partB が key になる
            byte[] partB = SecretKey.Combine(key, partA);
            return (partA, partB);
        }
    }
}
