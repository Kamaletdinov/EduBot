using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Типы тайлов на карте
/// </summary>
public enum TileType
{
    Common,     // common_tile  — обычный тайл, можно ходить
    Obstacle,   // obstacle_tile — препятствие (стул, стол, шкаф, стена)
    End,        // end_tile      — финишный тайл (цель уровня)
    Robot       // robot_tile    — тайл, на котором стоит робот
}

/// <summary>
/// Данные одного тайла карты
/// </summary>
public class TileData
{
    public Vector2Int GridPosition;   // позиция в сетке (колонка, строка)
    public Vector3    WorldPosition;  // центр тайла в мировых координатах
    public TileType   Type;
    public GameObject TileObject;     // ссылка на GameObject тайла

    public bool IsWalkable => Type == TileType.Common || Type == TileType.End;

    public override string ToString() =>
        $"[{GridPosition.x},{GridPosition.y}] {Type}";
}

/// <summary>
/// Строит карту тайлов в реальном времени, опрашивая теги объектов на сцене.
/// Добавьте этот компонент на любой пустой GameObject (например, "MapManager").
/// </summary>
public class TileMapManager : MonoBehaviour
{
    [Header("Настройки сетки")]
    [Tooltip("Размер одного тайла по осям X и Z (в Unity-единицах)")]
    public float TileSize = 1f;

    [Header("Обновление карты")]
    [Tooltip("Пересчитывать карту каждые N секунд (0 = только при старте)")]
    public float RefreshInterval = 0f;

    // ===================== Публичный доступ к карте =====================

    /// <summary>Все тайлы: ключ — (col, row) в сетке</summary>
    public Dictionary<Vector2Int, TileData> Map { get; private set; } = new();

    /// <summary>Текущая позиция робота в сетке</summary>
    public Vector2Int RobotGridPosition { get; private set; }

    /// <summary>GameObject робота (тайл с тегом robot_tile)</summary>
    public GameObject RobotTileObject { get; private set; }

    // ===================== Приватные поля =====================

    private float _timer;

    /// <summary>Смещение мировых координат относительно стартовой позиции робота.
    /// Устанавливается один раз при первом BuildMap() и больше не меняется.</summary>
    private Vector2Int _originOffset;
    private bool       _originSet = false;

    // Константы тегов — совпадают с тем, что вы задаёте в Unity
    private const string TAG_COMMON   = "common_tile";
    private const string TAG_OBSTACLE = "obstacle_tile";
    private const string TAG_END      = "end_tile";
    private const string TAG_ROBOT    = "robot_tile";

    // ===================== Unity lifecycle =====================

    private void Start()
    {
        BuildMap();
    }

    private void Update()
    {
        if (RefreshInterval <= 0f) return;

        _timer += Time.deltaTime;
        if (_timer >= RefreshInterval)
        {
            _timer = 0f;
            BuildMap();
        }
    }

    // ===================== Основная логика =====================

    /// <summary>
    /// Сканирует все объекты на сцене с нужными тегами и пересобирает карту.
    /// Начало координат (0,0) — стартовая позиция робота, фиксируется один раз.
    /// </summary>
    public void BuildMap()
    {
        Map.Clear();

        CollectTiles(TAG_COMMON,   TileType.Common);
        CollectTiles(TAG_OBSTACLE, TileType.Obstacle);
        CollectTiles(TAG_END,      TileType.End);
        CollectTiles(TAG_ROBOT,    TileType.Robot);

        // Фиксируем origin один раз — по стартовой позиции робота
        if (!_originSet && RobotTileObject != null)
        {
            _originOffset = RobotGridPosition; // raw grid без смещения
            _originSet    = true;
            Debug.Log($"[TileMapManager] Origin зафиксирован: raw {_originOffset} → (0,0)");
        }

        // Пересчитываем все GridPosition относительно фиксированного origin
        if (_originSet)
        {
            var rebased = new Dictionary<Vector2Int, TileData>();
            foreach (var kv in Map)
            {
                Vector2Int newGrid = kv.Key - _originOffset;
                kv.Value.GridPosition = newGrid;
                rebased[newGrid] = kv.Value;
            }
            Map = rebased;
            RobotGridPosition = RobotGridPosition - _originOffset;
        }

        Debug.Log($"[TileMapManager] Карта построена: {Map.Count} тайлов. " +
                  $"Робот на {RobotGridPosition}.");

        PrintMapToConsole();
    }

    private void CollectTiles(string tag, TileType type)
    {
        GameObject[] objects;

        try
        {
            objects = GameObject.FindGameObjectsWithTag(tag);
        }
        catch (UnityException)
        {
            // Тег не добавлен в проект — предупреждаем и пропускаем
            Debug.LogWarning($"[TileMapManager] Тег «{tag}» не найден в Project Settings → Tags. " +
                             $"Добавьте его вручную.");
            return;
        }

        foreach (var go in objects)
        {
            Vector3    world = go.transform.position;
            Vector2Int grid  = WorldToGrid(world); // raw grid, смещение применим позже

            var data = new TileData
            {
                GridPosition  = grid,
                WorldPosition = world,
                Type          = type,
                TileObject    = go
            };

            // Если несколько объектов попали в одну ячейку — побеждает более «важный» тип
            if (Map.TryGetValue(grid, out var existing))
            {
                if ((int)type > (int)existing.Type)   // Robot > End > Obstacle > Common
                    Map[grid] = data;
            }
            else
            {
                Map[grid] = data;
            }

            if (type == TileType.Robot)
            {
                RobotGridPosition = grid;
                RobotTileObject   = go;
            }
        }
    }

    // ===================== Вспомогательные методы =====================

    /// <summary>Переводит мировые координаты в координаты сетки.</summary>
    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        int col = Mathf.RoundToInt(worldPos.x / TileSize);
        int row = Mathf.RoundToInt(worldPos.z / TileSize);
        return new Vector2Int(col, row);
    }

    /// <summary>Переводит координаты сетки в центр тайла в мировом пространстве.</summary>
    public Vector3 GridToWorld(Vector2Int grid, float y = 0f)
    {
        return new Vector3(grid.x * TileSize, y, grid.y * TileSize);
    }

    /// <summary>Возвращает данные тайла по координатам сетки (null, если нет тайла).</summary>
    public TileData GetTile(Vector2Int grid)
    {
        Map.TryGetValue(grid, out var tile);
        return tile;
    }

    /// <summary>Возвращает данные тайла по мировым координатам.</summary>
    public TileData GetTile(Vector3 worldPos) => GetTile(WorldToGrid(worldPos));

    /// <summary>Можно ли роботу встать на указанный тайл?</summary>
    public bool IsWalkable(Vector2Int grid)
    {
        var tile = GetTile(grid);
        return tile != null && tile.IsWalkable;
    }

    /// <summary>Возвращает всех соседей тайла (4 стороны) без диагоналей.</summary>
    public List<TileData> GetNeighbors(Vector2Int grid)
    {
        var result = new List<TileData>(4);
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach (var d in dirs)
        {
            var neighbor = GetTile(grid + d);
            if (neighbor != null) result.Add(neighbor);
        }
        return result;
    }

    // ===================== Отладка / вывод в консоль =====================

    [ContextMenu("Вывести карту в консоль")]
    public void PrintMapToConsole()
    {
        if (Map == null || Map.Count == 0)
        {
            Debug.Log("[TileMapManager] Карта пуста.");
            return;
        }

        // Границы сетки
        int minCol = int.MaxValue, maxCol = int.MinValue;
        int minRow = int.MaxValue, maxRow = int.MinValue;

        foreach (var grid in Map.Keys)
        {
            if (grid.x < minCol) minCol = grid.x;
            if (grid.x > maxCol) maxCol = grid.x;
            if (grid.y < minRow) minRow = grid.y;
            if (grid.y > maxRow) maxRow = grid.y;
        }

        // Визуальная сетка символами
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"[TileMapManager] Карта {maxCol - minCol + 1}x{maxRow - minRow + 1} " +
                      $"(col {minCol}..{maxCol}, row {minRow}..{maxRow}):");
        sb.AppendLine("  [ C=common  O=obstacle  E=end  R=robot  .=пусто ]");
        sb.AppendLine();

        for (int row = maxRow; row >= minRow; row--)
        {
            sb.Append($"row {row,3} | ");
            for (int col = minCol; col <= maxCol; col++)
            {
                char symbol = '.';
                if (Map.TryGetValue(new Vector2Int(col, row), out var tile))
                {
                    symbol = tile.Type switch
                    {
                        TileType.Common   => 'C',
                        TileType.Obstacle => 'O',
                        TileType.End      => 'E',
                        TileType.Robot    => 'R',
                        _                 => '?'
                    };
                }
                sb.Append(symbol);
                sb.Append(' ');
            }
            sb.AppendLine();
        }

        // Нижняя шапка с номерами колонок
        sb.Append("         ");
        for (int col = minCol; col <= maxCol; col++)
            sb.Append($"{col % 10} ");
        sb.AppendLine($"\n         col {minCol}..{maxCol}");

        Debug.Log(sb.ToString());

        // Детальный список — по одному Debug.Log на каждый тип, чтобы консоль не обрезала
        foreach (TileType tileType in System.Enum.GetValues(typeof(TileType)))
        {
            var detail = new System.Text.StringBuilder();
            detail.AppendLine($"[TileMapManager] Тип: {tileType}");

            bool any = false;
            foreach (var kv in Map.Values)
            {
                if (kv.Type != tileType) continue;
                detail.AppendLine($"  grid({kv.GridPosition.x,3},{kv.GridPosition.y,3}) | " +
                                  $"world({kv.WorldPosition.x:F1}, {kv.WorldPosition.z:F1}) | " +
                                  $"obj: {kv.TileObject.name}");
                any = true;
            }

            if (any) Debug.Log(detail.ToString());
        }
    }

    // ===================== Отладочная визуализация =====================

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (Map == null || Map.Count == 0) return;

        foreach (var kv in Map.Values)
        {
            Gizmos.color = kv.Type switch
            {
                TileType.Common   => new Color(0f,  1f,  0f,  0.25f),
                TileType.Obstacle => new Color(1f,  0f,  0f,  0.35f),
                TileType.End      => new Color(0f,  0.5f,1f,  0.45f),
                TileType.Robot    => new Color(1f,  1f,  0f,  0.55f),
                _                 => Color.white
            };

            Vector3 center = kv.WorldPosition + Vector3.up * 0.05f;
            Gizmos.DrawCube(center, new Vector3(TileSize * 0.9f, 0.02f, TileSize * 0.9f));
        }
    }
#endif
}