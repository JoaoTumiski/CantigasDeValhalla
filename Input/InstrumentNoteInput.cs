using UnityEngine;
using CantigasDeValhalla.Config;
using CantigasDeValhalla.Instruments;
using CantigasDeValhalla.Network;

namespace CantigasDeValhalla.Input
{
    public static class InstrumentNoteInput
    {
        public static void Update(Player player)
        {
            if (player != Player.m_localPlayer)
                return;

            // No modo tocar as teclas são julgadas pelo jogo, não tocam livremente
            if (Rhythm.RhythmGame.IsActive)
                return;

            // Não toca nota enquanto o jogador digita ou está em menu
            if (IsUiBlockingInput())
                return;

            // Instrumento atual (ID canônico, qualquer nível); ignora espada, machado, etc.
            string instrumentId = InstrumentRegistry.GetHeldInstrumentId(player);
            if (instrumentId == null)
                return;

            bool octaveUp =
                UnityEngine.Input.GetKey(
                    InstrumentConfig.OctaveModifier.Value
                );

            CheckNote(player, instrumentId, 1, InstrumentConfig.Note1.Value, octaveUp);
            CheckNote(player, instrumentId, 2, InstrumentConfig.Note2.Value, octaveUp);
            CheckNote(player, instrumentId, 3, InstrumentConfig.Note3.Value, octaveUp);
            CheckNote(player, instrumentId, 4, InstrumentConfig.Note4.Value, octaveUp);
            CheckNote(player, instrumentId, 5, InstrumentConfig.Note5.Value, octaveUp);
            CheckNote(player, instrumentId, 6, InstrumentConfig.Note6.Value, octaveUp);
            CheckNote(player, instrumentId, 7, InstrumentConfig.Note7.Value, octaveUp);
        }

        private static bool IsUiBlockingInput()
        {
            return (Chat.instance != null && Chat.instance.HasFocus())
                || Console.IsVisible()
                || TextInput.IsVisible()
                || Minimap.InTextInput()
                || Hud.InRadial()
                || Menu.IsVisible()
                || InventoryGui.IsVisible()
                || StoreGui.IsVisible()
                || Game.IsPaused();
        }

        private static void CheckNote(
            Player player,
            string instrumentId,
            int note,
            KeyCode key,
            bool octaveUp
        )
        {
            if (!UnityEngine.Input.GetKeyDown(key))
            return;

            // A banda de debug soa como flauta + alaúde + tambor
            foreach (string voice in InstrumentRegistry.Voices(instrumentId))
            {
                // Playback local
                Playback.InstrumentPlayback.OnLocalNote(
                    player,
                    voice,
                    note,
                    octaveUp
                );

                // Multiplayer
                InstrumentNoteNetwork.Send(
                    player,
                    voice,
                    note,
                    octaveUp
                );
            }

            // Log apenas para debug
            CantigasDeValhallaMod.Verbose(
                $"Input | {instrumentId} | Nota {note} | Oitava {(octaveUp ? "Alta" : "Base")}"
            );
        }
    }
}
