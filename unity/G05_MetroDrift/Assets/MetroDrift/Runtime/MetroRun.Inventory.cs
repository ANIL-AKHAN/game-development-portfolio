using UnityEngine;

namespace MetroDrift
{
    public sealed partial class MetroRun
    {
        public int Chips, MagnetCoins, BonusChips, ShieldBlocks;
        public float[] Effects = new float[3];
        public int[] Pickups = new int[3];
        public int Score => (int)System.Math.Min(int.MaxValue, (long)Mathf.FloorToInt(Distance) + Chips * 10L + GrindBonusScore + PulseBonusScore + WallRideBonusScore + ManualBonusScore + CityTrickBonusScore + TransferBonusScore);
        public bool Shield => Effects[(int)PowerKind.Shield] > 0;

        public bool SelectPower(PowerKind power)
        {
            if (Phase != RunPhase.PowerChoice || (uint)power >= Effects.Length) return false;
            ActivatePower(power);
            ChoicesMade++;
            Phase = RunPhase.Running;
            Emit(MetroRunEventKind.PowerChosen, 1, (long)power);
            return true;
        }
        void ActivatePower(PowerKind power)
        {
            int index = (int)power;
            Effects[index] = power == PowerKind.Magnet ? Route.magnetSeconds :
                             power == PowerKind.Double ? Route.doubleSeconds : Route.shieldSeconds;
            Pickups[index]++;
        }

        private void CollectPickup(RouteItem item, Vector3 before, Vector3 after)
        {
            bool isCoin = item.kind == ItemKind.Coin;
            bool magnet = isCoin && Effects[0] > 0;
            float radius = magnet ? 1.45f : isCoin ? .37f : .40f;
            float vertical = magnet ? 1.6f : .65f;
            float center = item.y + .55f;
            if (!Swept(before, after,
                new Vector3(item.lane - radius, center - vertical, item.z - .55f),
                new Vector3(item.lane + radius, center + vertical, item.z + .55f))) return;

            item.collected = true;
            if (!isCoin)
            {
                ActivatePower(item.power);
                return;
            }
            CoinCollections++;
            int value = Effects[1] > 0 ? 2 : 1;
            Chips += value;
            Emit(MetroRunEventKind.Coin, value, item.instanceId);
            if (Effects[1] > 0) BonusChips++;
            if (magnet && Mathf.Abs(item.lane - X) > .4f) MagnetCoins++;
        }
    }
}
