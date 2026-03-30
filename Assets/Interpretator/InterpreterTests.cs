using System;
using Plunt.Interpreter.Core;
using Plunt.Interpreter.Sensors;

namespace Plunt.Interpreter.Tests
{
    /// <summary>
    /// Test class for demonstrating and testing all interpreter features.
    /// </summary>
    public static class InterpreterTests
    {
        /// <summary>
        /// Test program code with various features.
        /// </summary>
        private const string TestCode = @"
@start

// Движение вперед
вперед 5

// Проверка на монету
если (монета) {{
    вправо 1
}} иначе {{
    вперед 1
}}

// Цикл for
5 {{
    вперед 1
}}

// Проверка на объект с отрицанием
если (не объект) {{
    влево 2
}}

// Цикл while (симуляция)
если (пусто) {{
    назад 3
}}

@end
";

        /// <summary>
        /// Runs all interpreter tests and prints information.
        /// </summary>
        public static void RunTests()
        {
            Console.WriteLine("=== Botka Interpreter Tests ===\n");

            // Test 1: Basic parsing and action enumeration
            TestBasicParsing();

            // Test 2: Sensor provider functionality
            TestSensorProvider();

            // Test 3: Action queue inspection
            TestActionQueue();

            Console.WriteLine("\n=== All Tests Completed ===");
        }

        private static void TestBasicParsing()
        {
            Console.WriteLine("--- Test 1: Basic Parsing ---");

            var sensorProvider = new MockSensorProvider();
            var interpreter = new BotkaInterpreter(sensorProvider);

            try
            {
                interpreter.LoadSourceCode(TestCode);

                Console.WriteLine($"Source code loaded successfully!");
                Console.WriteLine($"Total actions: {interpreter.TotalActions}");
                Console.WriteLine($"Is program ended: {interpreter.IsProgramEnded}");
                Console.WriteLine($"Current step: {interpreter.CurrentStep}");

                // Iterate through all actions
                int stepCount = 0;
                while (!interpreter.IsProgramEnded && stepCount < 100)
                {
                    var action = interpreter.Next();
                    stepCount++;

                    Console.WriteLine($"Step {stepCount}: {action.Type} at line {action.SourceLineNumber}, " +
                        $"column {action.SourceColumn}, magnitude {action.Magnitude}");

                    if (stepCount >= 100)
                    {
                        Console.WriteLine("Breaking to prevent infinite loop...");
                        break;
                    }
                }

                Console.WriteLine($"\nTotal steps executed: {stepCount}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during parsing: {ex.Message}");
            }
            finally
            {
                interpreter.Dispose();
            }

            Console.WriteLine();
        }

        private static void TestSensorProvider()
        {
            Console.WriteLine("--- Test 2: Sensor Provider ---");

            var sensorProvider = new MockSensorProvider();

            // Test default state
            Console.WriteLine($"Default state: {sensorProvider.GetInstanceInFront()}");
            Console.WriteLine($"IsCoinInFront: {sensorProvider.IsCoinInFront()}");
            Console.WriteLine($"IsObjectInFront: {sensorProvider.IsObjectInFront()}");
            Console.WriteLine($"IsSpaceInFront: {sensorProvider.IsSpaceInFront()}");

            // Test setting coin
            sensorProvider.SetInstance(InstanceType.Coin);
            Console.WriteLine($"\nAfter setting Coin:");
            Console.WriteLine($"GetInstanceInFront: {sensorProvider.GetInstanceInFront()}");
            Console.WriteLine($"IsCoinInFront: {sensorProvider.IsCoinInFront()}");

            // Test setting object
            sensorProvider.SetInstance(InstanceType.Object);
            Console.WriteLine($"\nAfter setting Object:");
            Console.WriteLine($"GetInstanceInFront: {sensorProvider.GetInstanceInFront()}");
            Console.WriteLine($"IsObjectInFront: {sensorProvider.IsObjectInFront()}");

            // Test setting space
            sensorProvider.SetInstance(InstanceType.Space);
            Console.WriteLine($"\nAfter setting Space:");
            Console.WriteLine($"GetInstanceInFront: {sensorProvider.GetInstanceInFront()}");
            Console.WriteLine($"IsSpaceInFront: {sensorProvider.IsSpaceInFront()}");

            Console.WriteLine();
        }

        private static void TestActionQueue()
        {
            Console.WriteLine("--- Test 3: Action Queue Inspection ---");

            var simpleCode = @"
@start
вперед 3
вправо 2
назад 1
влево 4
@end
";

            var sensorProvider = new MockSensorProvider();
            var interpreter = new BotkaInterpreter(sensorProvider);

            try
            {
                interpreter.LoadSourceCode(simpleCode);

                Console.WriteLine($"Total actions: {interpreter.TotalActions}");
                Console.WriteLine($"Remaining actions: {interpreter.RemainingActions}");

                // Peek at next action without consuming it
                var nextAction = interpreter.PeekNext();
                Console.WriteLine($"\nPeeked next action: {nextAction.Type} (magnitude: {nextAction.Magnitude})");

                // Now consume it
                var actualAction = interpreter.Next();
                Console.WriteLine($"Actual next action: {actualAction.Type} (magnitude: {actualAction.Magnitude})");

                Console.WriteLine($"\nRemaining after Next(): {interpreter.RemainingActions}");
                Console.WriteLine($"Current step: {interpreter.CurrentStep}");

                // Get current statement node info
                var currentNode = interpreter.CurrentStatementNode;
                if (currentNode != null)
                {
                    Console.WriteLine($"\nCurrent statement node:");
                    Console.WriteLine($"  Type: {currentNode.Type}");
                    Console.WriteLine($"  Text: {currentNode.Text}");
                    Console.WriteLine($"  Start Line: {currentNode.StartLine}");
                    Console.WriteLine($"  Start Column: {currentNode.StartColumn}");
                    Console.WriteLine($"  Is Error: {currentNode.IsError}");
                    Console.WriteLine($"  Child Count: {currentNode.ChildCount}");

                    Console.WriteLine("\n  Children:");
                    foreach (var child in currentNode.Children)
                    {
                        Console.WriteLine($"    - Type: {child.Type}, Text: \"{child.Text}\"");
                    }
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

            Console.WriteLine();
        }

        /// <summary>
        /// Test with English keywords.
        /// </summary>
        public static void TestEnglishKeywords()
        {
            Console.WriteLine("--- Test: English Keywords ---");

            var englishCode = @"
@start
forward 5
if (coin) {{
    right 1
}} else {{
    forward 1
}}
3 {{
    backward 2
}}
if (not obj) {{
    left 3
}}
@end
";

            var sensorProvider = new MockSensorProvider();
            var interpreter = new BotkaInterpreter(sensorProvider);

            try
            {
                interpreter.LoadSourceCode(englishCode);

                Console.WriteLine($"English code parsed successfully!");
                Console.WriteLine($"Total actions: {interpreter.TotalActions}");

                int stepCount = 0;
                while (!interpreter.IsProgramEnded && stepCount < 50)
                {
                    var action = interpreter.Next();
                    stepCount++;
                    Console.WriteLine($"  Step {stepCount}: {action.Type} (mag: {action.Magnitude}) at line {action.SourceLineNumber}");

                    if (stepCount >= 50)
                        break;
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

            Console.WriteLine();
        }
    }
}
