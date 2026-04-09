using UnityEngine;

using Plunt.Interpreter.Sensors;

public class SensorProvider : ISensorProvider
{
    private TileMapManager tileMap;
    private RobotController robot;

    public SensorProvider(TileMapManager mapManager, RobotController robotController)
    {
        tileMap = mapManager;
        robot = robotController;
    }

    private Vector2Int GetCellInFront()
    {
        // Текущая позиция робота в сетке
        Vector2Int current = tileMap.RobotGridPosition;
        // Направление робота (Facing) – это вектор (0,1) (вверх), (1,0) (вправо) и т.д.
        Vector2Int facing = robot.Facing;
        return current + facing;
    }
    public InstanceType GetInstanceInFront()
    {
        Vector2Int frontCell = GetCellInFront();
        TileData tile = tileMap.GetTile(frontCell);
        if (tile == null) return InstanceType.Object; // Если за границей – считаем препятствием

        switch (tile.Type)
        {
            case TileType.Coin: return InstanceType.Coin;
            case TileType.Obstacle: return InstanceType.Object;
            case TileType.Common:
            case TileType.End:
                // Если пустое пространство -можно пройти
                return InstanceType.Space;
            default:
                return InstanceType.Space;
        }
    }

    public bool IsCoinInFront() => GetInstanceInFront() == InstanceType.Coin;
    public bool IsObjectInFront() => GetInstanceInFront() == InstanceType.Object;
    public bool IsSpaceInFront() => GetInstanceInFront() == InstanceType.Space;
}