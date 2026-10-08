using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Rhythm;

namespace CantigasDeValhalla.UI
{
    /// <summary>
    /// Uma linha no menu de opções (aba Som, logo abaixo do volume "Cantigas de Valhalla") com as teclas do modo Conjurar,
    /// uma por pista (Key1 a Key5 do arquivo de configuração). Clicar numa tecla e apertar a nova a troca; se a tecla
    /// já era de outra pista, as duas trocam de lugar. Grava no arquivo de configuração ao apertar OK (Voltar descarta,
    /// como o volume). Montado por AudioSettingsSlider.
    /// </summary>
    public class RhythmSettingsPanel : MonoBehaviour
    {
        private static readonly Color Normal = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color Waiting = new Color(0.86f, 0.55f, 0.18f, 0.95f);

        private const float LabelWidth = 0.38f;

        private KeyCode[] _keys;
        private int _capturing = -1;
        private int _unblockFrame;

        private readonly List<Image> _keyChips = new();
        private readonly List<TMP_Text> _keyTexts = new();

        /// <summary>
        /// Coloca o painel logo abaixo da linha do volume do mod.
        /// </summary>
        /// <param name="panel">painel que contém as linhas de volume</param>
        /// <param name="hasLayout">o jogo posiciona as linhas sozinho (senão cada peça tem posição própria)</param>
        /// <param name="rowClones">as peças da linha do volume do mod (uma, com layout; rótulo, slider e valor, sem)</param>
        /// <param name="spacing">distância entre duas linhas, no painel (sem layout)</param>
        public static void Build(Transform panel, bool hasLayout, IList<Transform> rowClones, float spacing)
        {
            var existing = panel.GetComponentInChildren<RhythmSettingsPanel>(true);
            if (existing != null)
            {
                existing.Reload();
                return;
            }

            TMP_Text sample = null;
            foreach (Transform clone in rowClones)
            {
                sample = clone.GetComponentInChildren<TMP_Text>(true);
                if (sample != null)
                    break;
            }

            var go = new GameObject("Cantigas_TeclasRitmo", typeof(RectTransform));
            var rect = (RectTransform)go.transform;

            if (hasLayout)
            {
                // O layout do jogo empilha as linhas: o painel entra logo depois da linha do volume do mod
                var row = (RectTransform)rowClones[0];
                float height = row.rect.height > 20f ? row.rect.height : 34f;

                rect.SetParent(panel, false);
                rect.sizeDelta = new Vector2(row.sizeDelta.x > 10f ? row.sizeDelta.x : 600f, height);

                var element = go.AddComponent<LayoutElement>();
                element.minHeight = height;
                element.preferredHeight = height;
                element.flexibleWidth = 1f;

                rect.SetSiblingIndex(row.GetSiblingIndex() + 1);
            }
            else
            {
                // Sem layout: abre espaço para uma linha abaixo da linha do volume e posiciona o painel à mão
                float rowY = CenterY(panel, rowClones[0]);
                float tolerance = spacing * 0.4f;

                foreach (Transform below in Children(panel))
                {
                    if (CenterY(panel, below) < rowY - tolerance && !rowClones.Contains(below))
                        below.localPosition += Vector3.down * spacing;
                }

                // Da esquerda da primeira peça da linha até a direita da última
                float minX = float.MaxValue;
                float maxX = float.MinValue;
                var corners = new Vector3[4];

                foreach (Transform clone in rowClones)
                {
                    if (!(clone is RectTransform piece))
                        continue;

                    piece.GetWorldCorners(corners);
                    foreach (Vector3 corner in corners)
                    {
                        float x = panel.InverseTransformPoint(corner).x;
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                    }
                }

                if (minX > maxX)
                    throw new InvalidOperationException("linha do volume sem medidas");

                rect.SetParent(panel, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(maxX - minX, spacing);
                rect.localPosition = new Vector3((minX + maxX) / 2f, rowY - spacing, 0f);
            }

            go.AddComponent<RhythmSettingsPanel>().Create(rect, sample);

            CantigasDeValhallaMod.Verbose(
                $"Opções de teclas do ritmo adicionadas às configurações de áudio ({(hasLayout ? "layout automático" : "posição manual")})");
        }

        private static IEnumerable<Transform> Children(Transform parent)
        {
            for (int i = 0; i < parent.childCount; i++)
                yield return parent.GetChild(i);
        }

        /// <summary>Altura do centro do elemento, em coordenadas do painel (resiste a escala do canvas)</summary>
        private static float CenterY(Transform panel, Transform t)
        {
            Vector3 world = t is RectTransform rect ? rect.TransformPoint(rect.rect.center) : t.position;
            return panel.InverseTransformPoint(world).y;
        }

        /// <summary>O Initialize das opções rodou de novo na mesma tela: volta aos valores gravados</summary>
        public void Reload()
        {
            CancelCapture();

            for (int i = 0; i < _keys.Length; i++)
                _keys[i] = InstrumentConfig.RhythmKeys[i].Value;

            Refresh();
        }

        private void Create(RectTransform root, TMP_Text sample)
        {
            _keys = new KeyCode[InstrumentConfig.RhythmKeys.Length];
            for (int i = 0; i < _keys.Length; i++)
                _keys[i] = InstrumentConfig.RhythmKeys[i].Value;

            NewText(root, "Rotulo", "Teclas do ritmo", sample, 0f, LabelWidth, TextAlignmentOptions.MidlineLeft);

            for (int i = 0; i < _keys.Length; i++)
            {
                int lane = i;
                Image chip = NewChip(root, "Tecla" + (i + 1), sample, i, _keys.Length, () => BeginCapture(lane), out TMP_Text text);
                _keyChips.Add(chip);
                _keyTexts.Add(text);
            }

            Refresh();
        }

        // ---- escolha e captura de teclas ----

        private void BeginCapture(int lane)
        {
            if (_capturing >= 0)
                CancelCapture();

            _capturing = lane;
            _unblockFrame = 0;

            // Enquanto espera a tecla, o Esc cancela só a captura (não fecha as opções)
            Settings.instance?.BlockNavigation(true);
            Refresh();
        }

        private void CancelCapture()
        {
            if (_capturing < 0)
                return;

            _capturing = -1;

            // Solta o bloqueio uns quadros depois, para o Esc que cancelou não fechar as opções também
            _unblockFrame = Time.frameCount + 2;
            Refresh();
        }

        private void Update()
        {
            if (_unblockFrame > 0 && Time.frameCount >= _unblockFrame)
            {
                _unblockFrame = 0;
                Settings.instance?.BlockNavigation(false);
            }

            if (_capturing < 0 || !UnityEngine.Input.anyKeyDown)
                return;

            foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
            {
                // Só teclado: mouse e controle começam em Mouse0
                if (key == KeyCode.None || key >= KeyCode.Mouse0 || !UnityEngine.Input.GetKeyDown(key))
                    continue;

                if (key == KeyCode.Escape)
                {
                    CancelCapture();
                    return;
                }

                if (!IsAllowed(key))
                    continue;

                int lane = _capturing;

                // A tecla já era de outra pista: as duas trocam
                for (int j = 0; j < _keys.Length; j++)
                {
                    if (j != lane && _keys[j] == key)
                        _keys[j] = _keys[lane];
                }

                _keys[lane] = key;
                CancelCapture();
                return;
            }
        }

        /// <summary>Fora do jogo: Backspace para as músicas, Enter e Tab são do jogo, e as teclas de modificação atrapalham</summary>
        private static bool IsAllowed(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Backspace:
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                case KeyCode.Tab:
                case KeyCode.Delete:
                case KeyCode.LeftShift:
                case KeyCode.RightShift:
                case KeyCode.LeftControl:
                case KeyCode.RightControl:
                case KeyCode.LeftAlt:
                case KeyCode.RightAlt:
                case KeyCode.LeftCommand:
                case KeyCode.RightCommand:
                case KeyCode.LeftWindows:
                case KeyCode.RightWindows:
                case KeyCode.CapsLock:
                    return false;
                default:
                    return true;
            }
        }

        private void OnDestroy()
        {
            if (_capturing >= 0 || _unblockFrame > 0)
                Settings.instance?.BlockNavigation(false);
        }

        public void Save()
        {
            for (int i = 0; i < _keys.Length; i++)
            {
                if (InstrumentConfig.RhythmKeys[i].Value != _keys[i])
                    InstrumentConfig.RhythmKeys[i].Value = _keys[i];
            }
        }

        private void Refresh()
        {
            for (int i = 0; i < _keyChips.Count; i++)
            {
                bool waiting = _capturing == i;
                _keyChips[i].color = waiting ? Waiting : Normal;
                _keyTexts[i].text = waiting ? "..." : RhythmHud.KeyLabel(_keys[i].ToString());
            }
        }

        // ---- peças de interface ----

        private static TMP_Text NewText(
            RectTransform parent, string name, string text, TMP_Text sample, float xMin, float xMax, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(xMin, 0f);
            rect.anchorMax = new Vector2(xMax, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var label = go.AddComponent<TextMeshProUGUI>();
            if (sample != null)
            {
                label.font = sample.font;
                label.fontSharedMaterial = sample.fontSharedMaterial;
                label.fontSize = sample.fontSize > 0f ? sample.fontSize : 20f;
                label.color = sample.color;
            }
            else
            {
                label.fontSize = 20f;
            }

            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = align;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        /// <summary>Quadradinho clicável numa grade de colunas iguais, ocupando o espaço à direita do rótulo</summary>
        private static Image NewChip(
            RectTransform row, string name, TMP_Text sample, int column, int columns, UnityEngine.Events.UnityAction onClick,
            out TMP_Text label)
        {
            float slot = (1f - LabelWidth - 0.02f) / columns;
            float xMin = LabelWidth + 0.02f + slot * column;

            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(row, false);
            rect.anchorMin = new Vector2(xMin + 0.004f, 0.08f);
            rect.anchorMax = new Vector2(xMin + slot - 0.004f, 0.92f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.AddComponent<Image>();
            image.color = Normal;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(onClick);

            label = NewText(rect, "Texto", "", sample, 0f, 1f, TextAlignmentOptions.Center);
            return image;
        }
    }
}
