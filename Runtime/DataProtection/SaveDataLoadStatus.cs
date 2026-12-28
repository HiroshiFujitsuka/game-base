namespace GameBase.DataProtection
{
    /// <summary>
    /// セーブデータの読み込み結果の種類。
    /// </summary>
    public enum SaveDataLoadStatus
    {
        /// <summary>
        /// 本体を読み込めた。
        /// </summary>
        Success,

        /// <summary>
        /// 本体を読めなかったため、1つ前に保存したバックアップから復元した。
        /// </summary>
        RestoredFromBackup,

        /// <summary>
        /// 本体もバックアップも存在しない（一度も保存していない）。
        /// </summary>
        NotFound,

        /// <summary>
        /// ファイルはあるが、破損または改ざんされていて、バックアップからも復元できない。
        /// </summary>
        Corrupted,
    }
}
