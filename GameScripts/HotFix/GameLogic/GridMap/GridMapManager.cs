using System;
using System.Collections.Generic;
using TEngine;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GameLogic
{
    /// <summary>
    /// 网格地图管理器 — 负责 16x16 网格生成、地形放置、格子查询/更新。
    /// </summary>
    public class GridMapManager : Singleton<GridMapManager>
    {
        public const int GRID_SIZE_X = 16;
        public const int GRID_SIZE_Y = 16;
        public const float CELL_SIZE = 1f;

        private GridCellData[,] _grid;
        private int _seed;

        /// <summary>原始网格数据（只读）。</summary>
        public GridCellData[,] Grid => _grid;

        /// <summary>生成时使用的随机种子。</summary>
        public int Seed => _seed;

        /// <summary>网格尺寸。</summary>
        public Vector2Int GridSize => new Vector2Int(GRID_SIZE_X, GRID_SIZE_Y);

        protected override void OnInit()
        {
            _grid = new GridCellData[GRID_SIZE_X, GRID_SIZE_Y];
            Log.Info("[GridMapManager] GridMapManager 初始化完毕");
        }

        #region --- 地图生成 ---

        /// <summary>
        /// 生成 16x16 地图。
        /// </summary>
        /// <param name="seed">随机种子，-1 表示使用当前时间。</param>
        public void GenerateMap(int seed = -1)
        {
            _seed = seed >= 0 ? seed : Environment.TickCount;
            Random.InitState(_seed);

            // 1. 全填 Plain
            FillAll(TerrainType.Plain);

            // 2. 地形簇生成
            PlaceClusters(TerrainType.Obstacle, clusterCount: 6, minSize: 2, maxSize: 4);
            PlaceClusters(TerrainType.Forest,   clusterCount: 5, minSize: 2, maxSize: 4);
            PlaceClusters(TerrainType.Water,    clusterCount: 4, minSize: 2, maxSize: 3);
            PlaceClusters(TerrainType.Mountain, clusterCount: 3, minSize: 2, maxSize: 3);

            // 3. 特殊点放置
            PlaceSpecials(TerrainType.Campfire, count: 2);
            PlaceSpecials(TerrainType.Altar,    count: 1);
            PlaceSpecials(TerrainType.Trap,     count: 3);
            PlaceSpecials(TerrainType.Resource, count: 3);
            PlaceSpecials(TerrainType.Event,    count: 2);

            // 4. 中心安全区（5,5~10,10 范围内确保通行）
            EnsurePassableZone(5, 5, 6, 6);

            // 5. 刷新所有格子数据
            RefreshAllCellData();

            // 6. 发送网格创建完成事件
            GameEvent.Send(GridEventDef.OnGridCreated, GRID_SIZE_X, GRID_SIZE_Y);

            Log.Info($"[GridMapManager] 地图生成完成: {GRID_SIZE_X}x{GRID_SIZE_Y}, Seed={_seed}");
        }

        /// <summary>全填为指定地形。</summary>
        private void FillAll(TerrainType terrain)
        {
            for (int x = 0; x < GRID_SIZE_X; x++)
            {
                for (int y = 0; y < GRID_SIZE_Y; y++)
                {
                    _grid[x, y] = CreateCellData(x, y, terrain);
                }
            }
        }

        /// <summary>创建单个格子数据。</summary>
        private GridCellData CreateCellData(int x, int y, TerrainType terrain)
        {
            var config = TerrainConfig.GetData(terrain);
            return new GridCellData
            {
                X = x,
                Y = y,
                WorldPos = new Vector3(x * CELL_SIZE, 0, y * CELL_SIZE),
                Terrain = terrain,
                IsWalkable = config.Walkable,
                UnitId = -1,
                MoveCost = config.MoveCost,
                DefenseBonus = config.DefenseBonus,
                AttackBonus = config.AttackBonus,
            };
        }

        /// <summary>以簇状方式放置地形。</summary>
        private void PlaceClusters(TerrainType terrain, int clusterCount, int minSize, int maxSize)
        {
            for (int i = 0; i < clusterCount; i++)
            {
                // 随机簇中心
                int cx = Random.Range(1, GRID_SIZE_X - 1);
                int cy = Random.Range(1, GRID_SIZE_Y - 1);
                int radius = Random.Range(minSize, maxSize + 1);

                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        // 圆形范围 + 随机丢弃边缘
                        if (dx * dx + dy * dy > radius * radius) continue;
                        if (Random.value > 0.7f) continue;

                        int nx = cx + dx;
                        int ny = cy + dy;
                        if (!IsInBounds(nx, ny)) continue;

                        // 不覆盖已有的特殊地形
                        if (_grid[nx, ny].Terrain is TerrainType.Campfire or TerrainType.Altar
                            or TerrainType.Trap or TerrainType.Resource or TerrainType.Event)
                            continue;

                        _grid[nx, ny] = CreateCellData(nx, ny, terrain);
                    }
                }
            }
        }

        /// <summary>在随机可通行位置放置特殊点。</summary>
        private void PlaceSpecials(TerrainType terrain, int count)
        {
            var candidates = new List<Vector2Int>();
            for (int x = 0; x < GRID_SIZE_X; x++)
            {
                for (int y = 0; y < GRID_SIZE_Y; y++)
                {
                    if (_grid[x, y].Terrain == TerrainType.Plain)
                        candidates.Add(new Vector2Int(x, y));
                }
            }

            // 打乱后取前 count 个
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            int placed = 0;
            foreach (var pos in candidates)
            {
                if (placed >= count) break;

                // 特殊点之间至少距离 3 格
                bool tooClose = false;
                for (int x = 0; x < GRID_SIZE_X && !tooClose; x++)
                {
                    for (int y = 0; y < GRID_SIZE_Y && !tooClose; y++)
                    {
                        if (_grid[x, y].Terrain == terrain)
                        {
                            int dist = Mathf.Abs(x - pos.x) + Mathf.Abs(y - pos.y);
                            if (dist < 3) tooClose = true;
                        }
                    }
                }
                if (tooClose) continue;

                _grid[pos.x, pos.y] = CreateCellData(pos.x, pos.y, terrain);
                placed++;
            }
        }

        /// <summary>确保矩形区域内所有格子可通行（强行设为 Plain）。</summary>
        private void EnsurePassableZone(int xMin, int yMin, int xMax, int yMax)
        {
            for (int x = xMin; x <= xMax; x++)
            {
                for (int y = yMin; y <= yMax; y++)
                {
                    if (!IsInBounds(x, y)) continue;
                    _grid[x, y] = CreateCellData(x, y, TerrainType.Plain);
                }
            }
        }

        /// <summary>重新同步所有格子数据（地形属性回写）。</summary>
        private void RefreshAllCellData()
        {
            for (int x = 0; x < GRID_SIZE_X; x++)
            {
                for (int y = 0; y < GRID_SIZE_Y; y++)
                {
                    var cell = _grid[x, y];
                    var config = TerrainConfig.GetData(cell.Terrain);
                    cell.IsWalkable = config.Walkable;
                    cell.MoveCost = config.MoveCost;
                    cell.DefenseBonus = config.DefenseBonus;
                    cell.AttackBonus = config.AttackBonus;
                    _grid[x, y] = cell;
                }
            }
        }

        #endregion

        #region --- 格子查询 ---

        /// <summary>获取指定坐标的格子数据。</summary>
        public GridCellData GetCell(int x, int y)
        {
            if (!IsInBounds(x, y))
            {
                Log.Warning($"[GridMapManager] GetCell 越界: ({x},{y})");
                return default;
            }
            return _grid[x, y];
        }

        /// <summary>获取指定坐标的格子数据（安全 TryGet）。</summary>
        public bool TryGetCell(int x, int y, out GridCellData cell)
        {
            if (!IsInBounds(x, y))
            {
                cell = default;
                return false;
            }
            cell = _grid[x, y];
            return true;
        }

        /// <summary>判断坐标是否在网格范围内。</summary>
        public bool IsInBounds(int x, int y)
        {
            return x >= 0 && x < GRID_SIZE_X && y >= 0 && y < GRID_SIZE_Y;
        }

        /// <summary>指定格子是否可行走（范围内 + IsWalkable + 无单位占据）。</summary>
        public bool IsWalkable(int x, int y)
        {
            if (!IsInBounds(x, y)) return false;
            var cell = _grid[x, y];
            return cell.IsWalkable && cell.UnitId < 0;
        }

        /// <summary>获取指定地形类型的所有格子坐标。</summary>
        public List<Vector2Int> FindCellsByTerrain(TerrainType terrain)
        {
            var result = new List<Vector2Int>();
            for (int x = 0; x < GRID_SIZE_X; x++)
            {
                for (int y = 0; y < GRID_SIZE_Y; y++)
                {
                    if (_grid[x, y].Terrain == terrain)
                        result.Add(new Vector2Int(x, y));
                }
            }
            return result;
        }

        #endregion

        #region --- 格子更新 ---

        /// <summary>修改格子地形（会同步刷新属性）。</summary>
        public void SetTerrain(int x, int y, TerrainType terrain)
        {
            if (!IsInBounds(x, y)) return;
            _grid[x, y] = CreateCellData(x, y, terrain);
            RefreshCellData(x, y);
        }

        private void RefreshCellData(int x, int y)
        {
            var cell = _grid[x, y];
            var config = TerrainConfig.GetData(cell.Terrain);
            cell.IsWalkable = config.Walkable;
            cell.MoveCost = config.MoveCost;
            cell.DefenseBonus = config.DefenseBonus;
            cell.AttackBonus = config.AttackBonus;
            _grid[x, y] = cell;
        }

        /// <summary>设置单位占据。unitId = -1 表示解除占据。</summary>
        public void SetUnitOccupancy(int x, int y, int unitId)
        {
            if (!IsInBounds(x, y)) return;
            var cell = _grid[x, y];
            cell.UnitId = unitId;
            _grid[x, y] = cell;
        }

        #endregion

        #region --- 调试/可视化 ---

        /// <summary>打印当前网格地形到控制台。</summary>
        public void PrintGridToLog()
        {
            string[] lines = new string[GRID_SIZE_Y];
            for (int y = GRID_SIZE_Y - 1; y >= 0; y--)
            {
                char[] row = new char[GRID_SIZE_X];
                for (int x = 0; x < GRID_SIZE_X; x++)
                {
                    row[x] = _grid[x, y].Terrain switch
                    {
                        TerrainType.Plain    => '.',
                        TerrainType.Obstacle => '#',
                        TerrainType.Water    => '~',
                        TerrainType.Forest   => 'F',
                        TerrainType.Mountain => 'M',
                        TerrainType.Campfire => 'C',
                        TerrainType.Altar    => 'A',
                        TerrainType.Trap     => 'T',
                        TerrainType.Resource => 'R',
                        TerrainType.Event    => 'E',
                        _ => '?',
                    };
                }
                lines[GRID_SIZE_Y - 1 - y] = new string(row);
            }

            Log.Info($"[GridMapManager] Grid ({GRID_SIZE_X}x{GRID_SIZE_Y}) Seed={_seed}:\n" +
                     string.Join("\n", lines));
        }

        public override void Release()
        {
            base.Release();
            Log.Info("[GridMapManager] GridMapManager 已释放");
        }

        #endregion
    }
}
