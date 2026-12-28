using System;

namespace GameBase.DataProtection
{
    /// <summary>
    /// データを復号できなかったことを表す例外。破損、改ざん、鍵の不一致、データ名の不一致のいずれかで発生する。
    /// </summary>
    public sealed class DataDecryptionException : Exception
    {
        /// <summary>
        /// 例外を作成する。
        /// </summary>
        /// <param name="message">復号できなかった理由。</param>
        public DataDecryptionException(string message) : base(message)
        {
        }
    }
}
