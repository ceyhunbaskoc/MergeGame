using System.Collections.Generic;
using Core.Discovery;
using Core.GridSystem;
using Core.Services;
using Data;

namespace Order
{
    public interface IOrderSelectionStrategy
    {
        bool TrySelectItem(OrderSelectionContext context, out ItemIdentifier selectedItem, out bool isChallenge);
    }

    public class OrderWaveState
    {
        public int RemainingBudget;
        public int ChallengeItemCount;
        public readonly HashSet<ItemIdentifier> ItemsInEarlierOrders = new HashSet<ItemIdentifier>();

        public OrderWaveState(int budget)
        {
            RemainingBudget = budget;
        }
    }

    public class OrderSelectionContext
    {
        public List<ItemDefinitionSO> AvailableItems;
        public IReadOnlyItemDiscovery Discovery;
        public IBoardInventoryProvider BoardInventory;
        public OrderWaveState Wave;
        public IReadOnlyDictionary<ItemIdentifier, int> CurrentOrderItems;
        public int MaxItemCost;
        public bool EasyItemsOnly;
    }
}
