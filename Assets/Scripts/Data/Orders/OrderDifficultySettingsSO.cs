using System;
using System.Collections.Generic;
using UnityEngine;

namespace Data.Orders
{
    [Serializable]
    public struct OrderLevelOffsetWeight
    {
        [Tooltip("Requested level relative to the highest level the player has discovered in that chain. 0 = highest, -1 = one below, +1 = not yet discovered.")]
        public int Offset;
        public float Weight;
    }

    [CreateAssetMenu(fileName = "OrderDifficultySettings", menuName = "GameData/Orders/OrderDifficultySettings")]
    public class OrderDifficultySettingsSO : ScriptableObject
    {
        [Header("Wave Budget")]
        [Tooltip("Measured in level 1 items: a level L item costs 2^(L-1).")]
        [SerializeField, Min(1)] private int _baseWaveBudget = 30;
        [SerializeField, Min(0)] private int _waveBudgetPerPlayerLevel = 10;
        [Tooltip("The most a single requested item may cost, as a share of the whole wave budget.")]
        [SerializeField, Range(0.1f, 1f)] private float _maxSingleItemBudgetShare = 0.5f;

        [Header("Level Selection")]
        [SerializeField] private List<OrderLevelOffsetWeight> _levelOffsetWeights = new List<OrderLevelOffsetWeight>
        {
            new OrderLevelOffsetWeight { Offset = -4, Weight = 8f },
            new OrderLevelOffsetWeight { Offset = -3, Weight = 16f },
            new OrderLevelOffsetWeight { Offset = -2, Weight = 30f },
            new OrderLevelOffsetWeight { Offset = -1, Weight = 28f },
            new OrderLevelOffsetWeight { Offset = 0, Weight = 12f },
            new OrderLevelOffsetWeight { Offset = 1, Weight = 6f },
        };
        [Tooltip("Items at or above the highest discovered level (offset >= 0) allowed per wave.")]
        [SerializeField, Min(0)] private int _maxChallengeItemsPerWave = 1;

        [Header("Variety")]
        [SerializeField, Min(1)] private int _minItemsPerOrder = 1;
        [SerializeField, Min(1)] private int _maxItemsPerOrder = 3;
        [SerializeField, Min(1)] private int _maxSameItemPerOrder = 2;
        [Tooltip("First order of every wave asks for items already on the board, or one merge away.")]
        [SerializeField] private bool _guaranteeEasyOrder = true;

        public IReadOnlyList<OrderLevelOffsetWeight> LevelOffsetWeights => _levelOffsetWeights;
        public int MaxChallengeItemsPerWave => _maxChallengeItemsPerWave;
        public int MaxSameItemPerOrder => _maxSameItemPerOrder;
        public bool GuaranteeEasyOrder => _guaranteeEasyOrder;

        public int GetWaveBudget(int playerLevel)
        {
            return _baseWaveBudget + _waveBudgetPerPlayerLevel * Mathf.Max(0, playerLevel - 1);
        }

        public int GetMaxSingleItemCost(int waveBudget)
        {
            return Mathf.Max(1, Mathf.FloorToInt(waveBudget * _maxSingleItemBudgetShare));
        }

        public int GetRandomItemCountPerOrder()
        {
            return UnityEngine.Random.Range(_minItemsPerOrder, Mathf.Max(_minItemsPerOrder, _maxItemsPerOrder) + 1);
        }

        public static int GetItemCost(int level)
        {
            return 1 << (Mathf.Max(1, level) - 1);
        }
    }
}
