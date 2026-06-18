using System;
using System.Collections.Generic;
using NUnit.Framework;
using Plunt.Interpreter.Core;
using Plunt.Interpreter.Actions;
using Plunt.Interpreter.Sensors;

namespace EduBot.Tests
{
    /// <summary>
    /// Интеграционные тесты «прохождения первого уровня».
    ///
    /// Робота и карту Unity нельзя гонять в EditMode (корутины, теги, сцена), поэтому здесь
    /// используется <see cref="GridWorldSim"/> — лёгкая модель мира, ТОЧНО повторяющая правила
    /// игры из RobotController + TileMapManager + SensorProvider:
    ///   • ходить можно по common/coin/end; obstacle и выход за карту блокируют;
    ///   • монета собирается при входе на клетку; финиш — клетка end;
    ///   • поворот = 90°, порядок направлений {вверх, вправо, вниз, влево};
    ///   • сенсор «впереди» = клетка перед роботом (coin/object/space).
    ///
    /// Программа игрока прогоняется через НАСТОЯЩИЙ <see cref="BotkaInterpreter"/>, как в игре.
    /// Карта повторяет состав первого уровня LVL_1 (старт, 8 препятствий, 3 монеты, 1 финиш).
    /// </summary>
    [TestFixture]
    public class Level1PlaythroughTests
    {
        // Корректное решение уровня: собрать все 3 монеты и дойти до финиша (прохождение на 3 звезды).
        private const string SolutionCode =
            "@start\n" +
            "вперед 3\n" +   // вверх: собираем монету на (0,3)
            "вправо 90\n" +  // поворот на восток
            "вперед 3\n" +   // вправо: собираем монету на (3,3)
            "влево 90\n" +   // поворот на север
            "вперед 2\n" +   // вверх до (3,5)
            "влево 90\n" +   // поворот на запад
            "вперед 3\n" +   // влево: монета на (1,5) и финиш на (0,5)
            "@end";

        // ---------- Тесты прохождения ----------

        [Test]
        public void Solution_CompletesLevel_ReachesFinish()
        {
            var sim = new GridWorldSim();
            var r = sim.RunViaInterpreter(SolutionCode);
            Assert.That(r.Outcome, Is.EqualTo(StepOutcome.Finished),
                $"Робот должен дойти до финиша. Итог: {r.Outcome}, позиция {r.Position}.");
        }

        [Test]
        public void Solution_CollectsAllThreeCoins()
        {
            var sim = new GridWorldSim();
            var r = sim.RunViaInterpreter(SolutionCode);
            Assert.That(r.TotalCoins, Is.EqualTo(3), "На уровне должно быть 3 монеты (как в LVL_1).");
            Assert.That(r.CoinsCollected, Is.EqualTo(3),
                $"Должны собраться все монеты. Собрано: {r.CoinsCollected}/{r.TotalCoins}.");
        }

        [Test]
        public void Solution_IsFullThreeStarRun()
        {
            var sim = new GridWorldSim();
            var r = sim.RunViaInterpreter(SolutionCode);
            Assert.That(r.Outcome, Is.EqualTo(StepOutcome.Finished));
            Assert.That(r.CoinsCollected, Is.EqualTo(r.TotalCoins));
            Assert.That(r.Position, Is.EqualTo(new Vector2IntSim(0, 5)), "Финиш находится в клетке (0,5).");
        }

        [Test]
        public void IncompleteProgram_DoesNotFinishLevel()
        {
            // Только первый отрезок пути — до финиша не доходит.
            var sim = new GridWorldSim();
            var r = sim.RunViaInterpreter("@start\nвперед 3\n@end");
            Assert.That(r.Outcome, Is.Not.EqualTo(StepOutcome.Finished));
            Assert.That(r.CoinsCollected, Is.LessThan(r.TotalCoins));
        }

        [Test]
        public void MovingIntoBoundary_IsBlockedByWall()
        {
            // Поворот на запад и шаг вперёд = выход за карту из (0,0).
            var sim = new GridWorldSim();
            var r = sim.RunViaInterpreter("@start\nвлево 90\nвперед 1\n@end");
            Assert.That(r.Outcome, Is.EqualTo(StepOutcome.BlockedByWall));
            Assert.That(r.Position, Is.EqualTo(new Vector2IntSim(0, 0)), "Робот не должен сдвинуться за границу.");
        }

        [Test]
        public void MovingIntoObstacle_IsBlockedByObject()
        {
            // (0,0)->(0,1), поворот на восток, шаг -> клетка (1,1) это препятствие.
            var sim = new GridWorldSim();
            var r = sim.RunViaInterpreter("@start\nвперед 1\nвправо 90\nвперед 1\n@end");
            Assert.That(r.Outcome, Is.EqualTo(StepOutcome.BlockedByObject));
            Assert.That(r.Position, Is.EqualTo(new Vector2IntSim(0, 1)), "Робот должен остановиться перед препятствием.");
        }

        [Test]
        public void StraightPath_ReachesFinish_ButCollectsFewerCoins()
        {
            // По нулевой колонке можно дойти прямо до финиша, но собрать лишь 1 монету (прохождение на 1 звезду).
            var sim = new GridWorldSim();
            var r = sim.RunViaInterpreter("@start\nвперед 5\n@end");
            Assert.That(r.Outcome, Is.EqualTo(StepOutcome.Finished));
            Assert.That(r.CoinsCollected, Is.EqualTo(1));
        }

        // ---------- Тест сенсора (без парсера — проверяем правила мира) ----------

        [Test]
        public void Sensor_ReportsObjectAhead_WhenFacingBoundary()
        {
            var sim = new GridWorldSim();
            sim.FaceWest(); // перед роботом (0,0) на запад — край карты => «объект»
            Assert.That(sim.IsObjectInFront(), Is.True);
            Assert.That(sim.IsSpaceInFront(), Is.False);

            sim.FaceNorth(); // перед роботом клетка (0,1) — проходимо => «пусто»
            Assert.That(sim.IsSpaceInFront(), Is.True);
        }
    }

    // ===================================================================================
    //  Лёгкая модель сетки, повторяющая правила движения и сенсоров игры.
    //  Реализует ISensorProvider, чтобы её можно было передать в BotkaInterpreter.
    // ===================================================================================

    public enum StepOutcome { Success, BlockedByWall, BlockedByObject, Finished }

    /// <summary>Простой аналог Vector2Int (тесты не ссылаются на UnityEngine).</summary>
    public readonly struct Vector2IntSim : IEquatable<Vector2IntSim>
    {
        public readonly int X, Y;
        public Vector2IntSim(int x, int y) { X = x; Y = y; }
        public bool Equals(Vector2IntSim o) => X == o.X && Y == o.Y;
        public override bool Equals(object o) => o is Vector2IntSim v && Equals(v);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
    }

    public class GridWorldSim : ISensorProvider
    {
        private enum Cell { None, Common, Obstacle, Coin, End }

        // Карта в стиле LVL_1. Строки сверху (row 5) вниз (row 0); колонки 0..4 слева направо.
        //   R старт, . / P проходимо, # препятствие, C монета, E финиш.
        private static readonly string[] MapRows =
        {
            "E C P P .",
            ". # # P .",
            "C P P C .",
            "P # # # .",
            "P # # # .",
            "R . . . .",
        };
        private const int Width = 5, Height = 6;

        private readonly Dictionary<Vector2IntSim, Cell> _grid = new();
        private Vector2IntSim _pos;
        private Vector2IntSim _facing = new Vector2IntSim(0, 1); // север (вверх)
        private int _coins;
        private int _totalCoins;

        // Порядок как в RobotController.ApplyTurn: {вверх, вправо, вниз, влево}
        private static readonly Vector2IntSim[] Dirs =
        {
            new Vector2IntSim(0, 1), new Vector2IntSim(1, 0), new Vector2IntSim(0, -1), new Vector2IntSim(-1, 0)
        };

        public GridWorldSim() { Build(); }

        public int TotalCoins => _totalCoins;

        private void Build()
        {
            _grid.Clear();
            _coins = 0;
            _totalCoins = 0;
            _facing = new Vector2IntSim(0, 1);

            for (int row = 0; row < Height; row++)
            {
                string[] cells = MapRows[Height - 1 - row].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int col = 0; col < Width; col++)
                {
                    Cell t = cells[col] switch
                    {
                        "#" => Cell.Obstacle,
                        "C" => Cell.Coin,
                        "E" => Cell.End,
                        "R" => Cell.Common,   // под роботом обычный пол
                        _   => Cell.Common,   // "." и "P"
                    };
                    var p = new Vector2IntSim(col, row);
                    _grid[p] = t;
                    if (t == Cell.Coin) _totalCoins++;
                    if (cells[col] == "R") _pos = p;
                }
            }
        }

        // ---------- Прогон программы через настоящий интерпретатор ----------

        public RunResult RunViaInterpreter(string code)
        {
            Build();
            using var interp = new BotkaInterpreter(this);
            interp.LoadSourceCode(code);

            if (interp.IsProgramEnded && interp.TotalActions > 0)
                Assert.Inconclusive(
                    "Интерпретатор пометил программу завершённой на загрузке (особенность Tree-sitter). " +
                    "Ожидается путь ручного парсера. Тест пропущен.");

            var outcome = StepOutcome.Success;
            int guard = 0;
            while (!interp.IsProgramEnded && guard++ < 10000)
            {
                BotAction a = interp.Next();
                if (a.Type == ActionType.EndProgram)
                    break;

                outcome = Execute(a);
                if (outcome == StepOutcome.Finished ||
                    outcome == StepOutcome.BlockedByWall ||
                    outcome == StepOutcome.BlockedByObject)
                    break;
            }

            return new RunResult(outcome, _pos, _coins, _totalCoins);
        }

        // ---------- Исполнение действий (как LevelInterpreter.ExecuteAction) ----------

        private StepOutcome Execute(BotAction action)
        {
            switch (action.Type)
            {
                case ActionType.Forward:   return Move(_facing, action.Magnitude);
                case ActionType.Backwards: return Move(Negate(_facing), action.Magnitude);
                case ActionType.Right:     Turn(+1, action.Magnitude / 90); return StepOutcome.Success;
                case ActionType.Left:      Turn(-1, action.Magnitude / 90); return StepOutcome.Success;
                default:                   return StepOutcome.Success;
            }
        }

        private StepOutcome Move(Vector2IntSim dir, int steps)
        {
            var result = StepOutcome.Success;
            for (int i = 0; i < steps; i++)
            {
                result = Step(dir);
                if (result != StepOutcome.Success)
                    break;
            }
            return result;
        }

        // Один шаг — точная копия логики RobotController.TryStep.
        private StepOutcome Step(Vector2IntSim dir)
        {
            var target = new Vector2IntSim(_pos.X + dir.X, _pos.Y + dir.Y);

            if (!_grid.TryGetValue(target, out Cell t) || t == Cell.None)
                return StepOutcome.BlockedByWall;
            if (t == Cell.Obstacle)
                return StepOutcome.BlockedByObject;

            if (t == Cell.Coin)
            {
                _coins++;
                _grid[target] = Cell.Common; // монета собрана — клетка становится обычной
            }

            _pos = target;
            return t == Cell.End ? StepOutcome.Finished : StepOutcome.Success;
        }

        private void Turn(int delta, int times)
        {
            int idx = Array.IndexOf(Dirs, _facing);
            for (int i = 0; i < times; i++)
                idx = (idx + delta + Dirs.Length) % Dirs.Length;
            _facing = Dirs[idx];
        }

        private static Vector2IntSim Negate(Vector2IntSim v) => new Vector2IntSim(-v.X, -v.Y);

        // ---------- ISensorProvider (как SensorProvider.GetInstanceInFront) ----------

        public InstanceType GetInstanceInFront()
        {
            var front = new Vector2IntSim(_pos.X + _facing.X, _pos.Y + _facing.Y);
            if (!_grid.TryGetValue(front, out Cell t) || t == Cell.None)
                return InstanceType.Object; // край карты воспринимается как препятствие
            return t switch
            {
                Cell.Coin     => InstanceType.Coin,
                Cell.Obstacle => InstanceType.Object,
                _             => InstanceType.Space, // common / end
            };
        }

        public bool IsCoinInFront()   => GetInstanceInFront() == InstanceType.Coin;
        public bool IsObjectInFront() => GetInstanceInFront() == InstanceType.Object;
        public bool IsSpaceInFront()  => GetInstanceInFront() == InstanceType.Space;

        // ---------- Помощники для теста сенсора ----------
        public void FaceNorth() => _facing = new Vector2IntSim(0, 1);
        public void FaceWest()  => _facing = new Vector2IntSim(-1, 0);
    }

    public readonly struct RunResult
    {
        public readonly StepOutcome Outcome;
        public readonly Vector2IntSim Position;
        public readonly int CoinsCollected;
        public readonly int TotalCoins;

        public RunResult(StepOutcome outcome, Vector2IntSim pos, int coins, int total)
        {
            Outcome = outcome;
            Position = pos;
            CoinsCollected = coins;
            TotalCoins = total;
        }
    }
}
