using System;
using Plunt.Interpreter.Core;
using Plunt.Interpreter.Sensors;

namespace Plunt.Interpreter.Tests
{
    public static class DebugNotCondition
    {
        public static void TestNotCondition()
        {
            Console.WriteLine("=== Testing NOT condition parsing ===\n");

            // Test with correct syntax from grammar: {not}
            var codeWithBraces = @"
@start
if({not} coin) {
    forward 1;
}
@end
";

            // Test with incorrect syntax: just (not ...)
            var codeWithoutBraces = @"
@start
if (not coin) {
    forward 1;
}
@end
";

            var sensorProvider = new MockSensorProvider();
            sensorProvider.SetInstance(InstanceType.Object); // Set object, not coin

            Console.WriteLine("--- Test 1: if({not} coin) ---");
            TestCode(codeWithBraces, sensorProvider);

            Console.WriteLine("\n--- Test 2: if (not coin) ---");
            TestCode(codeWithoutBraces, sensorProvider);
        }

        private static void TestCode(string code, ISensorProvider sensorProvider)
        {
            var interpreter = new BotkaInterpreter(sensorProvider);
            try
            {
                interpreter.LoadSourceCode(code);
                Console.WriteLine($"Total actions: {interpreter.TotalActions}");

                int stepCount = 0;
                while (!interpreter.IsProgramEnded && stepCount < 20)
                {
                    var action = interpreter.Next();
                    stepCount++;
                    Console.WriteLine($"  Step {stepCount}: {action.Type} (mag: {action.Magnitude})");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                interpreter.Dispose();
            }
        }
    }
}
