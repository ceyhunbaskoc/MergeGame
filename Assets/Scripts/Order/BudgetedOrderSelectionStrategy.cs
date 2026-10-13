using System.Collections.Generic;
using Core.GridSystem;
using Core.Services;
using Data.Orders;
using UnityEngine;

namespace Order
{
    public class BudgetedOrderSelectionStrategy : IOrderSelectionStrategy
    {
        private readonly struct Candidate
        {
            public readonly ItemIdentifier Item;
            public readonly float Weight;
            public readonly bool IsChallenge;

            public Candidate(ItemIdentifier item, float weight, bool isChallenge)
            {
                Item = item;
                Weight = weight;
                IsChallenge = isChallenge;
            }
        }

        private readonly OrderDifficultySettingsSO _settings;
        private readonly List<Candidate> _candidates = new List<Candidate>();

        public BudgetedOrderSelectionStrategy(OrderDifficultySettingsSO settings)
        {
            _settings = settings;
        }

        public bool TrySelectItem(OrderSelectionContext context, out ItemIdentifier selectedItem, out bool isChallenge)
        {
            if (TrySelect(context, respectChallengeLimit: true, out selectedItem, out isChallenge)) return true;
            return TrySelect(context, respectChallengeLimit: false, out selectedItem, out isChallenge);
        }

        private bool TrySelect(OrderSelectionContext context, bool respectChallengeLimit, out ItemIdentifier selectedItem, out bool isChallenge)
        {
            _candidates.Clear();
            float totalWeight = 0f;
            bool challengeLimitReached = context.Wave.ChallengeItemCount >= _settings.MaxChallengeItemsPerWave;

            foreach (var itemDef in context.AvailableItems)
            {
                int highestDiscovered = context.Discovery.GetMaxUnlockedLevelFor(itemDef.Id);

                foreach (var offsetWeight in _settings.LevelOffsetWeights)
                {
                    if (offsetWeight.Weight <= 0f) continue;

                    int level = highestDiscovered + offsetWeight.Offset;
                    if (level < 1 || level > itemDef.MaxLevel) continue;

                    ItemIdentifier item = new ItemIdentifier(itemDef.Id, level);
                    if (!IsAllowed(context, item)) continue;

                    bool isChallengeItem = !context.EasyItemsOnly && offsetWeight.Offset >= 0;
                    if (isChallengeItem && respectChallengeLimit && challengeLimitReached) continue;

                    _candidates.Add(new Candidate(item, offsetWeight.Weight, isChallengeItem));
                    totalWeight += offsetWeight.Weight;
                }
            }

            if (_candidates.Count == 0)
            {
                selectedItem = default;
                isChallenge = false;
                return false;
            }

            Candidate picked = SelectRandomWeighted(totalWeight);
            selectedItem = picked.Item;
            isChallenge = picked.IsChallenge;
            return true;
        }

        private bool IsAllowed(OrderSelectionContext context, ItemIdentifier item)
        {
            if (OrderDifficultySettingsSO.GetItemCost(item.Level) > context.MaxItemCost) return false;
            if (context.Wave.ItemsInEarlierOrders.Contains(item)) return false;

            context.CurrentOrderItems.TryGetValue(item, out int countInOrder);
            if (countInOrder >= _settings.MaxSameItemPerOrder) return false;

            if (context.EasyItemsOnly && !IsReachableFromBoard(context.BoardInventory, item, countInOrder + 1)) return false;

            return true;
        }

        private static bool IsReachableFromBoard(IBoardInventoryProvider boardInventory, ItemIdentifier item, int requiredCount)
        {
            if (boardInventory == null) return false;
            if (boardInventory.GetItemCountOnBoard(item) >= requiredCount) return true;
            if (item.Level <= 1) return false;

            ItemIdentifier mergeSource = new ItemIdentifier(item.Id, item.Level - 1);
            return boardInventory.GetItemCountOnBoard(mergeSource) >= requiredCount * 2;
        }

        private Candidate SelectRandomWeighted(float totalWeight)
        {
            float randomValue = Random.Range(0f, totalWeight);
            float cumulativeWeight = 0f;

            foreach (var candidate in _candidates)
            {
                cumulativeWeight += candidate.Weight;
                if (randomValue <= cumulativeWeight) return candidate;
            }

            return _candidates[_candidates.Count - 1];
        }
    }
}
