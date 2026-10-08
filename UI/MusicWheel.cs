using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Valheim.UI;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;
using CantigasDeValhalla.Midi;
using CantigasDeValhalla.Rhythm;

namespace CantigasDeValhalla.UI
{
    /// <summary>
    /// Roda de músicas: abre no lugar da roda de emotes quando o jogador
    /// segura a tecla de emote com um instrumento na mão.
    /// </summary>
    public class MusicWheelConfig : IRadialConfig
    {
        public static readonly MusicWheelConfig Instance = new();

        private static readonly MethodInfo NameSetter =
            typeof(RadialMenuElement).GetProperty("Name").GetSetMethod(true);

        public string LocalizedName => "Músicas";

        public Sprite Sprite => null;

        public void InitRadialConfig(RadialBase radial)
        {
            Player player = Player.m_localPlayer;
            var item = player != null ? player.GetCurrentWeapon() : null;
            Sprite icon = item != null ? item.GetIcon() : null;

            string heldId = InstrumentRegistry.GetHeldInstrumentId(player);

            // O modo Conjurar não existe no Conjurador de Canto (seriam teclas demais)
            bool canPlayMode = heldId != null && heldId != InstrumentRegistry.ConjurerId;
            bool playMode = PlayMode && canPlayMode;

            var elements = new List<RadialMenuElement>();

            // Alterna entre ouvir a música e tocar você mesmo; a roda não fecha e se atualiza
            if (canPlayMode)
            {
                elements.Add(CreateElement(
                    playMode ? "Modo Conjurar" : "Modo Ouvir",
                    playMode ? WheelIcons.Conjure : WheelIcons.Listen,
                    () =>
                    {
                        PlayMode = !PlayMode;
                        return true;
                    },
                    closeOnInteract: false
                ));
            }

            if (SongPlayer.IsPlaying || RhythmGame.IsActive || Bard.Lobby.IsActive)
            {
                elements.Add(CreateElement("Parar", WheelIcons.Stop, () =>
                {
                    SongPlayer.Stop();
                    RhythmGame.Stop();
                    Bard.Lobby.Leave();
                    return true;
                }));
            }

            // Banda: com ele ligado, escolher uma música abre uma banda em vez de tocar sozinho
            if (playMode && !Bard.Lobby.IsActive && !RhythmGame.IsActive)
            {
                elements.Add(CreateElement(
                    LobbyMode ? "Banda: ligado" : "Banda: desligado",
                    WheelIcons.Band,
                    () =>
                    {
                        LobbyMode = !LobbyMode;
                        return true;
                    },
                    closeOnInteract: false
                ));

                // Saguões abertos por outros jogadores a até 20 m
                foreach (Bard.Lobby.Info lobby in Bard.Lobby.Nearby())
                {
                    Bard.Lobby.Info joinable = lobby;
                    float joinWait = Bard.BardBonuses.CooldownRemaining(player, joinable.Song);
                    string label = $"Juntar-se: {joinable.Song} ({joinable.HostName}, {joinable.MemberCount} na banda)";

                    if (joinWait > 0f)
                    {
                        elements.Add(CreateElement(
                            $"{label} (espera {Bard.BardBalance.FormatTime(joinWait)})",
                            WheelIcons.Clock,
                            () => true,
                            closeOnInteract: false
                        ));
                        continue;
                    }

                    // Só dá para entrar se o instrumento da mão tiver parte nessa música
                    MidiSong joinSong = FindSong(joinable.Song);
                    if (joinSong == null
                        || RhythmChartBuilder.Build(joinSong, heldId, Bard.BardBalance.LaneCount(player)).Count < MinNotesToPlay)
                        continue;

                    elements.Add(CreateElement(
                        label,
                        WheelIcons.Join,
                        () => Bard.Lobby.Join(Player.m_localPlayer, heldId, joinable)
                    ));
                }
            }

            // Modo Ouvir: quem toca uma música do mod a até 7 m, e em que o meu instrumento tem parte,
            // aparece como "Juntar-se"; ao clicar, entra na música no ponto em que ela está
            if (!playMode && heldId != null && !RhythmGame.IsActive)
            {
                foreach (Midi.ListenTogether.Info nearby in Midi.ListenTogether.Nearby())
                {
                    if (Midi.ListenTogether.SongFor(nearby, heldId) == null)
                        continue;

                    Midi.ListenTogether.Info target = nearby;

                    elements.Add(CreateElement(
                        $"Juntar-se: {target.Song} ({target.Player.GetPlayerName()})",
                        WheelIcons.Join,
                        () => Midi.ListenTogether.Join(Player.m_localPlayer, heldId, target)
                    ));
                }
            }

            // Só as músicas que o instrumento da mão pode tocar (a orquestra toca todas)
            string[] voices = InstrumentRegistry.Voices(heldId);

            foreach (var entry in SongLibrary.List())
            {
                if (entry.Instrument != null && !voices.Contains(entry.Instrument))
                    continue;

                // O modo Conjurar usa só as músicas do mod
                if (playMode && !entry.IsBuiltIn)
                    continue;

                // O tambor só toca músicas que tenham percussão
                if (entry.Instrument == null && voices.Length == 1 && voices[0] == "Drum")
                {
                    MidiSong candidate = SongLibrary.Load(entry);
                    if (candidate == null || !candidate.HasPercussion)
                        continue;
                }

                SongLibrary.SongEntry song = entry;

                if (playMode)
                {
                    // Só entra se o instrumento tiver parte nessa música
                    MidiSong loaded = SongLibrary.Load(song);
                    if (loaded == null
                        || RhythmChartBuilder.Build(loaded, heldId, Bard.BardBalance.LaneCount(player)).Count < MinNotesToPlay)
                        continue;
                }

                // No modo Conjurar, uma música em espera não pode ser iniciada: o relógio no lugar do ícone
                // e o tempo no nome avisam, e clicar não faz nada (a roda continua aberta)
                float wait = playMode ? Bard.BardBonuses.CooldownRemaining(player, song.Name) : 0f;

                if (wait > 0f)
                {
                    elements.Add(CreateElement(
                        $"{song.Name} (espera {Bard.BardBalance.FormatTime(wait)})",
                        WheelIcons.Clock,
                        () => true,
                        closeOnInteract: false
                    ));
                    continue;
                }

                elements.Add(CreateElement(
                    song.Name,
                    icon,
                    () => PlaySong(song)
                ));
            }

            if (elements.Count == 0)
            {
                elements.Add(CreateElement(
                    "Sem músicas (.mid)", null, () => false
                ));
            }

            radial.ConstructRadial(elements);
        }

        /// <summary>Ouvir (a música toca sozinha) ou Conjurar (o jogador aperta as teclas)</summary>
        private static bool PlayMode;

        /// <summary>No modo Conjurar: escolher a música abre uma banda para tocar em grupo</summary>
        private static bool LobbyMode;

        private const int MinNotesToPlay = 4;

        private static MidiSong FindSong(string name)
        {
            foreach (var entry in SongLibrary.List())
            {
                if (entry.Name == name)
                    return SongLibrary.Load(entry);
            }

            return null;
        }

        private static bool PlaySong(SongLibrary.SongEntry entry)
        {
            Player player = Player.m_localPlayer;
            string instrumentId = InstrumentRegistry.GetHeldInstrumentId(player);
            if (instrumentId == null)
                return false;

            MidiSong song = SongLibrary.Load(entry);
            if (song == null || song.Notes.Count == 0)
            {
                player.Message(MessageHud.MessageType.TopLeft, "Não foi possível tocar essa música");
                return false;
            }

            if (PlayMode && instrumentId != InstrumentRegistry.ConjurerId)
            {
                // Música em espera não inicia o modo Conjurar (a roda já a mostra como indisponível)
                if (Bard.BardBonuses.CooldownRemaining(player, song.Name) > 0f)
                    return false;

                if (LobbyMode)
                    return Bard.Lobby.Open(player, instrumentId, song);

                RhythmGame.Start(player, instrumentId, song);
                return true;
            }

            RhythmGame.Stop();
            SongPlayer.Play(player, instrumentId, song);
            player.Message(MessageHud.MessageType.TopLeft, "Tocando: " + song.Name);
            return true;
        }

        /// <summary>
        /// Reaproveita o prefab de elemento da roda de emotes do jogo
        /// e troca nome, ícone e ação.
        /// </summary>
        private static RadialMenuElement CreateElement(
            string name,
            Sprite icon,
            Func<bool> interact,
            bool closeOnInteract = true)
        {
            EmoteElement element = UnityEngine.Object.Instantiate(RadialData.SO.EmoteElement);

            element.Init(new EmoteDataMapping { Emote = Emotes.Count });
            NameSetter.Invoke(element, new object[] { name });

            element.Interact = interact;
            element.CloseOnInteract = () => closeOnInteract;

            if (icon != null)
            {
                element.Icon.gameObject.SetActive(true);
                element.Icon.sprite = icon;
            }

            return element;
        }
    }

    [HarmonyPatch(typeof(OpenRadialConfig), nameof(OpenRadialConfig.InitRadialConfig))]
    public static class MusicWheelPatch
    {
        private static bool Prefix(RadialBase radial)
        {
            // Só intercepta "segurar emote" com instrumento na mão
            if (!ZInput.GetButton("OpenEmote"))
                return true;

            if (InstrumentRegistry.GetHeldInstrumentId(Player.m_localPlayer) == null)
                return true;

            // Mesmo setup que o jogo faz antes de abrir a roda de emotes
            radial.OnInteractionDelay = delegate (float delay)
            {
                PlayerController.SetTakeInputDelay(delay);
            };
            radial.ShouldAnimateIn = true;
            radial.Open(MusicWheelConfig.Instance);

            return false;
        }
    }
}
