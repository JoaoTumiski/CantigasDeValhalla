using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CantigasDeValhalla.Config;
using ValheimAudioSettings = Valheim.SettingsGui.AudioSettings;

namespace CantigasDeValhalla.UI
{
    /// <summary>
    /// Acrescenta um slider de volume do mod nas configurações de áudio do jogo,
    /// logo abaixo dos volumes do próprio jogo, copiando o visual deles.
    /// </summary>
    public static class AudioSettingsSlider
    {
        /// <summary>Nome mostrado no menu de opções, ao lado do slider de volume do mod</summary>
        public const string Label = "Cantigas de Valhalla";

        private static Slider _slider;
        private static TMP_Text _valueText;

        public static void Build(ValheimAudioSettings audio)
        {
            // Já existe um slider nosso nesta aba: só atualiza o valor
            if (_slider != null && _slider.GetComponentInParent<ValheimAudioSettings>() == audio)
            {
                SetSlider(InstrumentConfig.MasterVolume.Value);
                audio.GetComponentInChildren<RhythmSettingsPanel>(true)?.Reload();
                return;
            }

            var master = Field<Slider>(audio, "m_volumeSlider");
            var sfx = Field<Slider>(audio, "m_sfxVolumeSlider");
            var music = Field<Slider>(audio, "m_musicVolumeSlider");
            var musicText = Field<TMP_Text>(audio, "m_musicVolumeText");

            if (master == null || sfx == null || music == null || musicText == null)
                throw new InvalidOperationException("sliders de áudio não encontrados");

            // P = painel que contém as três linhas de volume
            Transform panel = CommonAncestor(CommonAncestor(master.transform, sfx.transform), music.transform);
            var layout = panel.GetComponent<LayoutGroup>();

            Transform masterRow = ChildOf(panel, master.transform);
            Transform sfxRow = ChildOf(panel, sfx.transform);
            Transform musicRow = ChildOf(panel, music.transform);

            var rowYs = new[] { masterRow, sfxRow, musicRow }.Select(r => CenterY(panel, r)).ToList();
            float lowestY = rowYs.Min();
            float spacing = (rowYs.Max() - lowestY) / 2f;
            Transform lowestRow = new[] { masterRow, sfxRow, musicRow }[rowYs.IndexOf(lowestY)];
            float tolerance = spacing * 0.4f;

            List<Transform> group;

            if (layout != null)
            {
                // Layout automático: o jogo posiciona as linhas sozinho (e só calcula isso depois).
                // Basta duplicar a linha do volume de música e colocar o clone logo abaixo dela.
                group = new List<Transform> { musicRow };
            }
            else
            {
                if (spacing < 0.01f)
                    throw new InvalidOperationException("espaçamento entre linhas inválido");

                // Tudo que está na mesma linha que a linha mais baixa (rótulo, slider, texto do valor)
                group = Children(panel)
                    .Where(c => Math.Abs(CenterY(panel, c) - CenterY(panel, lowestRow)) <= tolerance)
                    .ToList();
            }

            // Com layout automático o próprio jogo reposiciona; senão, abre espaço e posiciona à mão
            if (layout == null)
            {
                foreach (Transform below in Children(panel)
                             .Where(c => CenterY(panel, c) < lowestY - tolerance && !group.Contains(c)))
                {
                    below.localPosition += Vector3.down * spacing;
                }
            }

            var clones = new List<(Transform source, Transform clone)>();
            foreach (Transform source in group)
            {
                var clone = UnityEngine.Object.Instantiate(source.gameObject, panel).transform;
                clone.name = source.name + "_Instrumentos";

                if (layout == null)
                    clone.localPosition = source.localPosition + Vector3.down * spacing;
                else
                    clone.SetSiblingIndex(source.GetSiblingIndex() + 1);

                clones.Add((source, clone));
            }

            // Acha, dentro dos clones, o slider e o texto do valor equivalentes aos de música
            Slider newSlider = null;
            TMP_Text newValue = null;

            foreach (var (source, clone) in clones)
            {
                if (music.transform == source || music.transform.IsChildOf(source))
                    newSlider = Mirror(source, clone, music.transform)?.GetComponent<Slider>();

                if (musicText.transform == source || musicText.transform.IsChildOf(source))
                    newValue = Mirror(source, clone, musicText.transform)?.GetComponent<TMP_Text>();
            }

            if (newSlider == null || newValue == null)
                throw new InvalidOperationException("não achei o slider/texto no clone");

            // O outro texto da linha é o rótulo
            foreach (var (_, clone) in clones)
            {
                foreach (TMP_Text text in clone.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text != newValue)
                        text.text = Label;
                }
            }

            // Solta os ouvintes copiados (o jogo atualizaria os volumes dele) e liga os nossos
            newSlider.onValueChanged = new Slider.SliderEvent();
            newSlider.minValue = 0f;
            newSlider.maxValue = 1f;
            newSlider.wholeNumbers = false;

            _slider = newSlider;
            _valueText = newValue;

            SetSlider(InstrumentConfig.MasterVolume.Value);

            newSlider.onValueChanged.AddListener(value =>
            {
                InstrumentConfig.LiveMasterVolume = value;
                UpdateText(value);
            });

            CantigasDeValhallaMod.Verbose($"Slider de volume \"{Label}\" adicionado às configurações de áudio");

            // Logo abaixo do volume do mod: as teclas do ritmo. Se falhar, o slider continua valendo
            try
            {
                RhythmSettingsPanel.Build(panel, layout != null, clones.Select(c => c.clone).ToList(), spacing);
            }
            catch (Exception e)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Opções de teclas não adicionadas ao menu: {e}");
            }
        }

        /// <summary>Botão Aplicar das configurações: grava o valor</summary>
        public static void Save()
        {
            if (_slider == null)
                return;

            InstrumentConfig.MasterVolume.Value = _slider.value;
            InstrumentConfig.LiveMasterVolume = _slider.value;
        }

        /// <summary>Voltar sem aplicar: restaura o valor salvo</summary>
        public static void Revert()
        {
            if (_slider == null)
                return;

            SetSlider(InstrumentConfig.MasterVolume.Value);
        }

        private static void SetSlider(float value)
        {
            _slider.SetValueWithoutNotify(value);
            InstrumentConfig.LiveMasterVolume = value;
            UpdateText(value);
        }

        private static void UpdateText(float value)
        {
            if (_valueText != null)
                _valueText.text = Mathf.Round(value * 100f) + "%";
        }

        // ---- ajudas de hierarquia ----

        private static T Field<T>(object target, string name) where T : class
        {
            return Traverse.Create(target).Field(name).GetValue<T>();
        }

        private static IEnumerable<Transform> Children(Transform parent)
        {
            for (int i = 0; i < parent.childCount; i++)
                yield return parent.GetChild(i);
        }

        private static Transform CommonAncestor(Transform a, Transform b)
        {
            var ancestors = new HashSet<Transform>();
            for (Transform t = a; t != null; t = t.parent)
                ancestors.Add(t);

            for (Transform t = b; t != null; t = t.parent)
            {
                if (ancestors.Contains(t))
                    return t;
            }

            throw new InvalidOperationException("sem ancestral comum");
        }

        /// <summary>O filho direto de parent que contém target (ou é o próprio target)</summary>
        private static Transform ChildOf(Transform parent, Transform target)
        {
            Transform t = target;
            while (t.parent != parent)
            {
                if (t.parent == null)
                    throw new InvalidOperationException("elemento fora do painel");
                t = t.parent;
            }
            return t;
        }

        /// <summary>Altura do centro do elemento, em coordenadas do painel (resiste a escala do canvas)</summary>
        private static float CenterY(Transform panel, Transform t)
        {
            Vector3 world = t is RectTransform rect
                ? rect.TransformPoint(rect.rect.center)
                : t.position;

            return panel.InverseTransformPoint(world).y;
        }

        /// <summary>Caminho do alvo dentro de source (índices de filhos), refeito no clone</summary>
        private static Transform Mirror(Transform source, Transform clone, Transform target)
        {
            var path = new Stack<int>();
            for (Transform t = target; t != source; t = t.parent)
                path.Push(t.GetSiblingIndex());

            Transform result = clone;
            while (path.Count > 0)
                result = result.GetChild(path.Pop());

            return result;
        }
    }

    [HarmonyPatch(typeof(ValheimAudioSettings), nameof(ValheimAudioSettings.Initialize))]
    public static class AudioSettingsInitializePatch
    {
        private static void Postfix(ValheimAudioSettings __instance)
        {
            try
            {
                AudioSettingsSlider.Build(__instance);
            }
            catch (Exception e)
            {
                // Nunca quebra o menu do jogo por causa do slider do mod
                CantigasDeValhallaMod.Log.LogWarning($"Slider de volume não adicionado: {e.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(ValheimAudioSettings), nameof(ValheimAudioSettings.OnOkAsync))]
    public static class AudioSettingsOkPatch
    {
        private static void Postfix(ValheimAudioSettings __instance)
        {
            AudioSettingsSlider.Save();

            try
            {
                __instance.GetComponentInChildren<RhythmSettingsPanel>(true)?.Save();
            }
            catch (Exception e)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Não consegui salvar as teclas do ritmo: {e.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(ValheimAudioSettings), nameof(ValheimAudioSettings.OnBack))]
    public static class AudioSettingsBackPatch
    {
        private static void Postfix() => AudioSettingsSlider.Revert();
    }
}
