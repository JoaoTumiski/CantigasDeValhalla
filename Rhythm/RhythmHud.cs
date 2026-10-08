using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CantigasDeValhalla.Config;

namespace CantigasDeValhalla.Rhythm
{
    /// <summary>
    /// Painel do modo tocar: pistas com as notas descendo até a linha de acerto.
    /// Fica num canto da tela, sem cobrir o meio. Montado em código (sem arte própria).
    /// </summary>
    public class RhythmHud
    {
        private const float LaneWidth = 72f;
        private const float PanelHeight = 520f;
        private const float HitLineY = 80f;
        private const float NoteHeight = 20f;

        /// <summary>Distância do painel até a borda da tela</summary>
        private const float ScreenMargin = 30f;

        /// <summary>Margem de baixo um pouco maior, para o menu de dicas do jogo cobrir menos</summary>
        private const float BottomMargin = 70f;

        /// <summary>Pixels que uma nota desce por segundo</summary>
        private const float Speed = 380f;

        // Sete cores; com poucas pistas usa as mais espaçadas
        private static readonly Color[] Palette =
        {
            new Color(0.95f, 0.45f, 0.45f),
            new Color(0.95f, 0.70f, 0.35f),
            new Color(0.95f, 0.90f, 0.40f),
            new Color(0.50f, 0.90f, 0.50f),
            new Color(0.40f, 0.85f, 0.90f),
            new Color(0.50f, 0.60f, 0.95f),
            new Color(0.80f, 0.55f, 0.95f)
        };

        private readonly int _lanes;
        private readonly Color[] _laneColors;
        private readonly GameObject _root;
        private readonly RectTransform _panel;
        private readonly Image[] _laneFlash;
        private readonly Color[] _flashColor;
        private readonly float[] _flashAlpha;
        private readonly Dictionary<ChartNote, Image> _noteImages = new();
        private readonly Text _countdown;
        private readonly Text _status;
        private readonly Font _font;

        private int _drawStart;

        public RhythmHud(string title, string[] keyNames, HudCorner corner)
        {
            _lanes = keyNames.Length;
            _laneFlash = new Image[_lanes];
            _flashColor = new Color[_lanes];
            _flashAlpha = new float[_lanes];
            _laneColors = new Color[_lanes];

            for (int i = 0; i < _lanes; i++)
                _laneColors[i] = Palette[Mathf.RoundToInt(i * 6f / (_lanes - 1))];

            float panelWidth = LaneWidth * _lanes;
            _font = LoadFont();

            _root = new GameObject("Cantigas_RhythmHud");
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Painel colado num canto da tela
            bool right = corner == HudCorner.BottomRight || corner == HudCorner.TopRight;
            bool top = corner == HudCorner.TopRight || corner == HudCorner.TopLeft;
            var anchor = new Vector2(right ? 1f : 0f, top ? 1f : 0f);

            Image panelImage = NewImage("Painel", _root.transform, new Color(0f, 0f, 0f, 0.45f));
            _panel = panelImage.rectTransform;
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = anchor;
            _panel.sizeDelta = new Vector2(panelWidth, PanelHeight);
            _panel.anchoredPosition = new Vector2(
                right ? -ScreenMargin : ScreenMargin,
                top ? -ScreenMargin : BottomMargin
            );

            for (int lane = 0; lane < _lanes; lane++)
            {
                float x = LaneWidth * (lane + 0.5f);

                // brilho que acende quando acerta
                Image flash = NewImage("Brilho" + lane, _panel, new Color(1f, 1f, 1f, 0f));
                Place(flash.rectTransform, x, PanelHeight / 2f, LaneWidth - 6f, PanelHeight);
                _laneFlash[lane] = flash;

                // divisória da pista
                Image divider = NewImage("Divisoria" + lane, _panel, new Color(1f, 1f, 1f, 0.18f));
                Place(divider.rectTransform, LaneWidth * lane, PanelHeight / 2f, 2f, PanelHeight);

                // tecla da pista
                Text key = NewText("Tecla" + lane, _panel, KeyLabel(keyNames[lane]), 30, TextAnchor.MiddleCenter);
                key.color = _laneColors[lane];
                Place(key.rectTransform, x, HitLineY - 36f, LaneWidth, 44f);
            }

            Image lastDivider = NewImage("DivisoriaFim", _panel, new Color(1f, 1f, 1f, 0.18f));
            Place(lastDivider.rectTransform, panelWidth, PanelHeight / 2f, 2f, PanelHeight);

            // linha de acerto
            Image hitLine = NewImage("LinhaDeAcerto", _panel, new Color(1f, 1f, 1f, 0.9f));
            Place(hitLine.rectTransform, panelWidth / 2f, HitLineY, panelWidth, 4f);

            // título e dica, no topo do painel
            Text titleText = NewText("Titulo", _panel, title + "\nBackspace: sair", 17, TextAnchor.UpperCenter);
            Place(titleText.rectTransform, panelWidth / 2f, PanelHeight - 24f, panelWidth, 48f);

            // acertos e quanto falta para o bônus, logo abaixo do título
            _status = NewText("Status", _panel, "", 17, TextAnchor.UpperCenter);
            _status.color = new Color(1f, 0.92f, 0.6f);
            Place(_status.rectTransform, panelWidth / 2f, PanelHeight - 74f, panelWidth, 28f);

            // contagem regressiva dentro do painel (não no meio da tela)
            _countdown = NewText("Contagem", _panel, "", 90, TextAnchor.MiddleCenter);
            Place(_countdown.rectTransform, panelWidth / 2f, PanelHeight * 0.6f, panelWidth, 120f);
        }

        /// <summary>Chamado todo quadro: move as notas e atualiza brilho e contagem</summary>
        public void Update(float clock, List<ChartNote> chart, float deltaTime)
        {
            float horizon = (PanelHeight - HitLineY) / Speed;

            // notas já resolvidas e bem para trás não precisam mais ser desenhadas
            while (_drawStart < chart.Count
                   && (chart[_drawStart].Hit || chart[_drawStart].Missed)
                   && chart[_drawStart].Time - clock < -0.6f)
            {
                Forget(chart[_drawStart]);
                _drawStart++;
            }

            for (int i = _drawStart; i < chart.Count; i++)
            {
                ChartNote note = chart[i];
                float secondsAhead = note.Time - clock;

                if (secondsAhead > horizon)
                    break;

                if (note.Hit)
                    continue;

                if (!_noteImages.TryGetValue(note, out Image image))
                {
                    image = NewImage("Nota", _panel, _laneColors[note.Lane]);
                    _noteImages[note] = image;
                }

                float y = HitLineY + secondsAhead * Speed;
                Place(image.rectTransform, LaneWidth * (note.Lane + 0.5f), y, LaneWidth - 14f, NoteHeight);

                // nota perdida fica cinza
                if (note.Missed)
                    image.color = new Color(0.45f, 0.45f, 0.45f, 0.8f);
            }

            for (int lane = 0; lane < _lanes; lane++)
            {
                _flashAlpha[lane] = Mathf.Max(0f, _flashAlpha[lane] - deltaTime * 4f);
                Color c = _flashColor[lane];
                c.a = _flashAlpha[lane] * 0.55f;
                _laneFlash[lane].color = c;
            }

            if (clock < 0f)
                _countdown.text = Mathf.CeilToInt(-clock).ToString();
            else if (clock < 0.8f)
                _countdown.text = "Toca!";
            else
                _countdown.text = "";
        }

        /// <summary>Linha de texto sob o título (acertos, tempo para o bônus, degrau)</summary>
        public void SetStatus(string text)
        {
            _status.text = text;
        }

        /// <summary>Acertou: some a nota e acende a pista</summary>
        public void NoteHit(ChartNote note)
        {
            Forget(note);
            Flash(note.Lane, new Color(0.4f, 1f, 0.5f));
        }

        /// <summary>Apertou a tecla sem ter nota no momento: só um brilho fraco, sem som</summary>
        public void EmptyPress(int lane)
        {
            Flash(lane, new Color(1f, 0.35f, 0.35f), 0.5f);
        }

        public void Destroy()
        {
            Object.Destroy(_root);
        }

        // ---- ajudas ----

        /// <summary>"Semicolon" -> ";" e afins, para caber no quadradinho da tecla</summary>
        internal static string KeyLabel(string keyCodeName)
        {
            if (keyCodeName.StartsWith("Alpha") && keyCodeName.Length == 6)
                return keyCodeName.Substring(5);

            switch (keyCodeName)
            {
                case "Semicolon": return ";";
                case "Comma": return ",";
                case "Period": return ".";
                case "Slash": return "/";
                case "Space": return "_";
                default: return keyCodeName.Length > 3 ? keyCodeName.Substring(0, 3) : keyCodeName;
            }
        }

        private void Flash(int lane, Color color, float strength = 1f)
        {
            _flashColor[lane] = color;
            _flashAlpha[lane] = strength;
        }

        private void Forget(ChartNote note)
        {
            if (_noteImages.TryGetValue(note, out Image image))
            {
                if (image != null)
                    Object.Destroy(image.gameObject);

                _noteImages.Remove(note);
            }
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text NewText(string name, Transform parent, string text, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var label = go.GetComponent<Text>();
            label.font = _font;
            label.text = text;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        /// <summary>Posiciona pelo centro, a partir do canto inferior esquerdo do painel</summary>
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
        }

        internal static Font LoadFont()
        {
            // Unity 6 trocou o nome da fonte embutida; tenta os dois
            Font font = null;

            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (font == null)
            {
                try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            }

            return font != null ? font : Font.CreateDynamicFontFromOSFont("Arial", 24);
        }
    }
}
