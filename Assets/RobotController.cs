using System.Collections;
using UnityEngine;

/// <summary>
/// Результат выполнения команды движения
/// </summary>
public enum MoveResult
{
    Success,         // шаг выполнен
    BlockedByWall,   // выход за границы карты
    BlockedByObject, // препятствие (obstacle_tile)
    Finished         // робот достиг end_tile
}


public class RobotController : MonoBehaviour
{
    [Header("Ссылки")]
    public TileMapManager MapManager;

    [Header("Анимация движения")]
    [Tooltip("Скорость скольжения робота между тайлами (единиц/сек). 0 = мгновенно.")]
    public float MoveSpeed = 5f;

    [Header("Коррекция позиции")]
    [Tooltip("Смещение робота относительно центра тайла")]
    public Vector3 PositionOffset = Vector3.zero;

    // ── Направление взгляда робота (в координатах сетки) ──────────────────
    // Начальное направление — «вперёд» по оси Z (север на карте)
    private Vector2Int _facing = Vector2Int.up;

    // Флаг: идёт ли сейчас анимация (блокирует новые команды)
    public bool IsMoving { get; private set; } = false;

    // ── Колбэки для интерпретатора ────────────────────────────────────────
    /// <summary>Вызывается после каждого отдельного шага.</summary>
    public System.Action<MoveResult> OnStepDone;

    /// <summary>Вызывается после завершения всей команды (всех n шагов).</summary>
    public System.Action<MoveResult> OnCommandDone;

    // =====================================================================

    private void Start()
    {
        if (MapManager == null)
            MapManager = FindFirstObjectByType<TileMapManager>();

        if (MapManager == null)
            Debug.LogError("[RobotController] TileMapManager не найден на сцене!");
    }

    // =====================================================================
    //  ПУБЛИЧНЫЕ КОМАНДЫ  (вызывайте из интерпретатора или UI)
    // =====================================================================

    /// <summary>Движение вперёд на n шагов.</summary>
    public void MoveForward(int n) => StartCoroutine(ExecuteForward(n));

    /// <summary>Поворот налево на n раз (каждый раз на 90°).</summary>
    public void TurnLeft(int n)    => StartCoroutine(ExecuteTurn(n, -1));

    /// <summary>Поворот направо на n раз (каждый раз на 90°).</summary>
    public void TurnRight(int n)   => StartCoroutine(ExecuteTurn(n, +1));

    // =====================================================================
    //  КОРУТИНЫ
    // =====================================================================

    private IEnumerator ExecuteForward(int steps)
    {
        if (steps <= 0)
        {
            Debug.LogWarning("[RobotController] n должно быть > 0");
            OnCommandDone?.Invoke(MoveResult.Success);
            yield break;
        }

        while (IsMoving) yield return null;

        MoveResult lastResult = MoveResult.Success;

        for (int i = 0; i < steps; i++)
        {
            lastResult = TryStep();
            OnStepDone?.Invoke(lastResult);

            if (MoveSpeed > 0f)
                yield return StartCoroutine(AnimateMove());

            if (lastResult != MoveResult.Success)
            {
                Debug.Log($"[RobotController] Команда прервана на шаге {i + 1}/{steps}: {lastResult}");
                break;
            }
        }

        OnCommandDone?.Invoke(lastResult);
    }

    private IEnumerator ExecuteTurn(int steps, int delta)
    {
        if (steps <= 0)
        {
            Debug.LogWarning("[RobotController] n должно быть > 0");
            OnCommandDone?.Invoke(MoveResult.Success);
            yield break;
        }

        while (IsMoving) yield return null;

        for (int i = 0; i < steps; i++)
        {
            ApplyTurn(delta);

            // Небольшая пауза между поворотами, если их несколько
            if (MoveSpeed > 0f && steps > 1)
                yield return new WaitForSeconds(0.15f);
        }

        OnCommandDone?.Invoke(MoveResult.Success);
    }

    // =====================================================================
    //  ОСНОВНАЯ ЛОГИКА
    // =====================================================================

    /// <summary>Пытается сделать один шаг вперёд (в текущем направлении).</summary>
    private MoveResult TryStep()
    {
        Vector2Int target = Vector2Int.zero + _facing;

        // Проверяем, есть ли такой тайл вообще (граница карты)
        TileData targetTile = MapManager.GetTile(target);
        if (targetTile == null)
        {
            Debug.Log($"[RobotController] Выход за границу карты: {target}");
            return MoveResult.BlockedByWall;
        }

        // Проверяем препятствие
        if (targetTile.Type == TileType.Obstacle)
        {
            Debug.Log($"[RobotController] Препятствие на {target}: {targetTile.TileObject.name}");
            return MoveResult.BlockedByObject;
        }

        // Центр тайла: X и Z от тайла, Y оставляем от робота
        Bounds  tileBounds  = GetTileBounds(targetTile.TileObject);
        Vector3 destination = new Vector3(
            tileBounds.center.x,
            transform.position.y,
            tileBounds.center.z
        ) + PositionOffset;

        transform.position = destination;

        // Меняем теги и пересчитываем карту
        UpdateTileTag(Vector2Int.zero, "common_tile");
        UpdateTileTag(target,          "robot_tile");
        MapManager.BuildMap();

        MoveResult result = (targetTile.Type == TileType.End)
            ? MoveResult.Finished
            : MoveResult.Success;

        if (result == MoveResult.Finished)
            Debug.Log("[RobotController] Робот достиг финиша!");

        return result;
    }

    /// <summary>Поворачивает вектор _facing влево/вправо.</summary>
    private void ApplyTurn(int delta)
    {
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        int idx = System.Array.IndexOf(dirs, _facing);
        idx = (idx + delta + dirs.Length) % dirs.Length;
        _facing = dirs[idx];

        // Разворачиваем модель робота
        float angle = _facing switch
        {
            var d when d == Vector2Int.up    =>   0f,
            var d when d == Vector2Int.right =>  90f,
            var d when d == Vector2Int.down  => 180f,
            _                                => 270f
        };
        transform.rotation = Quaternion.Euler(0f, angle, 0f);

        Debug.Log($"[RobotController] Направление: {FacingName()}");
    }

    /// <summary>Плавно перемещает робота к центру нового тайла.</summary>
    private IEnumerator AnimateMove()
    {
        IsMoving = true;
        Vector3 start = transform.position;

        TileData robotTile = MapManager.GetTile(Vector2Int.zero);
        Vector3  end       = start;

        if (robotTile != null)
        {
            Bounds b = GetTileBounds(robotTile.TileObject);
            end = new Vector3(b.center.x, transform.position.y, b.center.z) + PositionOffset;
        }

        float elapsed  = 0f;
        float duration = Vector3.Distance(start, end) / Mathf.Max(MoveSpeed, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(start, end, elapsed / duration);
            yield return null;
        }

        transform.position = end;
        IsMoving = false;
    }

    // =====================================================================
    //  ВСПОМОГАТЕЛЬНОЕ
    // =====================================================================

    /// <summary>Возвращает Bounds тайла с учётом всех дочерних мешей.</summary>
    private Bounds GetTileBounds(GameObject tile)
    {
        Renderer[] renderers = tile.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return new Bounds(tile.transform.position, Vector3.one * MapManager.TileSize);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        return bounds;
    }

    /// <summary>Меняет тег объекта на тайле с указанной координатой сетки.</summary>
    private void UpdateTileTag(Vector2Int grid, string newTag)
    {
        TileData tile = MapManager.GetTile(grid);
        if (tile != null && tile.TileObject != null)
            tile.TileObject.tag = newTag;
    }

    private string FacingName() => _facing switch
    {
        var d when d == Vector2Int.up    => "Север (вперёд)",
        var d when d == Vector2Int.right => "Восток (вправо)",
        var d when d == Vector2Int.down  => "Юг (назад)",
        _                                => "Запад (влево)"
    };

    // =====================================================================
    //  ТЕСТ ИЗ ИНСПЕКТОРА  (ПКМ по компоненту → выбрать пункт)
    // =====================================================================

    [ContextMenu("Тест: вперёд 1")]
    private void TestForward() => MoveForward(1);

    [ContextMenu("Тест: повернуть влево")]
    private void TestLeft()    => TurnLeft(1);

    [ContextMenu("Тест: повернуть вправо")]
    private void TestRight()   => TurnRight(1);
}