using GameBase.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;

namespace GameBase.Debug.Localization
{
    /// <summary>
    /// Smart Stringの変数を差し替えて、日本語と英語の表示を確認するデバッガー。
    /// <see cref="LocalizeStringEvent"/> と同じオブジェクトに配置する。
    /// </summary>
    // LocalizeStringEvent が有効になる前に変数を登録するため、先に実行する
    [DefaultExecutionOrder(-100)]
    public sealed class LocalizationDebugger : MonoBehaviour
    {
        [SerializeField] private LocalizeStringEvent _message;
        [SerializeField] private LocalizedString[] _items;

        private int _from;
        private int _to = 1;
        private string _text = string.Empty;

        private void Awake()
        {
            _message.OnUpdateString.AddListener(OnMessageUpdated);
            SetItems();
        }

        private void OnDestroy()
        {
            _message.OnUpdateString.RemoveListener(OnMessageUpdated);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10f, 10f, 420f, Screen.height - 20f), GUI.skin.box);

            GUILayout.Label("表示中の文章");
            GUILayout.Label(_text);

            GUILayout.Space(10f);
            if (GUILayout.Button("次の装備に変更"))
            {
                ChangeToNextItem();
                _message.RefreshString();
            }

            if (GUILayout.Button("次の装備を登録（表示は更新しない）"))
            {
                ChangeToNextItem();
            }

            if (GUILayout.Button("RefreshString"))
            {
                _message.RefreshString();
            }

            GUILayout.Space(10f);
            if (GUILayout.Button("日本語"))
            {
                SelectLocale("ja");
            }

            if (GUILayout.Button("English"))
            {
                SelectLocale("en");
            }

            GUILayout.EndArea();
        }

        private void ChangeToNextItem()
        {
            _from = _to;
            _to = (_to + 1) % _items.Length;
            SetItems();
        }

        private void SetItems()
        {
            _message
                .SetVariable("from", _items[_from])
                .SetVariable("to", _items[_to]);
        }

        private void OnMessageUpdated(string text)
        {
            _text = text;
        }

        private static void SelectLocale(string code)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
        }
    }
}
