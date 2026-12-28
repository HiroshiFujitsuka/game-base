using GameBase.DataProtection;
using GameBase.Editor.DataProtection;
using NUnit.Framework;

namespace GameBase.Tests.Editor.DataProtection
{
    /// <summary>
    /// 秘密鍵の生成と合成のテスト。
    /// </summary>
    public sealed class SecretKeyTests
    {
        /// <summary>
        /// 合成した鍵は、2つの値のXORになる。
        /// </summary>
        [Test]
        public void 分割した2つの値をXORで合成すると元の鍵になる()
        {
            byte[] key = TestKeys.CreateDefault();
            var partA = new byte[SecretKey.Size];
            var partB = new byte[SecretKey.Size];
            for (var i = 0; i < SecretKey.Size; i++)
            {
                partA[i] = (byte)(200 - i);
                partB[i] = (byte)(key[i] ^ partA[i]);
            }

            Assert.That(SecretKey.Combine(partA, partB), Is.EqualTo(key));
        }

        /// <summary>
        /// 生成した値は32バイトで、生成するたびに別の鍵になる。
        /// </summary>
        [Test]
        public void 生成した2つの値は32バイトで毎回異なる鍵になる()
        {
            (byte[] firstA, byte[] firstB) = SecretKeyGenerator.GenerateParts();
            (byte[] secondA, byte[] secondB) = SecretKeyGenerator.GenerateParts();

            Assert.That(firstA, Has.Length.EqualTo(SecretKey.Size));
            Assert.That(firstB, Has.Length.EqualTo(SecretKey.Size));
            Assert.That(SecretKey.Combine(secondA, secondB), Is.Not.EqualTo(SecretKey.Combine(firstA, firstB)));
        }
    }
}
