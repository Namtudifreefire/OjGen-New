#r "D:\OjGen\src\OjGen.Core\bin\Debug\net10.0\OjGen.Core.dll"
using OjGen.Core;

var result = TestPackageTools.Import("test_array.zip", "test_import_debug", "test", "auto");
System.Console.WriteLine($"Imported: {result.Inputs} inputs, {result.Outputs} outputs");
foreach (var w in result.Warnings) System.Console.WriteLine($"Warning: {w}");
