namespace GameBase.DataProtection
{
    /// <summary>
    /// セーブデータの読み込み結果。
    /// </summary>
    public sealed class SaveDataLoadResult
    {
        internal SaveDataLoadResult(SaveDataLoadStatus status, byte[] data)
        {
            Status = status;
            Data = data;
        }

        /// <summary>
        /// 読み込み結果の種類。
        /// </summary>
        public SaveDataLoadStatus Status { get; }

        /// <summary>
        /// 復号したデータ。<see cref="Status"/> が <see cref="SaveDataLoadStatus.NotFound"/> か
        /// <see cref="SaveDataLoadStatus.Corrupted"/> の場合は <c>null</c>。
        /// </summary>
        public byte[] Data { get; }
    }
}
