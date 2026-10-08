using HarmonyLib;
using UnityEngine;

namespace CantigasDeValhalla.Bard
{
    /// <summary>
    /// Bônus de barco (Remando para o Norte): mais força de remo e de vela.
    ///
    /// Quem calcula a física do barco é o "dono" dele, que NÃO é necessariamente quem está pilotando
    /// (o dono só muda quando ele sai do barco). Por isso o bônus não fica no jogador: o barco guarda
    /// nos próprios dados (que valem para qualquer dono) quanto de bônus tem e até quando.
    ///
    /// - Quem tem o efeito e está a bordo avisa o barco (Tick, a cada segundo).
    /// - O dono do barco grava o aviso e usa o bônus na física.
    /// </summary>
    public static class ShipBoost
    {
        private const string RpcName = "Cantigas_BoatBoost";

        private static readonly int FractionKey = "Cantigas_BoatBoost".GetStableHashCode();
        private static readonly int UntilKey = "Cantigas_BoatBoostUntil".GetStableHashCode();

        private static float _lastTick = float.NegativeInfinity;

        /// <summary>Registra o aviso no barco (chamado quando o barco nasce)</summary>
        public static void RegisterRpc(Ship ship)
        {
            ZNetView nview = ship.GetComponent<ZNetView>();
            if (nview == null || !nview.IsValid())
                return;

            nview.Register<float, float>(RpcName, (sender, fraction, seconds) => OnBoost(nview, fraction, seconds));
        }

        /// <summary>Só o dono do barco grava; fica com o bônus mais forte e o prazo mais longo</summary>
        private static void OnBoost(ZNetView nview, float fraction, float seconds)
        {
            if (!nview.IsValid() || !nview.IsOwner() || ZNet.instance == null)
                return;

            fraction = Mathf.Clamp(fraction, 0f, 5f);
            seconds = Mathf.Clamp(seconds, 0f, 3600f);

            CantigasDeValhallaMod.Verbose(
                $"Barco \"{nview.name}\" recebeu bônus de +{Mathf.RoundToInt(fraction * 100f)}% por {seconds:0} s "
                + "(este computador é o dono do barco)");

            ZDO zdo = nview.GetZDO();
            double now = ZNet.instance.GetTimeSeconds();

            long currentUntil = zdo.GetLong(UntilKey, 0L);
            float currentFraction = zdo.GetFloat(FractionKey, 0f);
            bool currentActive = now < currentUntil;

            long newUntil = (long)(now + seconds);

            if (currentActive && currentFraction > fraction)
            {
                // já tem um bônus mais forte: só garante o prazo
                zdo.Set(UntilKey, System.Math.Max(currentUntil, newUntil));
                return;
            }

            zdo.Set(FractionKey, fraction);
            zdo.Set(UntilKey, System.Math.Max(currentUntil, newUntil));
        }

        /// <summary>Quanto de bônus o barco tem agora (0 = nenhum)</summary>
        public static float Fraction(Ship ship)
        {
            ZNetView nview = ship.GetComponent<ZNetView>();
            if (nview == null || !nview.IsValid() || ZNet.instance == null)
                return 0f;

            ZDO zdo = nview.GetZDO();
            return ZNet.instance.GetTimeSeconds() < zdo.GetLong(UntilKey, 0L)
                ? zdo.GetFloat(FractionKey, 0f)
                : 0f;
        }

        private static float RemainingSeconds(Ship ship)
        {
            ZNetView nview = ship.GetComponent<ZNetView>();
            if (nview == null || !nview.IsValid() || ZNet.instance == null)
                return 0f;

            return Mathf.Max(0f, (float)(nview.GetZDO().GetLong(UntilKey, 0L) - ZNet.instance.GetTimeSeconds()));
        }

        /// <summary>
        /// Chamado a cada quadro pelo jogador local; age uma vez por segundo. Se eu tenho o efeito de barco
        /// e estou a bordo, garante que o barco guarde o bônus (também vale se eu embarquei depois de conjurar).
        /// </summary>
        public static void Tick(Player local)
        {
            if (Time.time - _lastTick < 1f)
                return;

            _lastTick = Time.time;

            var effect = local.GetSEMan().GetStatusEffect(BardEffects.BoatEffectHash) as SE_BardBonusEffect;
            if (effect == null || effect.m_boatForce <= 0f)
                return;

            Ship ship = local.GetStandingOnShip() ?? local.GetControlledShip();
            if (ship == null)
                return;

            float remaining = effect.GetRemaningTime();
            if (remaining <= 1f)
                return;

            // Já está bom: não manda o aviso todo segundo
            if (Fraction(ship) >= effect.m_boatForce - 0.001f && RemainingSeconds(ship) >= remaining - 3f)
                return;

            CantigasDeValhallaMod.Verbose(
                $"Avisei o barco \"{ship.name}\": +{Mathf.RoundToInt(effect.m_boatForce * 100f)}% por {remaining:0} s");

            ship.GetComponent<ZNetView>().InvokeRPC(RpcName, effect.m_boatForce, remaining);
        }

        private static readonly System.Collections.Generic.Dictionary<int, float> _nextSpeedLog = new();

        /// <summary>
        /// Registro para validar o barco: a cada 5 s, no computador do dono, a velocidade do barco em movimento
        /// e o bônus que ele tem naquele momento. Dá para comparar com e sem bônus.
        /// </summary>
        public static void LogSpeed(Ship ship, float fraction)
        {
            int id = ship.GetInstanceID();
            if (_nextSpeedLog.TryGetValue(id, out float next) && Time.time < next)
                return;

            float speed = ship.GetSpeed();
            if (speed < 0.3f)
                return;

            _nextSpeedLog[id] = Time.time + 5f;

            CantigasDeValhallaMod.Verbose(
                $"Barco \"{ship.name}\": velocidade {speed:0.0} m/s | bônus {Mathf.RoundToInt(fraction * 100f)}%");
        }
    }

    /// <summary>O barco registra o aviso do bônus quando nasce</summary>
    [HarmonyPatch(typeof(Ship), "Awake")]
    public static class ShipBoostRegisterPatch
    {
        private static void Postfix(Ship __instance) => ShipBoost.RegisterRpc(__instance);
    }

    /// <summary>
    /// Na física do barco (que roda no computador do dono), aumenta a força de remo e de vela
    /// enquanto o barco tem bônus, e devolve os valores no fim.
    /// </summary>
    [HarmonyPatch(typeof(Ship), nameof(Ship.CustomFixedUpdate))]
    public static class ShipBoostPhysicsPatch
    {
        public struct State
        {
            public bool Active;
            public float Backward;
            public float Sail;
        }

        private static void Prefix(Ship __instance, out State __state)
        {
            __state = default;

            if (!__instance.IsOwner())
                return;

            float fraction = ShipBoost.Fraction(__instance);
            ShipBoost.LogSpeed(__instance, fraction);

            if (fraction <= 0f)
                return;

            __state = new State
            {
                Active = true,
                Backward = __instance.m_backwardForce,
                Sail = __instance.m_sailForceFactor
            };

            __instance.m_backwardForce *= 1f + fraction;
            __instance.m_sailForceFactor *= 1f + fraction;
        }

        private static void Postfix(Ship __instance, State __state)
        {
            if (!__state.Active)
                return;

            __instance.m_backwardForce = __state.Backward;
            __instance.m_sailForceFactor = __state.Sail;
        }
    }
}
