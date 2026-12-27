using BlueSpheres.Core;
using BlueSpheres.Runtime.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace BlueSpheres.Runtime.UI
{
    /// <summary>
    /// Displays live Blue Spheres HUD counters: remaining Blue Spheres, collected Rings,
    /// Score, current Speed percentage (100% -> 150%), and active floor color theme.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private Text blueSpheresText;
        [SerializeField] private Text ringsText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text speedText;
        [SerializeField] private Text themeText;

        public void ConfigureReferences(
            Text blueText,
            Text ringText,
            Text scoreLabel,
            Text speedLabel,
            Text themeLabel)
        {
            blueSpheresText = blueText;
            ringsText = ringText;
            scoreText = scoreLabel;
            speedText = speedLabel;
            themeText = themeLabel;
        }

        public void UpdateHud(
            int remainingBlueSpheres,
            int collectedRings,
            int score,
            float speedMultiplier,
            StageColorTheme theme)
        {
            if (blueSpheresText != null)
            {
                blueSpheresText.text = remainingBlueSpheres.ToString("000");
            }

            if (ringsText != null)
            {
                ringsText.text = collectedRings.ToString("000");
            }

            if (scoreText != null)
            {
                scoreText.text = $"SCORE {score:000000}";
            }

            UpdateSpeed(speedMultiplier);

            if (themeText != null)
            {
                StageThemeColors colors = StageThemePalette.GetColors(theme);
                themeText.text = $"FLOOR: {colors.DisplayName}  [1-4]";
                themeText.color = Color.Lerp(colors.AccentTile, Color.white, 0.35f);
            }
        }

        public void UpdateSpeed(float speedMultiplier)
        {
            if (speedText != null)
            {
                int pct = Mathf.RoundToInt(speedMultiplier * 100f);
                speedText.text = $"SPEED {pct}%";
            }
        }
    }
}
