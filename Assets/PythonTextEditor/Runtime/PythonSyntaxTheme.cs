using TMPro;
using UnityEngine;

namespace PythonGames.TextEditor
{
    [CreateAssetMenu(menuName = "Python Editor/Syntax Theme", fileName = "PythonSyntaxTheme")]
    public class PythonSyntaxTheme : ScriptableObject
    {
        [Header("Typography")]
        [SerializeField] private TMP_FontAsset fontAsset;
        [SerializeField, Min(8f)] private float fontSize = 22f;
        [SerializeField] private float lineSpacing = 0f;

        [Header("Layout")]
        [SerializeField] private Vector2 viewportPadding = new Vector2(12f, 12f);

        [Header("Colors")]
        [SerializeField] private Color backgroundColor = new Color(0.07f, 0.07f, 0.08f, 0.95f);
        [SerializeField] private Color defaultColor = new Color(0.85f, 0.88f, 0.93f, 1f);
        [SerializeField] private Color keywordColor = new Color(0.95f, 0.76f, 0.36f, 1f);
        [SerializeField] private Color builtinColor = new Color(0.48f, 0.77f, 0.96f, 1f);
        [SerializeField] private Color stringColor = new Color(0.56f, 0.89f, 0.54f, 1f);
        [SerializeField] private Color commentColor = new Color(0.4f, 0.51f, 0.6f, 1f);
        [SerializeField] private Color numberColor = new Color(0.9f, 0.5f, 0.75f, 1f);
        [SerializeField] private Color caretColor = new Color(1f, 1f, 1f, 0.92f);
        [SerializeField] private Color selectionColor = new Color(0.3f, 0.55f, 0.95f, 0.35f);

        [Header("Behavior")]
        [SerializeField, Range(2, 8)] private int spacesPerTab = 4;

        public TMP_FontAsset FontAsset => fontAsset;
        public float FontSize => fontSize;
        public float LineSpacing => lineSpacing;
        public Vector2 ViewportPadding => viewportPadding;
        public Color BackgroundColor => backgroundColor;
        public Color DefaultColor => defaultColor;
        public Color KeywordColor => keywordColor;
        public Color BuiltinColor => builtinColor;
        public Color StringColor => stringColor;
        public Color CommentColor => commentColor;
        public Color NumberColor => numberColor;
        public Color CaretColor => caretColor;
        public Color SelectionColor => selectionColor;
        public string TabString => new string(' ', Mathf.Max(1, spacesPerTab));

        public static PythonSyntaxTheme CreateRuntimeFallback()
        {
            var theme = CreateInstance<PythonSyntaxTheme>();
            return theme;
        }
    }
}

