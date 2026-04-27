using System;
using Plunt.Interpreter.Core;
using Plunt.Interpreter.Sensors;
using Plunt.Interpreter.Actions;

namespace Plunt.Interpreter.Tests
{
    /// <summary>
    /// Тесты для исправления интерпретатора Botka (все 14 случаев из bug_report).
    /// </summary>
    public static class BugReportTests
    {
        public static void RunAllTests()
        {
            Console.WriteLine("=== Botka Interpreter Bug Report Tests ===\n");
            
            int passed = 0;
            int failed = 0;

            // Тест 1: Пустая программа
            if (Test1_EmptyProgram()) passed++; else failed++;
            
            // Тест 2: Команды с числом и ;
            if (Test2_CommandsWithNumberAndSemicolon()) passed++; else failed++;
            
            // Тест 3: Команды с числом без ;
            if (Test3_CommandsWithNumberNoSemicolon()) passed++; else failed++;
            
            // Тест 4: Английские ключевые слова
            if (Test4_EnglishKeywords()) passed++; else failed++;
            
            // Тест 5: Без директив
            if (Test5_NoDirectives()) passed++; else failed++;
            
            // Тест 6: Одна команда без числа
            if (Test6_SingleCommandWithoutNumber()) passed++; else failed++;
            
            // Тест 7: Две команды без чисел
            if (Test7_TwoCommandsWithoutNumbers()) passed++; else failed++;
            
            // Тест 8: 90 градусов и 1 шаг
            if (Test8_DegreesAndSteps()) passed++; else failed++;
            
            // Тест 9: Одна команда с градусами
            if (Test9_SingleCommandWithDegrees()) passed++; else failed++;
            
            // Тест 10: Английская команда с градусами с ;
            if (Test10_EnglishWithDegreesSemicolon()) passed++; else failed++;
            
            // Тест 11: Английская команда с градусами без ;
            if (Test11_EnglishWithDegreesNoSemicolon()) passed++; else failed++;
            
            // Тест 12: Команда с шагом 0
            if (Test12_ZeroStep()) passed++; else failed++;
            
            // Тест 13: Русские директивы
            if (Test13_RussianDirectives()) passed++; else failed++;
            
            // Тест 14: Русские директивы + 1 действие с числом
            if (Test14_RussianDirectivesWithAction()) passed++; else failed++;

            Console.WriteLine($"\n=== Results: {passed} passed, {failed} failed ===");
        }

        private static bool Test1_EmptyProgram()
        {
            Console.WriteLine("--- Test 1: Empty Program ---");
            string code = "@start\n@end";
            return RunTest(code, expectedActions: 0, expectError: false);
        }

        private static bool Test2_CommandsWithNumberAndSemicolon()
        {
            Console.WriteLine("--- Test 2: Commands with Number and Semicolon ---");
            string code = "@start\nвлево 1;\nвперед 1;\n@end";
            return RunTest(code, expectedActions: 2, expectError: false);
        }

        private static bool Test3_CommandsWithNumberNoSemicolon()
        {
            Console.WriteLine("--- Test 3: Commands with Number, No Semicolon ---");
            string code = "@start\nвлево 1\nвперед 1\n@end";
            return RunTest(code, expectedActions: 2, expectError: false);
        }

        private static bool Test4_EnglishKeywords()
        {
            Console.WriteLine("--- Test 4: English Keywords ---");
            string code = "@start\nleft 1;\nforward 1;\n@end";
            return RunTest(code, expectedActions: 2, expectError: false);
        }

        private static bool Test5_NoDirectives()
        {
            Console.WriteLine("--- Test 5: No Directives ---");
            string code = "left 1;\nforward 1;";
            return RunTest(code, expectedActions: 2, expectError: false);
        }

        private static bool Test6_SingleCommandWithoutNumber()
        {
            Console.WriteLine("--- Test 6: Single Command without Number ---");
            string code = "@start\nвперед;\n@end";
            // Команда без числа должна выполняться с magnitude=1
            return RunTest(code, expectedActions: 1, expectError: false);
        }

        private static bool Test7_TwoCommandsWithoutNumbers()
        {
            Console.WriteLine("--- Test 7: Two Commands without Numbers ---");
            string code = "@start\nвлево;\nвперед;\n@end";
            return RunTest(code, expectedActions: 2, expectError: false);
        }

        private static bool Test8_DegreesAndSteps()
        {
            Console.WriteLine("--- Test 8: 90 Degrees and 1 Step ---");
            string code = "@start\nвлево 90;\nвперед 1;\n@end";
            return RunTest(code, expectedActions: 2, expectError: false);
        }

        private static bool Test9_SingleCommandWithDegrees()
        {
            Console.WriteLine("--- Test 9: Single Command with Degrees ---");
            string code = "@start\nвлево 90;\n@end";
            return RunTest(code, expectedActions: 1, expectError: false);
        }

        private static bool Test10_EnglishWithDegreesSemicolon()
        {
            Console.WriteLine("--- Test 10: English with Degrees and Semicolon ---");
            string code = "@start\nLeft 90;\n@end";
            return RunTest(code, expectedActions: 1, expectError: false);
        }

        private static bool Test11_EnglishWithDegreesNoSemicolon()
        {
            Console.WriteLine("--- Test 11: English with Degrees, No Semicolon ---");
            string code = "@start\nLeft 90\n@end";
            return RunTest(code, expectedActions: 1, expectError: false);
        }

        private static bool Test12_ZeroStep()
        {
            Console.WriteLine("--- Test 12: Zero Step ---");
            string code = "@start\nвперед 0;\n@end";
            // Шаг 0 должен игнорироваться
            return RunTest(code, expectedActions: 0, expectError: false);
        }

        private static bool Test13_RussianDirectives()
        {
            Console.WriteLine("--- Test 13: Russian Directives ---");
            string code = "@начало\n@конец";
            return RunTest(code, expectedActions: 0, expectError: false);
        }

        private static bool Test14_RussianDirectivesWithAction()
        {
            Console.WriteLine("--- Test 14: Russian Directives with Action ---");
            string code = "@начало\nвперед 1;\n@конец";
            return RunTest(code, expectedActions: 1, expectError: false);
        }

        private static bool RunTest(string code, int expectedActions, bool expectError)
        {
            try
            {
                var sensorProvider = new MockSensorProvider();
                var interpreter = new BotkaInterpreter(sensorProvider);
                
                interpreter.LoadSourceCode(code);
                
                if (expectError)
                {
                    Console.WriteLine($"  FAIL: Expected error but got success. TotalActions={interpreter.TotalActions}");
                    return false;
                }
                
                if (interpreter.TotalActions != expectedActions)
                {
                    Console.WriteLine($"  FAIL: Expected {expectedActions} actions, got {interpreter.TotalActions}");
                    interpreter.Dispose();
                    return false;
                }
                
                Console.WriteLine($"  PASS: TotalActions={interpreter.TotalActions}");
                interpreter.Dispose();
                return true;
            }
            catch (Exception ex)
            {
                if (expectError)
                {
                    Console.WriteLine($"  PASS: Got expected error: {ex.Message}");
                    return true;
                }
                
                Console.WriteLine($"  FAIL: Unexpected error: {ex.Message}");
                return false;
            }
        }
    }
}
