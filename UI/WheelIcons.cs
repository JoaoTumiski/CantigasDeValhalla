using UnityEngine;

namespace CantigasDeValhalla.UI
{
    /// <summary>
    /// Ícones da roda de músicas, lidos dos PNGs embutidos (Arte/Icones, ver IconLibrary).
    /// Branco sobre transparente: o jogo pinta conforme a roda.
    /// </summary>
    public static class WheelIcons
    {
        public static Sprite Stop => IconLibrary.Get("Cantigas_Roda_Parar");

        public static Sprite Listen => IconLibrary.Get("Cantigas_Roda_Ouvir");

        /// <summary>Modo Conjurar</summary>
        public static Sprite Conjure => IconLibrary.Get("Cantigas_Roda_Conjurar");

        /// <summary>Ligar ou desligar a banda (sessão em grupo)</summary>
        public static Sprite Band => IconLibrary.Get("Cantigas_Roda_Banda");

        /// <summary>Juntar-se a uma banda ou a quem está tocando</summary>
        public static Sprite Join => IconLibrary.Get("Cantigas_Roda_Juntar");

        /// <summary>Tempo de espera de uma música</summary>
        public static Sprite Clock => IconLibrary.Get("Cantigas_Roda_Espera");
    }
}