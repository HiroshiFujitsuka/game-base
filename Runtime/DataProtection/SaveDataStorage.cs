using System;
using System.IO;

namespace GameBase.DataProtection
{
    /// <summary>
    /// セーブデータを暗号化してファイルに保存し、読み込む。1つ前に保存した内容をバックアップとして残す。
    /// 同じデータ名に対する保存と読み込みを、複数のスレッドから同時に呼び出すことはできない。
    /// </summary>
    public sealed class SaveDataStorage
    {
        private const string FileExtension = ".sav";
        private const string BackupExtension = ".bak";
        private const string TemporaryExtension = ".tmp";

        private readonly string _folderPath;
        private readonly DataEncryptor _encryptor;

        /// <summary>
        /// 保存先と暗号化の処理を指定して作成する。
        /// </summary>
        /// <param name="folderPath">保存先のフォルダ（通常は <c>Application.persistentDataPath</c>）。なければ保存時に作成する。</param>
        /// <param name="encryptor">暗号化と復号に使うインスタンス。</param>
        /// <exception cref="ArgumentException"><paramref name="folderPath"/> が空の場合。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="encryptor"/> が <c>null</c> の場合。</exception>
        public SaveDataStorage(string folderPath, DataEncryptor encryptor)
        {
            if (string.IsNullOrEmpty(folderPath))
            {
                throw new ArgumentException("保存先のフォルダを指定してください。", nameof(folderPath));
            }

            _folderPath = folderPath;
            _encryptor = encryptor ?? throw new ArgumentNullException(nameof(encryptor));
        }

        /// <summary>
        /// データを保存する。一時ファイルへ書き込んでから本体と置き換え、それまでの本体をバックアップにする。
        /// 書き込みに失敗した場合は、<see cref="IOException"/> などのファイル操作の例外がそのまま発生する。
        /// </summary>
        /// <param name="dataName">データ名。ファイル名にも使う。</param>
        /// <param name="data">保存するデータ。</param>
        /// <exception cref="ArgumentNullException"><paramref name="data"/> が <c>null</c> の場合。</exception>
        /// <exception cref="ArgumentException"><paramref name="dataName"/> が空か、ファイル名に使えない文字を含む場合。</exception>
        public void Save(string dataName, byte[] data)
        {
            string filePath = GetFilePath(dataName);
            byte[] encryptedData = _encryptor.Encrypt(dataName, data);

            Directory.CreateDirectory(_folderPath);
            var temporaryPath = filePath + TemporaryExtension;
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(encryptedData, 0, encryptedData.Length);
                stream.Flush(true);
            }

            if (!File.Exists(filePath))
            {
                File.Move(temporaryPath, filePath);
                return;
            }

            // 壊れた本体で正常なバックアップを上書きしないよう、本体が正常なときだけバックアップにする
            var isCurrentValid = Read(dataName, filePath).Status == SaveDataLoadStatus.Success;
            File.Replace(temporaryPath, filePath, isCurrentValid ? GetBackupFilePath(dataName) : null);
        }

        /// <summary>
        /// データを読み込む。本体を読めない場合はバックアップから復元する。
        /// バックアップから復元しても、次に保存するまでファイルは書き換えない。
        /// 本体のファイルを開けず（権限の不足など）、バックアップからも復元できない場合は、
        /// 破損とは区別し、ファイル操作の例外がそのまま発生する。
        /// </summary>
        /// <param name="dataName">保存したときのデータ名。</param>
        /// <returns>読み込み結果。</returns>
        /// <exception cref="ArgumentException"><paramref name="dataName"/> が空か、ファイル名に使えない文字を含む場合。</exception>
        public SaveDataLoadResult Load(string dataName)
        {
            string filePath = GetFilePath(dataName);
            string backupPath = GetBackupFilePath(dataName);

            SaveDataLoadResult current;
            try
            {
                current = Read(dataName, filePath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                SaveDataLoadResult fallback = Read(dataName, backupPath);
                if (fallback.Status != SaveDataLoadStatus.Success)
                {
                    throw;
                }

                return new SaveDataLoadResult(SaveDataLoadStatus.RestoredFromBackup, fallback.Data);
            }

            if (current.Status == SaveDataLoadStatus.Success)
            {
                return current;
            }

            SaveDataLoadResult backup = Read(dataName, backupPath);
            if (backup.Status == SaveDataLoadStatus.Success)
            {
                return new SaveDataLoadResult(SaveDataLoadStatus.RestoredFromBackup, backup.Data);
            }

            var isNotFound = current.Status == SaveDataLoadStatus.NotFound && backup.Status == SaveDataLoadStatus.NotFound;
            return new SaveDataLoadResult(isNotFound ? SaveDataLoadStatus.NotFound : SaveDataLoadStatus.Corrupted, null);
        }

        /// <summary>
        /// 本体のファイルのパスを取得する。
        /// </summary>
        /// <param name="dataName">データ名。</param>
        /// <returns>本体のファイルのパス。ファイルが存在するとは限らない。</returns>
        /// <exception cref="ArgumentException"><paramref name="dataName"/> が空か、ファイル名に使えない文字を含む場合。</exception>
        public string GetFilePath(string dataName)
        {
            if (string.IsNullOrEmpty(dataName))
            {
                throw new ArgumentException("データ名を指定してください。", nameof(dataName));
            }

            if (dataName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException($"データ名にファイル名として使えない文字が含まれています: {dataName}", nameof(dataName));
            }

            return Path.Combine(_folderPath, dataName + FileExtension);
        }

        /// <summary>
        /// バックアップのファイルのパスを取得する。
        /// </summary>
        /// <param name="dataName">データ名。</param>
        /// <returns>バックアップのファイルのパス。ファイルが存在するとは限らない。</returns>
        /// <exception cref="ArgumentException"><paramref name="dataName"/> が空か、ファイル名に使えない文字を含む場合。</exception>
        public string GetBackupFilePath(string dataName)
        {
            return GetFilePath(dataName) + BackupExtension;
        }

        private SaveDataLoadResult Read(string dataName, string path)
        {
            // File.Exists は権限不足でも false を返すため、「データなし」の判定には使わない
            byte[] encryptedData;
            try
            {
                encryptedData = File.ReadAllBytes(path);
            }
            catch (Exception exception) when (exception is FileNotFoundException || exception is DirectoryNotFoundException)
            {
                return new SaveDataLoadResult(SaveDataLoadStatus.NotFound, null);
            }

            try
            {
                return new SaveDataLoadResult(SaveDataLoadStatus.Success, _encryptor.Decrypt(dataName, encryptedData));
            }
            catch (DataDecryptionException)
            {
                return new SaveDataLoadResult(SaveDataLoadStatus.Corrupted, null);
            }
        }
    }
}
