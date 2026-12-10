namespace CantigasDeValhalla.Items
{
    /// <summary>Os itens são cópias de uma espada de madeira: saem dano, defesa e lentidão.</summary>
    public static class ItemRules
    {
        public const int MaxQuality = 4;

        /// <summary>Durabilidade máxima na qualidade 1; cada melhoria soma DurabilityPerQuality</summary>
        public const float BaseDurability = 200f;

        public const float DurabilityPerQuality = 50f;

        // upgradeable: false no item que só toca e não se desgasta
        public static void Apply(ItemDrop.ItemData.SharedData shared, bool upgradeable)
        {
            shared.m_attackForce = 0f;
            shared.m_backstabBonus = 1f;
            shared.m_damages = new HitData.DamageTypes();
            shared.m_damagesPerLevel = new HitData.DamageTypes();
            shared.m_attack = null;
            shared.m_secondaryAttack = null;

            shared.m_blockPower = 0f;
            shared.m_blockPowerPerLevel = 0f;
            shared.m_deflectionForce = 0f;
            shared.m_deflectionForcePerLevel = 0f;
            shared.m_timedBlockBonus = 1f;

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
