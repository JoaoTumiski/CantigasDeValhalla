using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Rhythm;

namespace CantigasDeValhalla.UI
{
    /// <summary>Teclas das notas e do ritmo no menu de áudio, abaixo do volume do mod. Salva só com OK.</summary>
    public class KeySettingsPanel : MonoBehaviour
    {
        private static readonly Color Normal = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color Waiting = new Color(0.86f, 0.55f, 0.18f, 0.95f);

        private const float LabelWidth = 0.38f;

        private const int RowCount = 2;

        // Todas as teclas numa lista só; _row diz de que linha cada uma é (a troca de lugar é só dentro da linha)
        private readonly List<ConfigEntry<KeyCode>> _entries = new();
        private readonly List<int> _row = new();
        private KeyCode[] _keys;
        private int _capturing = -1;
        private int _unblockFrame;

        private readonly List<Image> _keyChips = new();
        private readonly List<TMP_Text> _keyTexts = new();

        /// <summary>Com hasLayout o jogo posiciona as linhas sozinho; senão, elas são posicionadas à mão.</summary>
        public static void Build(Transform panel, bool hasLayout, IList<Transform> rowClones, float spacing)
        {
            var existing = panel.GetComponentInChildren<KeySettingsPanel>(true);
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

            var go = new GameObject("Cantigas_Teclas", typeof(RectTransform));
            var rect = (RectTransform)go.transform;

            if (hasLayout)
            {
                var row = (RectTransform)rowClones[0];
                float height = row.rect.height > 20f ? row.rect.height : 34f;

                rect.SetParent(panel, false);
                rect.sizeDelta = new Vector2(row.sizeDelta.x > 10f ? row.sizeDelta.x : 600f, height * RowCount);

                var element = go.AddComponent<LayoutElement>();
                element.minHeight = height * RowCount;
                element.preferredHeight = height * RowCount;
                element.flexibleWidth = 1f;

                rect.SetSiblingIndex(row.GetSiblingIndex() + 1);
            }
            else
            {
                float rowY = CenterY(panel, rowClones[0]);
                float tolerance = spacing * 0.4f;

                foreach (Transform below in Children(panel))
                {
                    if (CenterY(panel, below) < rowY - tolerance && !rowClones.Contains(below))
                        below.localPosition += Vector3.down * (spacing * RowCount);
                }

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
                rect.sizeDelta = new Vector2(maxX - minX, spacing * RowCount);
                rect.localPosition = new Vector3((minX + maxX) / 2f, rowY - spacing * (RowCount + 1) / 2f, 0f);
            }

            go.AddComponent<KeySettingsPanel>().Create(rect, sample);

            CantigasDeValhallaMod.Verbose(
                $"Opções de teclas do ritmo adicionadas às configurações de áudio ({(hasLayout ? "layout automático" : "posição manual")})");
        }

        private static IEnumerable<Transform> Children(Transform parent)
        {
            for (int i = 0; i < parent.childCount; i++)
                yield return parent.GetChild(i);
        }

        private static float CenterY(Transform panel, Transform t)
        {
            Vector3 world = t is RectTransform rect ? rect.TransformPoint(rect.rect.center) : t.position;
            return panel.InverseTransformPoint(world).y;
        }

        public void Reload()
        {
            CancelCapture();

            for (int i = 0; i < _keys.Length; i++)
                _keys[i] = _entries[i].Value;

            Refresh();
        }

        private void Create(RectTransform root, TMP_Text sample)
        {
            AddRow(root, sample, 0, "Teclas das notas", new[]
            {
                InstrumentConfig.Note1, InstrumentConfig.Note2, InstrumentConfig.Note3, InstrumentConfig.Note4,
                InstrumentConfig.Note5, InstrumentConfig.Note6, InstrumentConfig.Note7
            });
            AddRow(root, sample, 1, "Teclas do ritmo", InstrumentConfig.RhythmKeys);

            _keys = new KeyCode[_entries.Count];
            Reload();
        }

        private void AddRow(
            RectTransform root, TMP_Text sample, int row, string title, ConfigEntry<KeyCode>[] entries)
        {
            var go = new GameObject("Linha" + (row + 1), typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(root, false);
            rect.anchorMin = new Vector2(0f, 1f - (row + 1f) / RowCount);
            rect.anchorMax = new Vector2(1f, 1f - (float)row / RowCount);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            NewText(rect, "Rotulo", title, sample, 0f, LabelWidth, TextAlignmentOptions.MidlineLeft);

            for (int i = 0; i < entries.Length; i++)
            {
                int index = _entries.Count;
                Image chip = NewChip(rect, "Tecla" + (i + 1), sample, i, entries.Length, () => BeginCapture(index), out TMP_Text text);
                _entries.Add(entries[i]);
                _row.Add(row);
                _keyChips.Add(chip);
                _keyTexts.Add(text);
            }
        }

        private void BeginCapture(int index)
        {
            if (_capturing >= 0)
                CancelCapture();

            _capturing = index;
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

                int index = _capturing;

                for (int j = 0; j < _keys.Length; j++)
                {
                    if (j != index && _row[j] == _row[index] && _keys[j] == key)
                        _keys[j] = _keys[index];
                }

                _keys[index] = key;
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
                if (_entries[i].Value != _keys[i])
                    _entries[i].Value = _keys[i];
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
