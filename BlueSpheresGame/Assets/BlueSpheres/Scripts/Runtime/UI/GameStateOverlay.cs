using System;
using BlueSpheres.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BlueSpheres.Runtime.UI
{
    /// <summary>
    /// Displays the end-of-stage Win ("STAGE CLEAR!") or Lose ("GAME OVER") overlay with restart control.
    /// </summary>
    public sealed class GameStateOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text summaryText;
        [SerializeField] private Button restartButton;

        private Action _onRestart;

        public void ConfigureReferences(GameObject root, Text title, Text summary, Button restartBtn)
        {
            panelRoot = root;
            titleText = title;
            summaryText = summary;
            restartButton = restartBtn;
        }

        public void BindRestartAction(Action onRestart)
        {
            _onRestart = onRestart;
            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(() => _onRestart?.Invoke());
            }
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void Show(GameStatus status, int score, int rings, bool isPerfect)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (titleText != null)
            {
                if (status == GameStatus.Won)
                {
                    titleText.text = isPerfect ? "PERFECT CLEAR!" : "STAGE CLEAR!";
                    titleText.color = new Color(0.25f, 0.95f, 0.45f, 1f);
                }
                else
                {
                    titleText.text = "GAME OVER";
                    titleText.color = new Color(1f, 0.28f, 0.28f, 1f);
                }
            }

            if (summaryText != null)
            {
                summaryText.text = $"SCORE: {score:000000}   |   RINGS: {rings:000}\nPress [R] or click Restart to play again";
            }
        }
    }
}
