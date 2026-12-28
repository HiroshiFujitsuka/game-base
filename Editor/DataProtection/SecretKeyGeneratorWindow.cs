using System;
using UnityEditor;
using UnityEngine;

namespace GameBase.Editor.DataProtection
{
    /// <summary>
    /// 秘密鍵を生成し、分割した2つの値をBase64で表示するウィンドウ。
    /// Editor.logに鍵が残らないよう、ログには出力しない。
    /// </summary>
    public sealed class SecretKeyGeneratorWindow : EditorWindow
    {
        // 1つ目をコードへ貼り付けて再コンパイルされても残るよう、NonSerializedを付けない。
        // privateのままなので、ウィンドウのレイアウトとしてファイルに保存されることはない。
        private string _partA = string.Empty;
        private string _partB = string.Empty;

        [MenuItem("Tools/GameBase/秘密鍵の生成")]
        private static void Open()
        {
            var window = GetWindow<SecretKeyGeneratorWindow>(true, "秘密鍵の生成");
            window.minSize = new Vector2(560f, 130f);
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "2つの値をゲーム側の別々の場所に置き、実行時に SecretKey.Combine で合成してください。\n"
                + "鍵を変えると、以前の鍵で暗号化したデータは復号できません。生成した値はこのウィンドウを閉じると失われます。",
                MessageType.Info);

            if (GUILayout.Button("新しい鍵を生成"))
            {
                (byte[] partA, byte[] partB) = SecretKeyGenerator.GenerateParts();
                _partA = Convert.ToBase64String(partA);
                _partB = Convert.ToBase64String(partB);
                GUI.FocusControl(null);
            }

            DrawPart("値A（Base64）", _partA);
            DrawPart("値B（Base64）", _partB);
        }

        private static void DrawPart(string label, string value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(label);
                EditorGUILayout.SelectableLabel(value, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(value)))
                {
                    if (GUILayout.Button("コピー", GUILayout.Width(60f)))
                    {
                        EditorGUIUtility.systemCopyBuffer = value;
                    }
                }
            }
        }
    }
}
