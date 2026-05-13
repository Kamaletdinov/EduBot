using System;
using System.Collections.Generic;
using Plunt.Interpreter.Core;
using Plunt.Interpreter.Actions;
using Plunt.Interpreter.Sensors;

namespace Plunt.Interpreter.Tests
{
    public static class LoopTests
    {
        public static void Run()
        {
            Console.WriteLine("=== Loop Tests ===\n");
            
            // Test 1: Simple for loop
            Console.WriteLine("Test 1: For loop (3 times)");
            var sensor1 = new MockSensorProvider();
            var interp1 = new BotkaInterpreter(sensor1);
            string code1 = "@start\r\n3 {\r\nвперед 1\r\n}\r\n@end";
            interp1.LoadSourceCode(code1);
            
            int count1 = 0;
            int forwardCount1 = 0;
            while(!interp1.IsProgramEnded && count1 < 50) {
                var a = interp1.Next();
                count1++;
                if(a.Type == ActionType.Forward) forwardCount1++;
                Console.WriteLine($"  Step {count1}: {a.Type} (mag={a.Magnitude})");
            }
            Console.WriteLine($"  Forward actions: {forwardCount1} - {(forwardCount1 == 3 ? "PASS" : "FAIL")}\n");

            // Test 2: Nested loops
            Console.WriteLine("Test 2: Nested loops (2 * 3 = 6)");
            var sensor2 = new MockSensorProvider();
            var interp2 = new BotkaInterpreter(sensor2);
            string code2 = "@start\r\n2 {\r\n3 {\r\nвперед 1\r\n}\r\n}\r\n@end";
            interp2.LoadSourceCode(code2);
            
            int count2 = 0;
            int forwardCount2 = 0;
            while(!interp2.IsProgramEnded && count2 < 100) {
                var a = interp2.Next();
                count2++;
                if(a.Type == ActionType.Forward) forwardCount2++;
            }
            Console.WriteLine($"  Forward actions: {forwardCount2} - {(forwardCount2 == 6 ? "PASS" : "FAIL")}\n");

            // Test 3: If with coin
            Console.WriteLine("Test 3: If condition (coin present)");
            var sensor3 = new MockSensorProvider { HasCoin = true };
            var interp3 = new BotkaInterpreter(sensor3);
            string code3 = "@start\r\nесли (монета) {\r\nвперед 5\r\n}\r\n@end";
            interp3.LoadSourceCode(code3);
            
            int count3 = 0;
            int forwardCount3 = 0;
            int mag3 = 0;
            while(!interp3.IsProgramEnded && count3 < 20) {
                var a = interp3.Next();
                count3++;
                if(a.Type == ActionType.Forward) { forwardCount3++; mag3 = a.Magnitude; }
            }
            Console.WriteLine($"  Forward actions: {forwardCount3}, mag={mag3} - {(forwardCount3 == 1 && mag3 == 5 ? "PASS" : "FAIL")}\n");

            // Test 4: If not coin
            Console.WriteLine("Test 4: If not condition (no coin)");
            var sensor4 = new MockSensorProvider { HasCoin = false };
            var interp4 = new BotkaInterpreter(sensor4);
            string code4 = "@start\r\nесли (не монета) {\r\nвперед 3\r\n}\r\n@end";
            interp4.LoadSourceCode(code4);
            
            int count4 = 0;
            int forwardCount4 = 0;
            int mag4 = 0;
            while(!interp4.IsProgramEnded && count4 < 20) {
                var a = interp4.Next();
                count4++;
                if(a.Type == ActionType.Forward) { forwardCount4++; mag4 = a.Magnitude; }
            }
            Console.WriteLine($"  Forward actions: {forwardCount4}, mag={mag4} - {(forwardCount4 == 1 && mag4 == 3 ? "PASS" : "FAIL")}\n");

            Console.WriteLine("=== Tests completed ===");
        }
    }
}
