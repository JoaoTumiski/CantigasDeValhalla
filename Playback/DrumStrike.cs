using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;

namespace CantigasDeValhalla.Playback
{
    /// <summary>
    /// Gesto de batucar a cada nota do tambor. Usa a animação de defesa da postura DualAxes (viu-se no jogo que ela
    /// parece uma batida): a cada nota o mod liga o parâmetro de defesa do animador e acelera o animador, e desliga
    /// logo depois. Não bloqueia nada de verdade (o bloqueio que protege de dano é outro controle, o do jogo).
    ///
    /// Roda só para o jogador local, em qualquer modo (tocar livre, ouvir, Conjurar, banda). Os outros jogadores veem
    /// o gesto porque o jogo já sincroniza o parâmetro de defesa e a velocidade do animador de cada personagem.
    ///
    /// Duração e velocidade ficam em InstrumentConfig (DrumStrikeSeconds e DrumStrikeSpeed).
    /// </summary>
    public static class DrumStrike
    {
        private static readonly FieldInfo ZanimField = AccessTools.Field(typeof(Character), "m_zanim");

        private static Coroutine _routine;
        private static float _holdUntil;
        private static bool _retrigger;

        /// <summary>Chamado a cada nota tocada pelo jogador local</summary>
        public static void OnNote(Player player, string voice)
        {
            if (voice != "Drum" || player == null || player != Player.m_localPlayer)
                return;

            if (!IsDrumHeldWithStrikePose(player))
                return;

            // Se o jogador está bloqueando de verdade, o jogo já mostra a defesa: não mexe
            if (player.IsBlocking())
                return;

            var zanim = ZanimField.GetValue(player) as ZSyncAnimation;
            if (zanim == null)
                return;

            _holdUntil = Time.time + Mathf.Max(0.03f, InstrumentConfig.DrumStrikeSeconds.Value);

            if (_routine != null)
            {
                // Nota seguida de outra: reinicia o gesto (desliga um quadro e liga de novo) para ele não ficar parado
                _retrigger = true;
                return;
            }

            _routine = CantigasDeValhallaMod.Instance.StartCoroutine(Run(player, zanim));
        }

        private static bool IsDrumHeldWithStrikePose(Player player)
        {
            if (InstrumentRegistry.GetHeldInstrumentId(player) != "Drum")
                return false;

            return string.Equals(InstrumentConfig.ModelHold("Drum")?.Value, "DualAxes", StringComparison.OrdinalIgnoreCase);
        }

        private static readonly FieldInfo AnimatorField = AccessTools.Field(typeof(Character), "m_animator");

        // Em que camada e em que estado do animador o gesto de defesa roda (descoberto na primeira vez e guardado)
        private static int _layer = -1;
        private static int _state;

        private static IEnumerator Run(Player player, ZSyncAnimation zanim)
        {
            var animator = AnimatorField.GetValue(player) as Animator;
            int[] before = animator != null && _layer < 0 ? Snapshot(animator) : null;

            zanim.SetSpeed(Mathf.Max(0.5f, InstrumentConfig.DrumStrikeSpeed.Value));
            zanim.SetBool("blocking", true);

            // Já sabemos qual é o estado do gesto: começa do primeiro quadro, sem esperar a transição
            Restart(animator);

            int frames = 0;

            while (player != null && Time.time < _holdUntil && IsDrumHeldWithStrikePose(player))
            {
                if (_retrigger)
                {
                    _retrigger = false;

                    if (!Restart(animator))
                    {
                        // Ainda não achamos o estado: reserva, desliga um quadro e liga de novo
                        zanim.SetBool("blocking", false);
                        yield return null;
                        zanim.SetBool("blocking", true);
                    }
                }

                // Descobre o estado do gesto: a camada onde o animador mudou de estado depois de ligar a defesa
                if (before != null && _layer < 0 && ++frames >= 2)
                    Discover(animator, before);

                yield return null;
            }

            // Sempre devolve o animador ao normal, senão o personagem anda e fica em câmera rápida
            zanim.SetBool("blocking", false);
            zanim.SetSpeed(1f);

            _retrigger = false;
            _routine = null;
        }

        /// <summary>Volta o gesto ao primeiro quadro, mesmo que o anterior não tenha terminado. Só vale para quem toca.</summary>
        private static bool Restart(Animator animator)
        {
            if (animator == null || _layer < 0)
                return false;

            animator.Play(_state, _layer, 0f);
            return true;
        }

        private static int[] Snapshot(Animator animator)
        {
            var hashes = new int[animator.layerCount];
            for (int i = 0; i < hashes.Length; i++)
                hashes[i] = CurrentState(animator, i).shortNameHash;

            return hashes;
        }

        private static AnimatorStateInfo CurrentState(Animator animator, int layer) =>
            animator.IsInTransition(layer) ? animator.GetNextAnimatorStateInfo(layer) : animator.GetCurrentAnimatorStateInfo(layer);

        private static void Discover(Animator animator, int[] before)
        {
            for (int i = 0; i < before.Length && i < animator.layerCount; i++)
            {
                if (animator.GetLayerWeight(i) <= 0f)
                    continue;

                AnimatorStateInfo info = CurrentState(animator, i);
                if (info.shortNameHash == before[i])
                    continue;

                _layer = i;
                _state = info.shortNameHash;

                string clip = "?";
                var clips = animator.GetCurrentAnimatorClipInfo(i);
                if (clips.Length > 0 && clips[0].clip != null)
                    clip = clips[0].clip.name;

                CantigasDeValhallaMod.Verbose($"Gesto do tambor: camada {i}, clipe \"{clip}\" (estado {_state})");
                return;
            }
        }
    }
}
