using System;
using UnityEngine;

namespace SatisfyRings.Core
{
    /// <summary>
    /// Pure rules for bought boosts. They are counted apart from free charges, so the free-charge
    /// cap and "Reset progress" never take away something the player paid for.
    /// </summary>
    public static class BoostWallet
    {
        /// <summary>Stores can deliver one order several times; this many past orders are remembered.</summary>
        public const int RememberedOrders = 100;

        public static bool IsProcessed(SaveData data, string orderId) =>
            Array.IndexOf(data.ProcessedOrders, orderId) >= 0;

        /// <summary>Adds a paid pack once per order. Returns false if the order was already added.</summary>
        public static bool TryGrant(SaveData data, string orderId, BoostPack pack, int quantity)
        {
            if (pack == null || string.IsNullOrEmpty(orderId) || quantity <= 0 || IsProcessed(data, orderId)) return false;
            data.BoughtRemoves += pack.Removes * quantity;
            data.BoughtShakes += pack.Shakes * quantity;
            data.SecondChances += pack.SecondChances * quantity;

            int kept = Mathf.Min(data.ProcessedOrders.Length, RememberedOrders - 1);
            var orders = new string[kept + 1];
            Array.Copy(data.ProcessedOrders, data.ProcessedOrders.Length - kept, orders, 0, kept);
            orders[kept] = orderId;
            data.ProcessedOrders = orders;
            return true;
        }

        public static bool TrySpendRemove(SaveData data)
        {
            if (data.RemoveCharges > 0) data.RemoveCharges--;
            else if (data.BoughtRemoves > 0) data.BoughtRemoves--;
            else return false;
            return true;
        }

        public static bool TrySpendShake(SaveData data)
        {
            if (data.BoughtShakes <= 0) return false;
            data.BoughtShakes--;
            return true;
        }

        public static bool TrySpendSecondChance(SaveData data)
        {
            if (data.SecondChances <= 0) return false;
            data.SecondChances--;
            return true;
        }

        public static void CopyPurchases(SaveData from, SaveData to)
        {
            to.BoughtRemoves = from.BoughtRemoves;
            to.BoughtShakes = from.BoughtShakes;
            to.SecondChances = from.SecondChances;
            to.ProcessedOrders = from.ProcessedOrders;
        }

        public static void Normalize(SaveData data)
        {
            data.BoughtRemoves = Mathf.Max(0, data.BoughtRemoves);
            data.BoughtShakes = Mathf.Max(0, data.BoughtShakes);
            data.SecondChances = Mathf.Max(0, data.SecondChances);
            data.ProcessedOrders ??= Array.Empty<string>();
        }
    }
}
