using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CantigasDeValhalla.UI
{
    /// <summary>
    /// Ícones do mod: PNGs embutidos na DLL (pasta Arte/Icones do projeto). Quem pede um ícone que não existe
    /// recebe null e usa o provisório desenhado em código (WheelIcons), então os ícones podem chegar aos poucos.
    /// A lista de nomes está em ICONOGRAFIA.md.
    /// </summary>
    public static class IconLibrary
    {
        private const string ResourcePrefix = "Icones/";

        private static readonly Dictionary<string, Sprite> _cache = new();

        /// <summary>O ícone com este nome (sem extensão), ou null se não houver arquivo</summary>
        public static Sprite Get(string name)
        {
            if (_cache.TryGetValue(name, out Sprite cached))
                return cached;

            Sprite sprite = Load(name);
            _cache[name] = sprite; // guarda também a ausência, para não procurar de novo
            return sprite;
        }

        private static Sprite Load(string name)
        {
            try
            {
                using Stream stream = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream(ResourcePrefix + name + ".png");

                if (stream == null)
                    return null;

                using var memory = new MemoryStream();
                stream.CopyTo(memory);

                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };

                if (!ImageConversion.LoadImage(texture, memory.ToArray()))
                    return null;

                return Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }
            catch (Exception e)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Não consegui carregar o ícone {name}: {e.Message}");
                return null;
            }
        }
    }
}
