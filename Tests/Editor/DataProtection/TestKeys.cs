using System.Linq;

namespace GameBase.Tests.Editor.DataProtection
{
    /// <summary>
    /// テスト専用の鍵。ゲーム本番の鍵には使わない。
    /// </summary>
    internal static class TestKeys
    {
        /// <summary>
        /// テストで通常使う鍵を作る。
        /// </summary>
        /// <returns>32バイトの鍵。</returns>
        public static byte[] CreateDefault()
        {
            return Enumerable.Range(1, 32).Select(value => (byte)value).ToArray();
        }

        /// <summary>
        /// <see cref="CreateDefault"/> と1ビットだけ異なる鍵を作る。
        /// </summary>
        /// <returns>32バイトの鍵。</returns>
        public static byte[] CreateOther()
        {
            byte[] key = CreateDefault();
            key[31] ^= 1;
            return key;
        }
    }
}
