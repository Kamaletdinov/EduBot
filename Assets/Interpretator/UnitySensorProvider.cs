using UnityEngine;
using Plunt.Interpreter.Sensors;

public class UnitySensorProvider : MonoBehaviour, ISensorProvider
{
    private RobotController _robot;
    private TileMapManager  _map;

    private void Awake()
    {
        _robot = FindFirstObjectByType<RobotController>();
        _map   = FindFirstObjectByType<TileMapManager>();
    }

    /// <summary>Возвращает тайл прямо перед роботом или null если его нет.</summary>
    private TileData GetTileInFront()
    {
        if (_robot == null || _map == null) return null;
        Vector2Int target = _map.RobotGridPosition + _robot.Facing;
        return _map.GetTile(target);
    }

    public bool IsCoinInFront()
    {
        return GetTileInFront()?.Type == TileType.Coin;
    }

    public bool IsObjectInFront()
    {
        TileData tile = GetTileInFront();
        // Объект = препятствие ИЛИ выход за границу карты
        return tile == null || tile.Type == TileType.Obstacle;
    }

    public bool IsSpaceInFront()
    {
        TileData tile = GetTileInFront();
        // Свободно = тайл есть и на него можно встать
        return tile != null && tile.IsWalkable;
    }

    public InstanceType GetInstanceInFront()
    {
        TileData tile = GetTileInFront();

        if (tile == null)                          return InstanceType.Object;
        return tile.Type switch
        {
            TileType.Obstacle => InstanceType.Object,
            TileType.Coin     => InstanceType.Coin,
            TileType.End      => InstanceType.None,
            _                 => InstanceType.Space
        };
    }
}