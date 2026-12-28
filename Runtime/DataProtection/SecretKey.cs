using System;

namespace GameBase.DataProtection
{
    /// <summary>
    /// 秘密鍵の長さの定義と、2つに分割した値からの合成。鍵そのものはゲーム側で用意する。
    /// </summary>
    public static class SecretKey
    {
        /// <summary>
        /// 秘密鍵と、分割した値それぞれのバイト数。
        /// </summary>
        public const int Size = 32;

        /// <summary>
        /// 分割した2つの値をXORで合成し、秘密鍵を作る。
        /// </summary>
        /// <param name="partA">分割した値の1つ目（32バイト）。</param>
        /// <param name="partB">分割した値の2つ目（32バイト）。</param>
        /// <returns>32バイトの秘密鍵。</returns>
        /// <exception cref="ArgumentNullException">引数が <c>null</c> の場合。</exception>
        /// <exception cref="ArgumentException">引数が32バイトでない場合。</exception>
        public static byte[] Combine(byte[] partA, byte[] partB)
        {
            Validate(partA, nameof(partA));
            Validate(partB, nameof(partB));

            var key = new byte[Size];
            for (var i = 0; i < Size; i++)
            {
                key[i] = (byte)(partA[i] ^ partB[i]);
            }

            return key;
        }

        internal static void Validate(byte[] value, string paramName)
        {
            if (value == null)
            {
                throw new ArgumentNullException(paramName);
            }

            if (value.Length != Size)
            {
                throw new ArgumentException($"{Size}バイトである必要があります（実際: {value.Length}バイト）。", paramName);
            }
        }
    }
}
