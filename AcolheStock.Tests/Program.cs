using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Xunit;

namespace AcolheStock.Tests
{
    public class Program
    {
        public static async Task<int> Main(string[] args)
        {
            Console.WriteLine("======================================================================");
            Console.WriteLine("       AcolheStock - Validador Completo de Testes do Backend          ");
            Console.WriteLine("======================================================================");
            Console.WriteLine();

            int sucessos = 0;
            int falhas = 0;

            var testClasses = Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract &&
                            t.GetMethods().Any(m => m.GetCustomAttribute<FactAttribute>() != null))
                .OrderBy(t => t.Name);

            foreach (var testType in testClasses)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($">> Suíte: {testType.Name}");
                Console.ResetColor();

                var methods = testType
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => m.GetCustomAttribute<FactAttribute>() != null);

                foreach (var method in methods)
                {
                    Console.Write($"   {method.Name,-65} ");
                    var instance = Activator.CreateInstance(testType)!;

                    try
                    {
                        if (method.ReturnType == typeof(Task))
                        {
                            await (Task)method.Invoke(instance, null)!;
                        }
                        else
                        {
                            method.Invoke(instance, null);
                        }

                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine("[PASS]");
                        Console.ResetColor();
                        sucessos++;
                    }
                    catch (Exception ex)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("[FAIL]");
                        Console.ResetColor();
                        var inner = ex.InnerException ?? ex;
                        Console.WriteLine($"      Erro: {inner.Message}");
                        falhas++;
                    }
                    finally
                    {
                        if (instance is IDisposable disposable)
                        {
                            disposable.Dispose();
                        }
                    }
                }

                Console.WriteLine();
            }

            Console.WriteLine("----------------------------------------------------------------------");
            Console.WriteLine($"Total executado: {sucessos + falhas} | Sucessos: {sucessos} | Falhas: {falhas}");
            Console.WriteLine("----------------------------------------------------------------------");

            return falhas == 0 ? 0 : 1;
        }
    }
}