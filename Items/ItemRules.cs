namespace CantigasDeValhalla.Items
{
    /// <summary>
    /// Regras comuns dos itens de instrumento. Os itens são cópias de uma espada de madeira, então herdam dela
    /// dano, bloqueio, aparo e lentidão: aqui tudo isso é zerado, e fica só o que faz sentido para um instrumento:
    /// qualidade (as 4 melhorias da bancada) e durabilidade (gasta a cada conjuração).
    /// </summary>
    public static class ItemRules
    {
        /// <summary>Melhorias da bancada: qualidade 1 a 4</summary>
        public const int MaxQuality = 4;

        /// <summary>Durabilidade máxima na qualidade 1; cada melhoria soma DurabilityPerQuality</summary>
        public const float BaseDurability = 200f;

        public const float DurabilityPerQuality = 50f;

        /// <param name="upgradeable">
        /// true nos instrumentos que conjuram (qualidade e durabilidade); false num item que só toca
        /// para ouvir e não se desgasta.
        /// </param>
        public static void Apply(ItemDrop.ItemData.SharedData shared, bool upgradeable)
        {
            // Sem combate: nem dano, nem ataque
            shared.m_attackForce = 0f;
            shared.m_backstabBonus = 1f;
            shared.m_damages = new HitData.DamageTypes();
            shared.m_damagesPerLevel = new HitData.DamageTypes();
            shared.m_attack = null;
            shared.m_secondaryAttack = null;

            // Sem defesa: o instrumento não bloqueia nem apara
            shared.m_blockPower = 0f;
            shared.m_blockPowerPerLevel = 0f;
            shared.m_deflectionForce = 0f;
            shared.m_deflectionForcePerLevel = 0f;
            shared.m_timedBlockBonus = 1f;

            // Sem lentidão (a espada base traz um pouco)
            shared.m_movementModifier = 0f;

            // O instrumento só se desgasta ao conjurar (ver BardBonuses), nunca por bloquear ou bater
            shared.m_useDurabilityDrain = 0f;
            shared.m_durabilityDrain = 0f;

            if (upgradeable)
            {
                shared.m_maxQuality = MaxQuality;
                shared.m_useDurability = true;
                shared.m_canBeReparied = true;
                shared.m_maxDurability = BaseDurability;
                shared.m_durabilityPerLevel = DurabilityPerQuality;
            }
            else
            {
                shared.m_maxQuality = 1;
                shared.m_useDurability = false;
            }
        }
    }
}
