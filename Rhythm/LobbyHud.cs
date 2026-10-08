using UnityEngine;
using UnityEngine.UI;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Rhythm
{
    /// <summary>
    /// Painel pequeno da banda, no mesmo canto do painel do modo Conjurar:
    /// quem entrou, a tecla para iniciar e a espera. Some quando a música começa.
    /// </summary>
    public class LobbyHud
    {
        private const float Width = 520f;
        private const float Height = 110f;
        private const float ScreenMargin = 30f;

        /// <summary>Margem de baixo maior, para não ficar sob o menu de dicas do jogo</summary>
        private const float BottomMargin = 190f;

        private readonly GameObject _root;
        private readonly Text _text;

        public LobbyHud(HudCorner corner)
        {
            _root = new GameObject("Cantigas_LobbyHud");

            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            bool right = corner == HudCorner.BottomRight || corner == HudCorner.TopRight;
            bool top = corner == HudCorner.TopRight || corner == HudCorner.TopLeft;
            var anchor = new Vector2(right ? 1f : 0f, top ? 1f : 0f);

            var panel = new GameObject("Painel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(_root.transform, false);

            var image = panel.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.45f);
            image.raycastTarget = false;

            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = new Vector2(Width, Height);
            rect.anchoredPosition = new Vector2(right ? -ScreenMargin : ScreenMargin, top ? -ScreenMargin : BottomMargin);

            var label = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(panel.transform, false);

            _text = label.GetComponent<Text>();
            _text.font = RhythmHud.LoadFont();
            _text.fontSize = 17;
            _text.alignment = TextAnchor.MiddleCenter;
            _text.color = Color.white;
            _text.raycastTarget = false;
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.verticalOverflow = VerticalWrapMode.Overflow;

            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12f, 8f);
            labelRect.offsetMax = new Vector2(-12f, -8f);
        }

        public void SetText(string text)
        {
            _text.text = text;
        }

        public void Destroy()
        {
            Object.Destroy(_root);
        }
    }
}
