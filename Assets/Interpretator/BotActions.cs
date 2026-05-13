namespace Plunt.Interpreter.Actions
{
    /// <summary>
    /// Represents the type of action the bot can perform.
    /// </summary>
    public enum ActionType
    {
        None,
        Forward,
        Backwards,
        Right,
        Left,
        EndProgram,
        // Управление потоком
        IfCondition,
        IfEnd,
        IfElse,
        IfElseIf,
        IfElseEnd,
        LoopStart,
        LoopEnd,
        LoopEndWhile
    }

    /// <summary>
    /// Represents an action to be executed by the bot.
    /// </summary>
    public class BotAction
    {
        public ActionType Type { get; }
        public int Magnitude { get; }
        public string? Description { get; }
        public int SourceLineNumber { get; }
        public int SourceColumn { get; }
        
        // Дополнительные поля для условий и циклов
        public int TargetIndex { get; }  // Целевой индекс для переходов
        public string? ConditionInstance { get; }  // Тип условия (coin, obj, space)
        public bool IsNegated { get; }  // Отрицание условия
        public int RepeatCount { get; }  // Количество повторений для циклов

        public BotAction(ActionType type, int magnitude = 0, string? description = null, 
                        int sourceLineNumber = -1, int sourceColumn = -1,
                        int targetIndex = -1, string? conditionInstance = null,
                        bool isNegated = false, int repeatCount = 0)
        {
            Type = type;
            Magnitude = magnitude;
            Description = description ?? type.ToString();
            SourceLineNumber = sourceLineNumber;
            SourceColumn = sourceColumn;
            TargetIndex = targetIndex;
            ConditionInstance = conditionInstance;
            IsNegated = isNegated;
            RepeatCount = repeatCount;
        }

        public static BotAction None(int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.None, 0, "No operation", lineNumber, column);

        public static BotAction Forward(int steps, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.Forward, steps, $"Move forward {steps} step(s)", lineNumber, column);

        public static BotAction Backwards(int steps, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.Backwards, steps, $"Move backwards {steps} step(s)", lineNumber, column);

        public static BotAction Right(int degrees, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.Right, degrees, $"Turn right {degrees} degree(s)", lineNumber, column);

        public static BotAction Left(int degrees, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.Left, degrees, $"Turn left {degrees} degree(s)", lineNumber, column);

        public static BotAction EndProgram(int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.EndProgram, 0, "Program ended", lineNumber, column);

        // Условия if
        public static BotAction IfCondition(string instanceType, bool isNegated, int targetIndex,
            int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfCondition, 0, 
                $"Check if {(isNegated ? "not " : "")}{instanceType}", 
                lineNumber, column, targetIndex, instanceType, isNegated);

        public static BotAction IfEnd(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfEnd, 0, "End of if block", lineNumber, column, targetIndex);

        public static BotAction IfElse(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfElse, 0, "Else block start", lineNumber, column, targetIndex);

        public static BotAction IfElseIf(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfElseIf, 0, "Else-if block start", lineNumber, column, targetIndex);

        public static BotAction IfElseEnd(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfElseEnd, 0, "End of if-else block", lineNumber, column, targetIndex);

        // Циклы for
        public static BotAction LoopStart(int repeatCount, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.LoopStart, repeatCount, 
                $"Loop start ({repeatCount} times)", lineNumber, column, repeatCount: repeatCount);

        public static BotAction LoopEnd(int targetIndex, int repeatCount, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.LoopEnd, repeatCount, 
                $"Loop end (repeat {repeatCount} times)", lineNumber, column, targetIndex, repeatCount: repeatCount);

        // Циклы while
        public static BotAction LoopEndWhile(int targetIndex, string instanceType, bool isNegated,
            int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.LoopEndWhile, 0,
                $"While loop end (check: {(isNegated ? "not " : "")}{instanceType})", 
                lineNumber, column, targetIndex, instanceType, isNegated);

        public override string ToString() => Description ?? Type.ToString();
    }

    /// <summary>
    /// Result of executing a bot action.
    /// </summary>
    public class ActionResult
    {
        public bool Success { get; }
        public string? Message { get; }

        public ActionResult(bool success, string? message = null)
        {
            Success = success;
            Message = message;
        }

        public static ActionResult Ok(string? message = null) => new ActionResult(true, message);
        public static ActionResult Fail(string? message = null) => new ActionResult(false, message);
    }
}