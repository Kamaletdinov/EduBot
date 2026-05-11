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

/// <summary>
/// Скрипт движения робота.
/// Требует наличия TileMapManager на сцене.
/// Повесьте этот компонент на GameObject робота.
/// </summary>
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

    // ── Счётчик собранных монет ───────────────────────────────────────────
    public int CoinsCollected { get; private set; } = 0;

    /// <summary>Вызывается при сборе монеты. Передаёт текущий счёт.</summary>
    public System.Action<int> OnCoinCollected;

    // ── Направление взгляда робота (в координатах сетки) ──────────────────
    public Vector2Int Facing { get; private set; } = Vector2Int.up;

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

        SyncFacingWithRotation();
    }

    // =====================================================================
    //  ПУБЛИЧНЫЕ КОМАНДЫ
    // =====================================================================

    /// <summary>Движение вперёд на n шагов.</summary>
    public void MoveForward(int n) => StartCoroutine(ExecuteForward(n));

    /// <summary>Движение назад на n шагов с сохранением исходного направления.</summary>
    public void MoveBackward(int n) => StartCoroutine(ExecuteBackward(n));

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
        IsMoving = true;

        MoveResult lastResult = MoveResult.Success;

        for (int i = 0; i < steps; i++)
        {
            // TryStep вычисляет destination ДО того как двигает робота и обновляет карту.
            // Передаём destination напрямую в анимацию — без повторного чтения из карты.
            lastResult = TryStep(out Vector3 destination);
            OnStepDone?.Invoke(lastResult);

            if (MoveSpeed > 0f)
                yield return StartCoroutine(AnimateMove(destination));
            else
                transform.position = destination;

            if (lastResult != MoveResult.Success)
            {
                Debug.Log($"[RobotController] Команда прервана на шаге {i + 1}/{steps}: {lastResult}");
                break;
            }
        }

        OnCommandDone?.Invoke(lastResult);
        IsMoving = false;
    }

    private IEnumerator ExecuteBackward(int steps)
    {
        if (steps <= 0)
        {
            Debug.LogWarning("[RobotController] n должно быть > 0");
            OnCommandDone?.Invoke(MoveResult.Success);
            yield break;
        }

        while (IsMoving) yield return null;
        IsMoving = true;

        MoveResult lastResult = MoveResult.Success;

        yield return StartCoroutine(TurnWithoutCommandLock(2, -1));

        for (int i = 0; i < steps; i++)
        {
            lastResult = TryStep(out Vector3 destination);
            OnStepDone?.Invoke(lastResult);

            if (MoveSpeed > 0f)
                yield return StartCoroutine(AnimateMove(destination));
            else
                transform.position = destination;

            if (lastResult != MoveResult.Success)
            {
                Debug.Log($"[RobotController] Команда назад прервана на шаге {i + 1}/{steps}: {lastResult}");
                break;
            }
        }

        yield return StartCoroutine(TurnWithoutCommandLock(2, -1));

        OnCommandDone?.Invoke(lastResult);
        IsMoving = false;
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
        IsMoving = true;

        yield return StartCoroutine(TurnWithoutCommandLock(steps, delta));

        OnCommandDone?.Invoke(MoveResult.Success);
        IsMoving = false;
    }

    private IEnumerator TurnWithoutCommandLock(int steps, int delta)
    {
        for (int i = 0; i < steps; i++)
        {
            ApplyTurn(delta);

            if (MoveSpeed > 0f && steps > 1)
                yield return new WaitForSeconds(0.15f);
        }
    }

    /// 1. Вычисляет destination (центр тайла)
    /// 2. Меняет теги
    /// 3. Обновляет карту
    /// destination всегда заполняется до обновления карты — анимация не зависит от BuildMap.
    /// </summary>
    private MoveResult TryStep(out Vector3 destination)
    {
        destination = transform.position; // по умолчанию — не двигаемся

        Vector2Int target     = MapManager.RobotGridPosition + Facing;
        TileData   targetTile = MapManager.GetTile(target);

        // Граница карты
        if (targetTile == null)
        {
            Debug.Log($"[RobotController] Выход за границу карты: {target}");
            return MoveResult.BlockedByWall;
        }

        // Препятствие
        if (targetTile.Type == TileType.Obstacle)
        {
            Debug.Log($"[RobotController] Препятствие на {target}: {targetTile.TileObject.name}");
            return MoveResult.BlockedByObject;
        }

        // Вычисляем центр целевого тайла ДО обновления карты
        Bounds tileBounds = GetTileBounds(targetTile.TileObject);
        destination = new Vector3(
            tileBounds.center.x,
            transform.position.y,
            tileBounds.center.z
        ) + PositionOffset;

        // Собираем монету если заходим на coin_tile
        if (targetTile.Type == TileType.Coin)
        {
            // Уничтожаем дочерний объект-монету
            if (targetTile.TileObject.transform.childCount > 0)
                Destroy(targetTile.TileObject.transform.GetChild(0).gameObject);
            else
                Debug.LogWarning($"[RobotController] coin_tile '{targetTile.TileObject.name}' не имеет дочернего объекта-монеты!");

            CoinsCollected++;
            Debug.Log($"[RobotController] Монета собрана! Всего: {CoinsCollected}");
            OnCoinCollected?.Invoke(CoinsCollected);
        }

        // Меняем теги и пересчитываем карту
        // Старый тайл робота возвращается в common (монета уже собрана — тоже common)
        UpdateTileTag(MapManager.RobotGridPosition, "common_tile");
        UpdateTileTag(target, "robot_tile");
        MapManager.BuildMap();

        MoveResult result = (targetTile.Type == TileType.End)
            ? MoveResult.Finished
            : MoveResult.Success;

        if (result == MoveResult.Finished)
            Debug.Log("[RobotController] Робот достиг финиша!");

        return result;
    }

    /// <summary>Поворачивает вектор Facing  влево/вправо и разворачивает модель.</summary>
    private void ApplyTurn(int delta)
    {
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        int idx = System.Array.IndexOf(dirs, Facing );
        idx = (idx + delta + dirs.Length) % dirs.Length;
        Facing  = dirs[idx];

        float angle = Facing switch
        {
            var d when d == Vector2Int.up    =>   0f,
            var d when d == Vector2Int.right =>  90f,
            var d when d == Vector2Int.down  => 180f,
            _                                => 270f
        };
        transform.rotation = Quaternion.Euler(0f, angle, 0f);

        Debug.Log($"[RobotController] Направление: {FacingName()}");
    }

    private void SyncFacingWithRotation()
    {
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        int quarterTurns = Mathf.RoundToInt(transform.eulerAngles.y / 90f) % dirs.Length;
        if (quarterTurns < 0)
            quarterTurns += dirs.Length;

        Facing = dirs[quarterTurns];
        transform.rotation = Quaternion.Euler(0f, quarterTurns * 90f, 0f);
        Debug.Log($"[RobotController] Стартовое направление: {FacingName()}");
    }

    /// <summary>
    /// Плавно перемещает робота из текущей позиции в destination.
    /// destination передаётся явно — не читается из карты повторно.
    /// </summary>
    private IEnumerator AnimateMove(Vector3 destination)
    {
        Vector3 start = transform.position;

        float elapsed  = 0f;
        float duration = Vector3.Distance(start, destination) / Mathf.Max(MoveSpeed, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(start, destination, elapsed / duration);
            yield return null;
        }

        transform.position = destination;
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
        {
            Debug.Log($"[Robot] Тег {tile.TileObject.name}: {tile.TileObject.tag} → {newTag}");
            tile.TileObject.tag = newTag;
        }
        else
        {
            Debug.LogWarning($"[Robot] UpdateTileTag: тайл {grid} не найден!");
        }
    }

    private string FacingName() => Facing switch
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
