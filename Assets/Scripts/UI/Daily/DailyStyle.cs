using TMPro;
using UnityEngine;

namespace ColorMelt.UI
{
    /// <summary>
    /// Sprites and fonts for the daily windows, which build their UI in code
    /// (Resources/DailyStyle). Everything comes from the flat UI kit in
    /// Assets/Art/UI/Kit, so the daily screens match the rest of the game.
    /// </summary>
    [CreateAssetMenu(menuName = "Color Melt/Daily Style", fileName = "DailyStyle")]
    public class DailyStyle : ScriptableObject
    {
        private const string ResourcePath = "DailyStyle";

        [Header("Fonts")]
        public TMP_FontAsset font;
        [Tooltip("White text with a crisp shadow, for coloured buttons.")]
        public Material buttonText;
        [Tooltip("Dark text, for light cards.")]
        public Material flatText;

        [Header("Panels")]
        public Sprite windowCard;
        public Sprite well;
        public Sprite pill;
        public Sprite ribbon;
        public Sprite ribbonAlt;

        [Header("Buttons")]
        public Sprite buttonGreen;
        public Sprite buttonBlue;
        public Sprite buttonYellow;
        public Sprite buttonOrange;
        public Sprite buttonPurple;
        public Sprite buttonPink;
        public Sprite buttonWhite;
        public Sprite buttonGray;

        [Header("Icons")]
        public Sprite coin;
        public Sprite starOn;
        public Sprite starOff;
        public Sprite iconClose;
        public Sprite iconCheck;
        public Sprite iconDrop;
        public Sprite iconBrush;
        public Sprite iconHint;
        public Sprite iconFlag;
        public Sprite iconHourglass;

        [Header("Colours")]
        public Color ink = new Color32(0x2B, 0x23, 0x50, 0xFF);
        public Color mutedInk = new Color32(0x7A, 0x72, 0x9E, 0xFF);
        public Color dim = new Color(0.07f, 0.05f, 0.16f, 0.72f);
        public Color barBack = new Color32(0xE4, 0xDF, 0xF5, 0xFF);
        public Color barFill = new Color32(0x4C, 0xC9, 0x6B, 0xFF);

        private static DailyStyle _instance;

        public static DailyStyle Instance
        {
            get
            {
                if (_instance == null)
                    _instance = Resources.Load<DailyStyle>(ResourcePath);
                if (_instance == null)
                {
                    Debug.LogError("DailyStyle: Resources/DailyStyle is missing.");
                    _instance = CreateInstance<DailyStyle>();
                }
                return _instance;
            }
        }
    }
}
