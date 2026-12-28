using System;
using System.IO;
using System.Text;
using GameBase.DataProtection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameBase.Debug.DataProtection
{
    /// <summary>
    /// セーブデータの保存、読み込み、バックアップからの復元を画面上のボタンで確認するデバッガー。
    /// </summary>
    public sealed class DataProtectionDebugger : MonoBehaviour
    {
        private const string DataName = "debug";
        private const string BootSceneName = "DebugBoot";

        // 動作確認専用の鍵。ゲーム本番の鍵には使わない。
        private const string PartA = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=";
        private const string PartB = "8PHy8/T19vf4+fr7/P3+/+Dh4uPk5ebn6Onq6+zt7u8=";

        private string _folderPath;
        private SaveDataStorage _storage;
        private int _coin = 500;
        private string _result = "未実行";

        private void Awake()
        {
            _folderPath = Path.Combine(Application.persistentDataPath, "GameBaseDebugDataProtection");
            byte[] secretKey = SecretKey.Combine(Convert.FromBase64String(PartA), Convert.FromBase64String(PartB));
            _storage = new SaveDataStorage(_folderPath, new DataEncryptor(secretKey));
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10f, 10f, 520f, Screen.height - 20f), GUI.skin.box);

            GUILayout.Label($"保存先: {_folderPath}");
            GUILayout.Label($"次に保存する文字列: {CreateText()}");
            GUILayout.Label($"結果: {_result}");

            GUILayout.Space(10f);
            DrawButton("保存（保存するたびにコインが100増える）", Save);
            DrawButton("読み込み", Load);

            GUILayout.Space(10f);
            DrawButton("本体を壊す", () => Corrupt(_storage.GetFilePath(DataName)));
            DrawButton("バックアップを壊す", () => Corrupt(_storage.GetBackupFilePath(DataName)));
            DrawButton("すべて削除", DeleteAll);

            GUILayout.Space(10f);
            DrawButton("ブートシーンに戻る", ReturnToBoot);

            GUILayout.EndArea();
        }

        private void DrawButton(string label, Action action)
        {
            if (!GUILayout.Button(label))
            {
                return;
            }

            try
            {
                action();
            }
            catch (Exception exception)
            {
                // 実機でも原因がわかるよう、画面にも表示する
                _result = exception.ToString();
                UnityEngine.Debug.LogException(exception);
            }
        }

        private string CreateText()
        {
            return $"プレイヤー名:たろう / レベル:10 / コイン:{_coin}";
        }

        private void Save()
        {
            string text = CreateText();
            _storage.Save(DataName, Encoding.UTF8.GetBytes(text));
            _result = $"保存しました: {text}";
            _coin += 100;
        }

        private void Load()
        {
            SaveDataLoadResult result = _storage.Load(DataName);
            _result = result.Data == null
                ? result.Status.ToString()
                : $"{result.Status}: {Encoding.UTF8.GetString(result.Data)}";
        }

        private void Corrupt(string path)
        {
            if (!File.Exists(path))
            {
                _result = $"ファイルがありません: {path}";
                return;
            }

            byte[] bytes = File.ReadAllBytes(path);
            bytes[bytes.Length / 2] ^= 1;
            File.WriteAllBytes(path, bytes);
            _result = $"壊しました: {path}";
        }

        private void DeleteAll()
        {
            if (Directory.Exists(_folderPath))
            {
                Directory.Delete(_folderPath, true);
            }

            _result = "削除しました";
        }

        private void ReturnToBoot()
        {
            if (!Application.CanStreamedLevelBeLoaded(BootSceneName))
            {
                _result = $"{BootSceneName} がScene Listに登録されていません";
                return;
            }

            SceneManager.LoadScene(BootSceneName);
        }
    }
}
