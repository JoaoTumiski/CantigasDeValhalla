using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace CantigasDeValhalla.Midi
{
    /// <summary>
    /// Músicas disponíveis na roda: as que vêm dentro do mod (embutidas na DLL)
    /// e, opcionalmente, qualquer .mid na pasta Songs ao lado da DLL do mod
    ///
    /// Uma música na raiz de Songs/ toca em qualquer instrumento.
    /// Uma música em Songs/Lute/, Songs/Flute/ ou Songs/Drum/ é exclusiva desse instrumento.
    /// </summary>
    public static class SongLibrary
    {
        private const string ResourcePrefix = "Songs/";

        private static readonly string[] InstrumentFolders = { "Flute", "Lute", "Drum" };

        private static readonly Dictionary<string, MidiSong> _cache = new();

        public static string Folder =>
            Path.Combine(CantigasDeValhallaMod.ModFolder, "Songs");

        public class SongEntry
        {
            /// <summary>Nome exibido na roda (sem "_" nem extensão)</summary>
            public string Name;

            /// <summary>Chave única: nome do recurso embutido ou caminho do arquivo</summary>
            public string Key;

            public bool IsBuiltIn;

            /// <summary>null = qualquer instrumento</summary>
            public string Instrument;
        }

        public static List<SongEntry> List()
        {
            var entries = new List<SongEntry>();

            // Embutidas no mod
            foreach (string resource in Assembly.GetExecutingAssembly().GetManifestResourceNames()
                         .Where(r => r.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                         .OrderBy(r => r, StringComparer.OrdinalIgnoreCase))
            {
                string relative = resource.Substring(ResourcePrefix.Length).Replace('\\', '/');

                entries.Add(new SongEntry
                {
                    Name = DisplayName(relative),
                    Key = resource,
                    IsBuiltIn = true,
                    Instrument = InstrumentOf(relative)
                });
            }

            // Extras do jogador
            Directory.CreateDirectory(Folder);

            foreach (string file in Directory.GetFiles(Folder, "*.*", SearchOption.AllDirectories)
                         .Where(f => f.EndsWith(".mid", StringComparison.OrdinalIgnoreCase)
                                     || f.EndsWith(".midi", StringComparison.OrdinalIgnoreCase))
                         .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
            {
                string relative = Path.GetRelativePath(Folder, file).Replace('\\', '/');

                entries.Add(new SongEntry
                {
                    Name = DisplayName(relative),
                    Key = file,
                    IsBuiltIn = false,
                    Instrument = InstrumentOf(relative)
                });
            }

            return entries;
        }

        private static readonly Dictionary<string, string> _hashes = new();

        /// <summary>
        /// "Impressão digital" da música: o mesmo arquivo (e a mesma pasta de instrumento) dá o mesmo código em
        /// qualquer computador, mesmo com nome diferente. É assim que dois jogadores sabem que têm a mesma música.
        /// </summary>
        public static string HashOf(SongEntry entry)
        {
            if (_hashes.TryGetValue(entry.Key, out string cached))
                return cached;

            try
            {
                string hash = ComputeHash(ReadBytes(entry), entry.Instrument);
                _hashes[entry.Key] = hash;
                return hash;
            }
            catch (Exception e)
            {
                CantigasDeValhallaMod.Log.LogWarning($"Não consegui ler {entry.Key} para calcular o código: {e.Message}");
                return null;
            }
        }

        private static string ComputeHash(byte[] data, string instrument)
        {
            using var sha = System.Security.Cryptography.SHA1.Create();

            // A pasta de instrumento muda quem toca a música, então entra na conta
            byte[] tag = System.Text.Encoding.UTF8.GetBytes("|" + (instrument ?? ""));
            byte[] all = new byte[data.Length + tag.Length];
            Buffer.BlockCopy(data, 0, all, 0, data.Length);
            Buffer.BlockCopy(tag, 0, all, data.Length, tag.Length);

            return BitConverter.ToString(sha.ComputeHash(all), 0, 8).Replace("-", "");
        }

        /// <summary>Procura, entre as músicas que eu tenho (do mod ou da pasta Songs), a que tem este código</summary>
        public static MidiSong FindByHash(string hash)
        {
            if (string.IsNullOrEmpty(hash))
                return null;

            foreach (SongEntry entry in List())
            {
                if (HashOf(entry) == hash)
                    return Load(entry);
            }

            return null;
        }

        private static byte[] ReadBytes(SongEntry entry)
        {
            return entry.IsBuiltIn ? ReadResource(entry.Key) : File.ReadAllBytes(entry.Key);
        }

        public static MidiSong Load(SongEntry entry)
        {
            if (_cache.TryGetValue(entry.Key, out var cached))
                return cached;

            try
            {
                byte[] data = ReadBytes(entry);

                // Sem percussão no arquivo, o tambor simplesmente não toca essa música (a roda não a mostra)
                var song = MidiParser.Parse(data, entry.Name);
                song.Instrument = entry.Instrument;
                song.CuratedPercussion = entry.IsBuiltIn;
                song.Hash = ComputeHash(data, entry.Instrument);
                _hashes[entry.Key] = song.Hash;
                _cache[entry.Key] = song;

                CantigasDeValhallaMod.Verbose(
                    $"MIDI carregado: {song.Name} | {song.Notes.Count} notas | {song.Length:F1}s"
                    + $" | canais melódicos: {song.MelodicChannelCount} | transposição: {song.Transpose:+0;-0;0}"
                    + (song.SplitPitch >= 0 ? $" | divisão grave/agudo em {song.SplitPitch}" : "")
                    + (song.HasPercussion ? " | com percussão" : "")
                    + (song.Instrument != null ? $" | só {song.Instrument}" : "")
                );

                return song;
            }
            catch (Exception e)
            {
                CantigasDeValhallaMod.Log.LogWarning(
                    $"Falha ao ler MIDI {entry.Key}: {e.Message}"
                );
                return null;
            }
        }

        private static byte[] ReadResource(string resourceName)
        {
            using Stream stream =
                Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);

            if (stream == null)
                throw new FileNotFoundException("Recurso embutido não encontrado: " + resourceName);

            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        /// <summary>"Lute/Ode_a_Alegria.mid" -> "Ode a Alegria"</summary>
        private static string DisplayName(string relativePath)
        {
            return Path.GetFileNameWithoutExtension(relativePath)
                .Replace('_', ' ')
                .Trim();
        }

        /// <summary>"Lute/Ode.mid" -> "Lute"; "Ode.mid" ou pasta desconhecida -> null</summary>
        private static string InstrumentOf(string relativePath)
        {
            int slash = relativePath.IndexOf('/');
            if (slash <= 0)
                return null;

            string folder = relativePath.Substring(0, slash);

            return InstrumentFolders.FirstOrDefault(
                f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase)
            );
        }
    }
}
