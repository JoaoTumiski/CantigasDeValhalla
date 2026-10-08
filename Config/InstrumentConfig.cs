using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace CantigasDeValhalla.Config
{
    /// <summary>Canto da tela onde fica o painel do modo Conjurar</summary>
    public enum HudCorner
    {
        BottomRight,
        BottomLeft,
        TopRight,
        TopLeft
    }

    public static class InstrumentConfig
    {
        /// <summary>
        /// Valores dos bônus de cada música: "base" no nível 1 e quanto soma por nível (no bônus cheio).
        /// Chaves: MarchaArmor, FogueiraHeal, BerserkerSlash, BerserkerPenalty, TamboresDamage, ManhaEitr, ManhaHeal.
        /// </summary>
        public static readonly System.Collections.Generic.Dictionary<string, (ConfigEntry<float> Base, ConfigEntry<float> PerLevel)>
            BardValues = new();

        private static void BindBardValue(
            ConfigFile config,
            string key,
            string description,
            float baseValue,
            float perLevel,
            float max)
        {
            var baseEntry = config.Bind(
                "Bard", key + "Base", baseValue,
                new ConfigDescription(description + " (nível 1)", new AcceptableValueRange<float>(0f, max)));

            var perLevelEntry = config.Bind(
                "Bard", key + "PerLevel", perLevel,
                new ConfigDescription("Quanto soma por nível do instrumento: " + description, new AcceptableValueRange<float>(0f, max)));

            BardValues[key] = (baseEntry, perLevelEntry);
        }

        // Bônus de grupo: vários músicos conjurando juntos
        public static ConfigEntry<float> BardGroupRadius;
        public static ConfigEntry<float> BardGroupWindowSeconds;
        public static ConfigEntry<float> BardGroupExtraDifferent;
        public static ConfigEntry<float> BardGroupExtraSame;
        public static ConfigEntry<float> BardGroupMaxBonus;

        // Remando para o Norte: duração do bônus de barco
        public static ConfigEntry<float> BoatDurationSeconds;
        public static ConfigEntry<float> BoatDurationPerLevel;

        // Bônus do bardo: duração e espera crescem com o nível do instrumento
        public static ConfigEntry<float> BardDurationSeconds;
        public static ConfigEntry<float> BardDurationPerLevel;
        public static ConfigEntry<float> BardCooldownSeconds;
        public static ConfigEntry<float> BardCooldownPerLevel;
        public static ConfigEntry<float> BardOdinStaminaRegen;
        public static ConfigEntry<float> BardOdinStaminaPerLevel;
        public static ConfigEntry<string> BardCastEffects;

        // O que conta como "música": várias notas seguidas, e não uma só
        public static ConfigEntry<int> MusicMinNotes;
        public static ConfigEntry<float> MusicWindowSeconds;

        // Distância em que a música dos instrumentos silencia a música do jogo
        public static ConfigEntry<float> MusicRadius;

        // Efeito do jogo que fica em volta de quem está tocando música (some depois que para)
        public static ConfigEntry<string> MusicEffect;
        public static ConfigEntry<float> MusicEffectScale;
        public static ConfigEntry<string> MusicEffectConjurer;
        public static ConfigEntry<float> MusicEffectConjurerScale;

        // Descanso musical: bônus das músicas de descanso (Rei da Montanha, Greensleeves, Ode à Alegria)
        public static ConfigEntry<float> RestStaminaRegen;
        public static ConfigEntry<float> RestHealPerTick;
        public static ConfigEntry<float> RestDurationSeconds;

        // modo Conjurar: quando o bônus é concedido e como a porcentagem de acertos vira força do bônus
        public static ConfigEntry<float> RhythmCastSeconds;
        public static ConfigEntry<float> RhythmMinAccuracy;
        public static ConfigEntry<float> RhythmFullAccuracy;

        // modo Conjurar: poucas teclas, estilo Guitar Hero
        public static ConfigEntry<string> RhythmLanesByQuality;
        public static ConfigEntry<float> DurabilityPerCast;
        public static ConfigEntry<KeyCode>[] RhythmKeys;
        public static ConfigEntry<HudCorner> RhythmCorner;

        // Habilidade Bardo (ver PROPOSTA_HABILIDADE_E_NIVEIS.md)
        public static ConfigEntry<float> BardSkillStep;
        public static ConfigEntry<float> BardSkillValuePerLevel;
        public static ConfigEntry<float> BardSkillMilestoneValue;
        public static ConfigEntry<float> BardSkillMilestoneSeconds;

        // Banda: sessão em grupo
        public static ConfigEntry<KeyCode> LobbyStartKey;
        public static ConfigEntry<string> LobbySign;
        public static ConfigEntry<float> LobbySignScale;
        public static ConfigEntry<float> LobbyJoinRadius;

        // Juntar-se a quem toca (modo Ouvir): distância em que quem entrou para sozinho
        public static ConfigEntry<float> ListenLeaveDistance;
        public static ConfigEntry<float> LobbyLeaveDistance;

        // Bateria de MIDIs de fora, sempre simplificada para tambor de guerra
        // (as músicas do mod já têm a bateria pronta e não passam por isso)
        public static ConfigEntry<int> DrumMaxHitsPerSecond;

        // modo Conjurar: compensa o atraso entre apertar a tecla e o jogo registrar
        public static ConfigEntry<float> RhythmOffset;
        public static ConfigEntry<float> RhythmHitWindow;
        public static ConfigEntry<float> DrumMinGapSameSound;

        // Notas (uso geral para instrumentos melódicos)
        public static ConfigEntry<KeyCode> Note1;
        public static ConfigEntry<KeyCode> Note2;
        public static ConfigEntry<KeyCode> Note3;
        public static ConfigEntry<KeyCode> Note4;
        public static ConfigEntry<KeyCode> Note5;
        public static ConfigEntry<KeyCode> Note6;
        public static ConfigEntry<KeyCode> Note7;

        // Modificador de oitava
        public static ConfigEntry<KeyCode> OctaveModifier;

        // Pose do modelo 3D na mão: "px py pz rx ry rz escala" (metros, graus) por instrumento
        public static ConfigEntry<string> ModelPoseLute;
        public static ConfigEntry<string> ModelPoseFlute;
        public static ConfigEntry<string> ModelPoseDrum;
        public static ConfigEntry<string> ModelPoseConjurer;

        // Baqueta do tambor: modelo à parte, pendurado na mão que não segura o tambor, enquanto ele está equipado
        public static ConfigEntry<string> ModelPoseStick;
        public static ConfigEntry<string> DrumHand;

        // Gesto de batucar a cada nota do tambor (postura DualAxes): quanto tempo dura e quão rápido o animador roda
        public static ConfigEntry<float> DrumStrikeSeconds;
        public static ConfigEntry<float> DrumStrikeSpeed;

        public static ConfigEntry<string> ModelPose(string instrumentId) =>
            instrumentId == "Lute" ? ModelPoseLute : instrumentId == "Flute" ? ModelPoseFlute : instrumentId == "Drum" ? ModelPoseDrum
            : instrumentId == "Conjurer" ? ModelPoseConjurer : instrumentId == "Stick" ? ModelPoseStick : null;

        // O mesmo, para quando o instrumento é guardado (aparece nas costas), a postura do corpo com ele na mão
        // e o ponto das costas onde ele fica
        private static readonly Dictionary<string, ConfigEntry<string>> _backPose = new();
        private static readonly Dictionary<string, ConfigEntry<string>> _hold = new();
        private static readonly Dictionary<string, ConfigEntry<string>> _place = new();

        public static ConfigEntry<string> ModelBackPose(string instrumentId) => _backPose.TryGetValue(instrumentId, out var e) ? e : null;

        public static ConfigEntry<string> ModelHold(string instrumentId) => _hold.TryGetValue(instrumentId, out var e) ? e : null;

        public static ConfigEntry<string> ModelPlace(string instrumentId) => _place.TryGetValue(instrumentId, out var e) ? e : null;

        // Músicas da roda repetem até o jogador parar
        public static ConfigEntry<bool> LoopSongs;

        // Volume de cada instrumento (a flauta e o alaúde estavam altos demais perto do tambor)
        public static ConfigEntry<float> VolumeFlute;
        public static ConfigEntry<float> VolumeLute;
        public static ConfigEntry<float> VolumeDrum;
        public static ConfigEntry<float> DrumGain;

        // Volume geral de tudo que o mod toca (slider nas configurações de áudio do jogo)
        public static ConfigEntry<float> MasterVolume;

        /// <summary>
        /// Volume em uso agora. Acompanha o slider enquanto o jogador mexe nele e só vira
        /// MasterVolume (salvo no arquivo) quando ele confirma; ao cancelar, volta ao salvo.
        /// </summary>
        public static float LiveMasterVolume = 0.7f;

        public static void Init(ConfigFile config)
        {
            // VALORES FIXOS: tudo que não pode variar de jogador para jogador (balanço, efeitos, pose dos modelos,
            // raios da banda...) vive aqui no código, com o valor padrão de cada Bind. Eles usam este arquivo
            // em memória, que nunca é gravado: o .cfg do jogador fica só com as preferências dele.
            ConfigFile hidden = new ConfigFile(
                System.IO.Path.Combine(System.IO.Path.GetTempPath(), "cantigas_valores_fixos.cfg"), false);
            hidden.SaveOnConfigSet = false;

            BardDurationSeconds = hidden.Bind(
                "Bard",
                "DurationSeconds",
                60f,
                new ConfigDescription(
                    "Duração do bônus de uma música (segundos) com o instrumento no nível 1",
                    new AcceptableValueRange<float>(5f, 3600f)
                )
            );

            BardDurationPerLevel = hidden.Bind(
                "Bard",
                "DurationPerLevel",
                6f,
                new ConfigDescription(
                    "Segundos a mais de duração por nível do instrumento",
                    new AcceptableValueRange<float>(0f, 120f)
                )
            );

            BardCooldownSeconds = hidden.Bind(
                "Bard",
                "CooldownSeconds",
                180f,
                new ConfigDescription(
                    "Espera (segundos) até poder ganhar o bônus da mesma música de novo, com o instrumento no nível 1",
                    new AcceptableValueRange<float>(10f, 3600f)
                )
            );

            BardCooldownPerLevel = hidden.Bind(
                "Bard",
                "CooldownPerLevel",
                8f,
                new ConfigDescription(
                    "Segundos a menos de espera por nível do instrumento",
                    new AcceptableValueRange<float>(0f, 60f)
                )
            );

            BardOdinStaminaRegen = hidden.Bind(
                "Bard",
                "OdinStaminaRegen",
                0.20f,
                new ConfigDescription(
                    "Canto de Odin: aumento da regeneração de stamina no bônus cheio, nível 1 (0,20 = +20%)",
                    new AcceptableValueRange<float>(0f, 2f)
                )
            );

            BardOdinStaminaPerLevel = hidden.Bind(
                "Bard",
                "OdinStaminaPerLevel",
                0.04f,
                new ConfigDescription(
                    "Canto de Odin: aumento a mais por nível do instrumento (0,04 = +4%)",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );

            BardGroupRadius = hidden.Bind(
                "BardGroup",
                "Radius",
                20f,
                new ConfigDescription(
                    "Distância máxima (metros) entre quem conjura e quem recebe o bônus",
                    new AcceptableValueRange<float>(5f, 100f)
                )
            );

            BardGroupWindowSeconds = hidden.Bind(
                "BardGroup",
                "WindowSeconds",
                20f,
                new ConfigDescription(
                    "Conjurações da mesma música dentro deste tempo (segundos) contam como o mesmo grupo",
                    new AcceptableValueRange<float>(3f, 120f)
                )
            );

            BardGroupExtraDifferent = hidden.Bind(
                "BardGroup",
                "ExtraDifferentInstrument",
                0.25f,
                new ConfigDescription(
                    "Fração do nível de cada músico com instrumento DIFERENTE somada ao nível do grupo",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );

            BardGroupExtraSame = hidden.Bind(
                "BardGroup",
                "ExtraSameInstrument",
                0.10f,
                new ConfigDescription(
                    "Fração do nível de cada músico com instrumento REPETIDO somada ao nível do grupo",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );

            BardGroupMaxBonus = hidden.Bind(
                "BardGroup",
                "MaxBonus",
                0.40f,
                new ConfigDescription(
                    "Teto do ganho de uma banda sobre o bônus de um músico só (0,40 = +40%)",
                    new AcceptableValueRange<float>(0f, 2f)
                )
            );

            BoatDurationSeconds = hidden.Bind(
                "Bard",
                "BoatDurationSeconds",
                300f,
                new ConfigDescription(
                    "Remando para o Norte: duração do bônus de barco (segundos) com o instrumento no nível 1",
                    new AcceptableValueRange<float>(10f, 3600f)
                )
            );

            BoatDurationPerLevel = hidden.Bind(
                "Bard",
                "BoatDurationPerLevel",
                30f,
                new ConfigDescription(
                    "Remando para o Norte: segundos a mais de duração por nível do instrumento",
                    new AcceptableValueRange<float>(0f, 600f)
                )
            );

            // Bônus das outras músicas (valores no bônus cheio)
            BindBardValue(hidden, "MarchaArmor", "Marcha de Valhalla: armadura somada", 5f, 4.2f, 200f);
            BindBardValue(hidden, "FogueiraHeal", "Fogueira do Salão: vida a cada 5 segundos", 4f, 1.8f, 100f);
            BindBardValue(hidden, "BerserkerSlash", "Fúria de Berserker: dano cortante somado a cada ataque", 10f, 6f, 500f);
            BindBardValue(hidden, "BerserkerPenalty", "Fúria de Berserker: armadura perdida (aproxima o dano extra recebido)", 2.5f, 2.1f, 200f);
            BindBardValue(hidden, "TamboresDamage", "Tambores de Guerra: aumento do dano em todos os tipos (0,18 = +18%)", 0.18f, 0.012f, 5f);
            BindBardValue(hidden, "ManhaEitr", "Manhã: aumento da regeneração de eitr (0,30 = +30%)", 0.30f, 0.05f, 5f);
            BindBardValue(hidden, "ManhaHeal", "Manhã: vida a cada 5 segundos", 1f, 0.4f, 100f);
            BindBardValue(hidden, "BoatForce", "Remando para o Norte: aumento da força de remo e de vela do barco (0,20 = +20%)", 0.20f, 0.05f, 5f);

            BardCastEffects = hidden.Bind(
                "Bard",
                "CastEffects",
                "fx_guardstone_activate",
                "Efeitos do jogo mostrados quando o bônus é concedido, separados por vírgula (nomes de prefabs de efeito)"
            );

            MusicMinNotes = hidden.Bind(
                "Music",
                "MinNotes",
                5,
                new ConfigDescription(
                    "Quantas notas seguidas, na janela abaixo, contam como música (descanso musical e silêncio da música do jogo). Uma nota solta não conta.",
                    new AcceptableValueRange<int>(1, 20)
                )
            );

            MusicWindowSeconds = hidden.Bind(
                "Music",
                "WindowSeconds",
                8f,
                new ConfigDescription(
                    "Janela de tempo (segundos) em que as notas são contadas",
                    new AcceptableValueRange<float>(2f, 30f)
                )
            );

            RestStaminaRegen = hidden.Bind(
                "Rest",
                "StaminaRegen",
                0.15f,
                new ConfigDescription(
                    "Descanso musical (músicas de descanso, modo Conjurar): aumento na regeneração de stamina no bônus cheio (0,15 = +15%)",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );

            RestHealPerTick = hidden.Bind(
                "Rest",
                "HealPerTick",
                2f,
                new ConfigDescription(
                    "Descanso musical (músicas de descanso, modo Conjurar): vida recuperada a cada 5 segundos no bônus cheio",
                    new AcceptableValueRange<float>(0f, 10f)
                )
            );

            RestDurationSeconds = hidden.Bind(
                "Rest",
                "DurationSeconds",
                120f,
                new ConfigDescription(
                    "Descanso musical (músicas de descanso, modo Conjurar): duração do bônus em segundos",
                    new AcceptableValueRange<float>(10f, 3600f)
                )
            );

            MusicRadius = hidden.Bind(
                "Music",
                "Radius",
                20f,
                new ConfigDescription(
                    "Distância máxima (metros) até quem toca para a música do jogo ser silenciada",
                    new AcceptableValueRange<float>(5f, 50f)
                )
            );

            RhythmCastSeconds = hidden.Bind(
                "Rhythm",
                "CastSeconds",
                20f,
                new ConfigDescription(
                    "modo Conjurar: segundos de música até o bônus ser concedido (a música não precisa terminar)",
                    new AcceptableValueRange<float>(5f, 60f)
                )
            );

            RhythmMinAccuracy = hidden.Bind(
                "Rhythm",
                "MinAccuracy",
                0.40f,
                new ConfigDescription(
                    "modo Conjurar: porcentagem de acertos (0 a 1) abaixo da qual o bônus é zero",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );

            RhythmFullAccuracy = hidden.Bind(
                "Rhythm",
                "FullAccuracy",
                0.90f,
                new ConfigDescription(
                    "modo Conjurar: porcentagem de acertos (0 a 1) a partir da qual o bônus é cheio. Entre os dois valores o bônus cresce em linha reta.",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );

            RhythmLanesByQuality = hidden.Bind(
                "Rhythm",
                "LanesByQuality",
                "5 5 4 4; 5 4 4 4; 5 4 4 4; 4 4 4 4; 4 4 4 4; 4 4 4 4",
                "modo Conjurar: quantas teclas/pistas (3 a 5). Uma linha por nível do instrumento (madeira, bronze, ferro, prata, "
                + "ferro negro, flametal), separadas por ponto e vírgula; em cada linha, as qualidades 1 a 4 (as melhorias da bancada). "
                + "Menos teclas é mais fácil. As notas são agrupadas por altura."
            );

            DurabilityPerCast = hidden.Bind(
                "Bard",
                "DurabilityPerCast",
                10f,
                new ConfigDescription(
                    "Durabilidade que o instrumento perde a cada conjuração que dá bônus (a durabilidade máxima é 200 mais 50 por qualidade)",
                    new AcceptableValueRange<float>(0f, 100f)
                )
            );

            // Fileira de teclas da mão direita: H J K L e, com 5 pistas, P
            KeyCode[] defaultKeys = { KeyCode.H, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.P };
            RhythmKeys = new ConfigEntry<KeyCode>[defaultKeys.Length];
            for (int i = 0; i < defaultKeys.Length; i++)
            {
                RhythmKeys[i] = config.Bind(
                    "Rhythm",
                    "Key" + (i + 1),
                    defaultKeys[i],
                    "modo Conjurar: tecla da pista " + (i + 1) + " (da mais grave para a mais aguda)"
                );
            }

            RhythmCorner = config.Bind(
                "Rhythm",
                "Corner",
                HudCorner.BottomRight,
                "modo Conjurar: canto da tela onde fica o painel (BottomRight, BottomLeft, TopRight, TopLeft)"
            );

            MusicEffect = hidden.Bind(
                "Music",
                "Effect",
                "FireFlies",
                "Efeito do jogo (vaga-lumes) que aparece em volta de quem está tocando música, enquanto toca, e some depois "
                + "que para (vazio = sem efeito)"
            );

            // Conjurador de Canto: em vez dos vaga-lumes, o efeito do hidromel de Berserkir saindo da orbe (começa de uma vez
            // com a música e fica até ela parar). O tamanho original é o aprovado nos testes.
            MusicEffectConjurer = hidden.Bind(
                "Music",
                "EffectConjurer",
                "vfx_MeadBzerker",
                "Efeito do jogo que sai da orbe do Conjurador de Canto enquanto ele toca (vazio = usa o efeito comum)"
            );

            MusicEffectConjurerScale = hidden.Bind(
                "Music",
                "EffectConjurerScale",
                1f,
                new ConfigDescription(
                    "Tamanho do efeito da orbe do Conjurador (1 = tamanho original)",
                    new AcceptableValueRange<float>(0.05f, 10f)
                )
            );

            MusicEffectScale = config.Bind(
                "Music",
                "EffectScale",
                1f,
                new ConfigDescription(
                    "Tamanho do efeito em volta de quem toca (1 = tamanho original)",
                    new AcceptableValueRange<float>(0.1f, 5f)
                )
            );

            BardSkillStep = hidden.Bind(
                "BardSkill",
                "IncreaseStep",
                40f,
                new ConfigDescription(
                    "Habilidade Bardo: pontos de habilidade por conjuração com força total (o nível 25 pede cerca de 17 conjurações, "
                    + "o 50 cerca de 90, o 100 cerca de 500). Só vale ao iniciar o jogo.",
                    new AcceptableValueRange<float>(1f, 500f)
                )
            );

            BardSkillValuePerLevel = hidden.Bind(
                "BardSkill",
                "ValuePerLevel",
                0.0015f,
                new ConfigDescription(
                    "Habilidade Bardo: aumento do valor de todos os bônus por nível (0,0015 = +15% no nível 100)",
                    new AcceptableValueRange<float>(0f, 0.01f)
                )
            );

            BardSkillMilestoneValue = hidden.Bind(
                "BardSkill",
                "MilestoneValue",
                0.05f,
                new ConfigDescription(
                    "Habilidade Bardo: aumento extra do valor dos bônus nos marcos dos níveis 50 e 100 (0,05 = +5% em cada)",
                    new AcceptableValueRange<float>(0f, 0.5f)
                )
            );

            BardSkillMilestoneSeconds = hidden.Bind(
                "BardSkill",
                "MilestoneSeconds",
                5f,
                new ConfigDescription(
                    "Habilidade Bardo: segundos somados à duração dos bônus nos marcos dos níveis 25 e 75",
                    new AcceptableValueRange<float>(0f, 60f)
                )
            );

            LobbyStartKey = config.Bind(
                "Lobby",
                "StartKey",
                KeyCode.U,
                "Banda: tecla que o anfitrião aperta para iniciar a música de todos juntos (Backspace cancela)"
            );

            LobbySign = hidden.Bind(
                "Lobby",
                "Sign",
                "ForceField",
                "Banda: efeito do jogo que marca o chão do anfitrião enquanto a banda está aberta (vazio = sem sinal). "
                + "O tamanho se ajusta sozinho ao raio de entrada (JoinRadius)."
            );

            LobbySignScale = hidden.Bind(
                "Lobby",
                "SignScale",
                1f,
                new ConfigDescription(
                    "Banda: ajuste fino do tamanho do campo no chão, multiplicado sobre o tamanho que já acompanha o raio de entrada "
                    + "(1 = o campo termina exatamente onde dá para entrar)",
                    new AcceptableValueRange<float>(0.1f, 3f)
                )
            );

            LobbyJoinRadius = hidden.Bind(
                "Lobby",
                "JoinRadius",
                7f,
                new ConfigDescription(
                    "Banda: distância (metros) do anfitrião em que dá para entrar na banda. É também o raio do campo desenhado no chão",
                    new AcceptableValueRange<float>(2f, 30f)
                )
            );

            ListenLeaveDistance = hidden.Bind(
                "Listen",
                "LeaveDistance",
                15f,
                new ConfigDescription(
                    "Juntar-se a quem toca (modo Ouvir): quem entrou na música de alguém e se afasta mais do que isso "
                    + "(metros) dessa pessoa para de tocar. Para entrar, vale o raio Lobby.JoinRadius",
                    new AcceptableValueRange<float>(5f, 100f)
                )
            );

            LobbyLeaveDistance = hidden.Bind(
                "Lobby",
                "LeaveDistance",
                15f,
                new ConfigDescription(
                    "Banda: quem se afasta mais do que isso (metros) do anfitrião antes do início sai sozinho "
                    + "(nunca menos que 25% além do raio de entrada)",
                    new AcceptableValueRange<float>(5f, 100f)
                )
            );

            RhythmHitWindow = config.Bind(
                "Rhythm",
                "HitWindow",
                0.12f,
                new ConfigDescription(
                    "modo Conjurar: quanto antes ou depois da nota (em segundos) o aperto ainda conta como acerto. Menor = mais difícil.",
                    new AcceptableValueRange<float>(0.04f, 0.3f)
                )
            );

            RhythmOffset = config.Bind(
                "Rhythm",
                "Offset",
                0f,
                new ConfigDescription(
                    "modo Conjurar: ajuste de tempo em segundos. Se você acerta sempre cedo, use um valor negativo; se acerta sempre tarde, positivo.",
                    new AcceptableValueRange<float>(-0.3f, 0.3f)
                )
            );

            DrumMaxHitsPerSecond = hidden.Bind(
                "Drum",
                "MaxHitsPerSecond",
                5,
                new ConfigDescription(
                    "Máximo de batidas do tambor por segundo em MIDIs que você colocou na pasta Songs",
                    new AcceptableValueRange<int>(1, 20)
                )
            );

            DrumMinGapSameSound = hidden.Bind(
                "Drum",
                "MinGapSameSound",
                0.25f,
                new ConfigDescription(
                    "Tempo mínimo (segundos) entre duas batidas do mesmo som, em MIDIs que você colocou na pasta Songs",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );

            MasterVolume = config.Bind(
                "Volume",
                "Master",
                0.7f,
                new ConfigDescription(
                    "Volume geral dos instrumentos (0 a 1). Também dá para mudar nas configurações de áudio do jogo.",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );
            LiveMasterVolume = MasterVolume.Value;

            VolumeFlute = config.Bind(
                "Volume",
                "Flute",
                0.3f,
                new ConfigDescription(
                    "Volume da flauta (0 a 10)",
                    new AcceptableValueRange<float>(0f, 10f)
                )
            );

            VolumeLute = config.Bind(
                "Volume",
                "Lute",
                0.3f,
                new ConfigDescription(
                    "Volume do alaúde (0 a 10)",
                    new AcceptableValueRange<float>(0f, 10f)
                )
            );

            // O Unity limita o volume de um AudioSource a 1,0; para o tambor ficar mais alto use DrumGain
            VolumeDrum = config.Bind(
                "Volume",
                "Drum",
                1f,
                new ConfigDescription(
                    "Volume do tambor (0 a 1; acima de 1 o Unity ignora, use DrumGain)",
                    new AcceptableValueRange<float>(0f, 1f)
                )
            );

            DrumGain = hidden.Bind(
                "Volume",
                "DrumGain",
                3f,
                new ConfigDescription(
                    "Ganho aplicado direto nas amostras do tambor (1 = original, 3 = cerca de +9,5 dB). Valores altos saturam de leve.",
                    new AcceptableValueRange<float>(1f, 20f)
                )
            );

            LoopSongs = config.Bind(
                "Songs",
                "LoopSongs",
                true,
                "Se true, a música escolhida na roda repete em loop até ser parada"
            );

            // ---- aparência dos modelos 3D: fixa no código, nada disto vai para o arquivo de configuração do jogador ----
            // Pose = "posição x y z (metros), rotação x y z (graus) e tamanho". A postura do corpo (Hold*) e o ponto das
            // costas (BackPlace*) usam os nomes do jogo (AnimationState e ItemType).
            const string PoseHelp = "Pose do modelo 3D: posição x y z (metros), rotação x y z (graus) e tamanho.";

            ModelPoseLute = hidden.Bind("Visual", "PoseLute", "0.05 -0.1 0.4 270 90 90 1.7", PoseHelp);
            ModelPoseFlute = hidden.Bind("Visual", "PoseFlute", "0 0 -0.06 225 220 -20 2.2", PoseHelp);
            ModelPoseDrum = hidden.Bind("Visual", "PoseDrum", "0 0 0 -40 0 180 1.5", PoseHelp);
            ModelPoseConjurer = hidden.Bind("Visual", "PoseConjurer", "0 0.18 0 0 0 0 1", PoseHelp);
            ModelPoseStick = hidden.Bind("Visual", "PoseStick", "0 0 0.15 90 0 0 1.5", PoseHelp);

            // O tambor fica na mão esquerda e a baqueta na direita
            DrumHand = hidden.Bind("Visual", "DrumHand", "Left",
                "Mão em que fica o tambor (Left ou Right). A baqueta fica na outra.");

            // Gesto de batucar a cada nota do tambor (postura DualAxes)
            DrumStrikeSeconds = hidden.Bind(
                "Visual",
                "DrumStrikeSeconds",
                0.08f,
                new ConfigDescription(
                    "Quanto tempo (segundos) o gesto de batucar dura a cada nota do tambor.",
                    new AcceptableValueRange<float>(0.03f, 1f)));

            DrumStrikeSpeed = hidden.Bind(
                "Visual",
                "DrumStrikeSpeed",
                3f,
                new ConfigDescription(
                    "Velocidade do animador durante o gesto de batucar (1 = normal).",
                    new AcceptableValueRange<float>(0.5f, 6f)));

            // Nas costas (instrumento guardado), postura do corpo com ele na mão e ponto das costas onde ele fica
            string[] ids = { "Lute", "Flute", "Drum", "Conjurer" };
            string[] backPoses = { "0 0 0.2 20 60 40 1.7", "-0.02 0.02 0.16 10 85 -90 2.2", "0 0 0.28 0 60 60 1.5", "0 0 0 0 0 0 1" };
            string[] holds = { "Crossbow", "Greatsword", "DualAxes", "MagicItem" };

            for (int i = 0; i < ids.Length; i++)
            {
                _backPose[ids[i]] = hidden.Bind("Visual", "BackPose" + ids[i], backPoses[i], PoseHelp);
                _hold[ids[i]] = hidden.Bind("Visual", "Hold" + ids[i], holds[i], "Postura do corpo com o instrumento na mão.");
                _place[ids[i]] = hidden.Bind("Visual", "BackPlace" + ids[i], "Bow", "Ponto das costas em que o instrumento aparece quando guardado.");
            }

            // A baqueta vai junto com o tambor guardado, no mesmo ponto das costas; esta é a pose dela em relação a esse ponto
            _backPose["Stick"] = hidden.Bind("Visual", "BackPoseStick", "0.05 -0.08 0.25 95 20 45 1.5", PoseHelp);


            // Notas (layout padrão)
            Note1 = config.Bind("Input", "Note1", KeyCode.L, "Nota 1");
            Note2 = config.Bind("Input", "Note2", KeyCode.K, "Nota 2");
            Note3 = config.Bind("Input", "Note3", KeyCode.J, "Nota 3");
            Note4 = config.Bind("Input", "Note4", KeyCode.H, "Nota 4");
            Note5 = config.Bind("Input", "Note5", KeyCode.P, "Nota 5");
            Note6 = config.Bind("Input", "Note6", KeyCode.O, "Nota 6");
            Note7 = config.Bind("Input", "Note7", KeyCode.I, "Nota 7");

            // Oitava
            OctaveModifier = config.Bind(
                "Input",
                "OctaveModifier",
                KeyCode.LeftShift,
                "Modificador de oitava (ex: Shift)"
            );
        }
    }
}
