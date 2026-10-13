using System.Collections.Generic;
using Core.Discovery;
using Core.GridSystem;
using Core.LevelSystem;
using Core.Services;
using Data;
using Data.Orders;
using UnityEngine;

namespace Order
{
    public class OrderGenerationService
    {
        private readonly IReadOnlyItemDiscovery _itemDiscovery;
        private readonly ItemDatabaseSO _itemDatabase;
        private readonly IOrderModifier _orderModifier;
        private readonly IBoardInventoryProvider _boardInventory;
        private readonly IOrderSelectionStrategy _selectionStrategy;
        private readonly IOrderPricingStrategy _pricingStrategy;
        private readonly IReadOnlyLevel _playerLevel;
        private readonly OrderDifficultySettingsSO _settings;

        public OrderGenerationService(
            IReadOnlyItemDiscovery itemDiscovery,
            ItemDatabaseSO itemDatabase,
            IOrderModifier orderModifier,
            IBoardInventoryProvider boardInventory,
            IOrderSelectionStrategy selectionStrategy,
            IOrderPricingStrategy pricingStrategy,
            IReadOnlyLevel playerLevel,
            OrderDifficultySettingsSO settings)
        {
            _itemDiscovery = itemDiscovery;
            _itemDatabase = itemDatabase;
            _orderModifier = orderModifier;
            _boardInventory = boardInventory;
            _selectionStrategy = selectionStrategy;
            _pricingStrategy = pricingStrategy;
            _playerLevel = playerLevel;
            _settings = settings;
        }

        public void GenerateWave(int orderCount)
        {
            List<ItemDefinitionSO> availableItems = GetAvailableItems();
            if (availableItems.Count == 0 || orderCount <= 0) return;

            int waveBudget = _settings.GetWaveBudget(_playerLevel.CurrentLevel);
            int maxSingleItemCost = _settings.GetMaxSingleItemCost(waveBudget);
            OrderWaveState wave = new OrderWaveState(waveBudget);
            int createdOrders = 0;

            for (int i = 0; i < orderCount; i++)
            {
                int orderBudget = Mathf.Max(1, wave.RemainingBudget / (orderCount - i));
                bool isEasyOrder = i == 0 && _settings.GuaranteeEasyOrder;
                bool mustCreate = createdOrders == 0;

                if (TryGenerateOrder(availableItems, wave, orderBudget, maxSingleItemCost, isEasyOrder, mustCreate))
                {
                    createdOrders++;
                }
            }
        }

        private bool TryGenerateOrder(
            List<ItemDefinitionSO> availableItems,
            OrderWaveState wave,
            int orderBudget,
            int maxSingleItemCost,
            bool isEasyOrder,
            bool mustCreate)
        {
            Dictionary<ItemIdentifier, int> newOrderItems = new Dictionary<ItemIdentifier, int>();
            OrderSelectionContext context = new OrderSelectionContext
            {
                AvailableItems = availableItems,
                Discovery = _itemDiscovery,
                BoardInventory = _boardInventory,
                Wave = wave,
                CurrentOrderItems = newOrderItems,
                EasyItemsOnly = isEasyOrder
            };

            int spentInOrder = 0;
            int totalOrderValue = 0;
            int itemCount = _settings.GetRandomItemCountPerOrder();

            for (int i = 0; i < itemCount; i++)
            {
                context.MaxItemCost = Mathf.Min(maxSingleItemCost, orderBudget - spentInOrder);

                ItemIdentifier selectedItem;
                bool isChallenge;
                bool picked = newOrderItems.Count == 0
                    ? TrySelectFirstItem(context, maxSingleItemCost, mustCreate, out selectedItem, out isChallenge)
                    : _selectionStrategy.TrySelectItem(context, out selectedItem, out isChallenge);

                if (!picked) break;

                int cost = OrderDifficultySettingsSO.GetItemCost(selectedItem.Level);
                spentInOrder += cost;
                wave.RemainingBudget -= cost;
                if (isChallenge) wave.ChallengeItemCount++;

                if (newOrderItems.ContainsKey(selectedItem)) newOrderItems[selectedItem]++;
                else newOrderItems[selectedItem] = 1;

                totalOrderValue += _pricingStrategy.CalculateReward(3, selectedItem.Level);
            }

            if (newOrderItems.Count == 0) return false;

            foreach (var item in newOrderItems.Keys)
            {
                wave.ItemsInEarlierOrders.Add(item);
            }

            int finalReward = Mathf.RoundToInt(totalOrderValue * Random.Range(0.9f, 1.1f));
            OrderModel newOrder = new OrderModel(newOrderItems, finalReward);

            _orderModifier.TryCreateOrder(newOrder);
            return true;
        }

        // Every order needs at least one item, so loosen the rules step by step instead of dropping it.
        private bool TrySelectFirstItem(OrderSelectionContext context, int maxSingleItemCost, bool mustCreate, out ItemIdentifier selectedItem, out bool isChallenge)
        {
            if (context.MaxItemCost >= 1 && _selectionStrategy.TrySelectItem(context, out selectedItem, out isChallenge)) return true;

            if (context.EasyItemsOnly)
            {
                context.EasyItemsOnly = false;
                if (context.MaxItemCost >= 1 && _selectionStrategy.TrySelectItem(context, out selectedItem, out isChallenge)) return true;
            }

            context.MaxItemCost = maxSingleItemCost;
            if (_selectionStrategy.TrySelectItem(context, out selectedItem, out isChallenge)) return true;

            // A wave with no orders would never complete, so the first order ignores the budget as a last resort.
            if (mustCreate)
            {
                context.MaxItemCost = int.MaxValue;
                return _selectionStrategy.TrySelectItem(context, out selectedItem, out isChallenge);
            }

            return false;
        }

        private List<ItemDefinitionSO> GetAvailableItems()
        {
            var availableItems = new List<ItemDefinitionSO>();
            foreach (var item in _itemDatabase.NormalItems)
            {
                if (_itemDiscovery.IsItemUnlocked(item.Id, 1)) availableItems.Add(item);
            }
            return availableItems;
        }
    }
}
