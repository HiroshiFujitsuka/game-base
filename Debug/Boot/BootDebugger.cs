using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameBase.Debug.Boot
{
    /// <summary>
    /// 確認用シーンの一覧をスクロールビューに表示し、選んだシーンへ遷移するデバッガー。アプリの終了もできる。
    /// </summary>
    public sealed class BootDebugger : MonoBehaviour
    {
        private const float ButtonHeight = 40f;

        // 遷移先のシーン名。Scene Listへの登録も必要
        [SerializeField] private string[] _sceneNames;

        private bool[] _canLoad;
        private Vector2 _scrollPosition;

        private void Awake()
        {
            _canLoad = new bool[_sceneNames.Length];
            for (var i = 0; i < _sceneNames.Length; i++)
            {
                _canLoad[i] = Application.CanStreamedLevelBeLoaded(_sceneNames[i]);
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10f, 10f, 420f, Screen.height - 20f), GUI.skin.box);
            GUILayout.Label("確認するシーンを選んでください");

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            for (var i = 0; i < _sceneNames.Length; i++)
            {
                DrawSceneButton(_sceneNames[i], _canLoad[i]);
            }

            GUILayout.EndScrollView();

            if (GUILayout.Button("アプリを終了", GUILayout.Height(ButtonHeight)))
            {
                Quit();
            }

            GUILayout.EndArea();
        }

        private static void DrawSceneButton(string sceneName, bool canLoad)
        {
            GUI.enabled = canLoad;
            string label = canLoad ? sceneName : $"{sceneName}（Scene List未登録）";
            if (GUILayout.Button(label, GUILayout.Height(ButtonHeight)))
            {
                SceneManager.LoadScene(sceneName);
            }

            GUI.enabled = true;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            // エディタでは Application.Quit が無視されるため、再生を止める
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
