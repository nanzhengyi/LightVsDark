namespace GameLogic
{
    /// <summary>
    /// 地形类型。
    /// </summary>
    public enum TerrainType
    {
        Plain,      // 平原 — 默认，无特殊效果
        Obstacle,   // 障碍 — 不可通行
        Water,      // 水域 — 移动消耗+1
        Forest,     // 森林 — 防御+2
        Mountain,   // 山地 — 攻击+2，移动消耗+1
        Campfire,   // 篝火 — 回合结束恢复HP
        Altar,      // 圣坛 — 获得临时Buff
        Trap,       // 陷阱 — 触发Debuff
        Resource,   // 资源点 — 获得道具/升级
        Event,      // 事件点 — 触发随机事件
    }

    /// <summary>
    /// 格子事件ID（>= 10000，1~9999 为框架保留）。
    /// </summary>
    public static class GridEventDef
    {
        public const int OnCellClicked = 10001;             // 格子被点击 (int x, int y)
        public const int OnCellHovered = 10002;             // 格子悬停 (int x, int y)
        public const int OnUnitEnterCell = 10003;           // 单位进入格子 (int unitId, int x, int y)
        public const int OnUnitLeaveCell = 10004;           // 单位离开格子 (int unitId, int x, int y)
        public const int OnGridHighlightChanged = 10005;    // 高亮区域变化
        public const int OnGridCreated = 10006;             // 网格创建完成
    }

    /// <summary>
    /// 格子高亮类型。
    /// </summary>
    public enum CellHighlightType
    {
        None,       // 无高亮
        MoveRange,  // 移动范围（蓝色）
        AttackRange,// 攻击范围（红色）
        SkillRange, // 技能范围（绿色）
        Selected,   // 选中（黄色）
        Path,       // 路径（亮蓝）
    }
}
