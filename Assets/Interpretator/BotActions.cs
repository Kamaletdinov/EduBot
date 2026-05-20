namespace Plunt.Interpreter.Actions
{
    public enum ActionType
    {
        None,
        Forward,
        Backwards,
        Right,
        Left,
        EndProgram,
        ParseError,      // parse/validation error — Description contains the message
        IfCondition,     // check condition; jump to TargetIndex if false
        Jump,            // unconditional jump to TargetIndex
        LoopStart,       // for-loop start; RepeatCount = iterations
        LoopEnd,         // for-loop end; jumps back to body or exits
        WhileLoopStart,  // while-loop start; pre-checks condition; jumps to TargetIndex when false
        LoopEndWhile,    // while-loop end; re-checks condition; jumps back to body or exits
        // Legacy markers kept for backward-compatibility (treated as no-ops)
        IfEnd,
        IfElse,
        IfElseIf,
        IfElseEnd
    }

    public class BotAction
    {
        public ActionType Type { get; }
        public int Magnitude { get; }
        public string? Description { get; }
        public int SourceLineNumber { get; }
        public int SourceColumn { get; }

        // Mutable so parsers can backpatch jump targets after emitting placeholder actions.
        public int TargetIndex { get; set; }
        public string? ConditionInstance { get; }
        public bool IsNegated { get; }
        public int RepeatCount { get; }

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

        public static BotAction ParseError(string message, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.ParseError, 0, message, lineNumber, column);

        // IfCondition: TargetIndex = action index to jump to when condition is FALSE.
        public static BotAction IfCondition(string instanceType, bool isNegated, int targetIndex,
            int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfCondition, 0,
                $"Check if {(isNegated ? "not " : "")}{instanceType}",
                lineNumber, column, targetIndex, instanceType, isNegated);

        // Jump: unconditional jump to TargetIndex.
        public static BotAction Jump(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.Jump, 0, "Jump", lineNumber, column, targetIndex);

        // WhileLoopStart: TargetIndex = first action AFTER the loop (jumped to when condition is false).
        public static BotAction WhileLoopStart(string instanceType, bool isNegated, int targetIndex,
            int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.WhileLoopStart, 0,
                $"While start (check: {(isNegated ? "not " : "")}{instanceType})",
                lineNumber, column, targetIndex, instanceType, isNegated);

        public static BotAction LoopStart(int repeatCount, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.LoopStart, repeatCount,
                $"Loop start ({repeatCount} times)", lineNumber, column, repeatCount: repeatCount);

        public static BotAction LoopEnd(int targetIndex, int repeatCount, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.LoopEnd, repeatCount,
                $"Loop end (repeat {repeatCount} times)", lineNumber, column, targetIndex, repeatCount: repeatCount);

        public static BotAction LoopEndWhile(int targetIndex, string instanceType, bool isNegated,
            int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.LoopEndWhile, 0,
                $"While end (check: {(isNegated ? "not " : "")}{instanceType})",
                lineNumber, column, targetIndex, instanceType, isNegated);

        // Legacy factory methods kept for backward-compatibility.
        public static BotAction IfEnd(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfEnd, 0, "End of if block", lineNumber, column, targetIndex);

        public static BotAction IfElse(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfElse, 0, "Else block start", lineNumber, column, targetIndex);

        public static BotAction IfElseIf(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfElseIf, 0, "Else-if block start", lineNumber, column, targetIndex);

        public static BotAction IfElseEnd(int targetIndex, int lineNumber = -1, int column = -1) =>
            new BotAction(ActionType.IfElseEnd, 0, "End of if-else block", lineNumber, column, targetIndex);

        public override string ToString() => Description ?? Type.ToString();
    }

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
