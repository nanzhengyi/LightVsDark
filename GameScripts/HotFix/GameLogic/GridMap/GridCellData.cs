using System.Runtime.CompilerServices;
using UnityEngine;

namespace GameLogic
{
    /// <summary>
    /// 单个格子数据（值类型，避免GC）。
    /// </summary>
    public struct GridCellData
    {
        public int X;
        public int Y;
        public Vector3 WorldPos;     // 格子中心世界坐标
        public TerrainType Terrain;
        public bool IsWalkable;      // 是否可行走
        public int UnitId;           // 占据的单位ID（-1 = 无）
        public int MoveCost;         // 移动消耗
        public int DefenseBonus;     // 防御加成
        public int AttackBonus;      // 攻击加成

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsOccupied => UnitId >= 0;

        public override string ToString()
        {
            return $"({X},{Y}) {Terrain} Walkable={IsWalkable} UnitId={UnitId}";
        }
    }

    /// <summary>
    /// 格子高亮数据（MemoryPool 复用）。
    /// </summary>
    public class CellHighlightInfo : IMemory
    {
        public int X;
        public int Y;
        public CellHighlightType HighlightType;

        public void Clear()
        {
            X = 0;
            Y = 0;
            HighlightType = CellHighlightType.None;
        }
    }

    /// <summary>
    /// 地形静态配置数据。
    /// </summary>
    public static class TerrainConfig
    {
        public static TerrainData GetData(TerrainType type)
        {
            return type switch
            {
                TerrainType.Plain    => new TerrainData(true, 1, 0, 0),
                TerrainType.Obstacle => new TerrainData(false, 99, 0, 0),
                TerrainType.Water    => new TerrainData(true, 2, 0, 0),
                TerrainType.Forest   => new TerrainData(true, 1, 2, 0),
                TerrainType.Mountain => new TerrainData(true, 2, 0, 2),
                TerrainType.Campfire => new TerrainData(true, 1, 0, 0),
                TerrainType.Altar    => new TerrainData(true, 1, 0, 0),
                TerrainType.Trap     => new TerrainData(true, 1, 0, 0),
                TerrainType.Resource => new TerrainData(true, 1, 0, 0),
                TerrainType.Event    => new TerrainData(true, 1, 0, 0),
                _ => new TerrainData(true, 1, 0, 0),
            };
        }
    }

    public readonly struct TerrainData
    {
        public readonly bool Walkable;
        public readonly int MoveCost;
        public readonly int DefenseBonus;
        public readonly int AttackBonus;

        public TerrainData(bool walkable, int moveCost, int defenseBonus, int attackBonus)
        {
            Walkable = walkable;
            MoveCost = moveCost;
            DefenseBonus = defenseBonus;
            AttackBonus = attackBonus;
        }
    }
}
