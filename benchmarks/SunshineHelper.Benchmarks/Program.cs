using BenchmarkDotNet.Running;

// Usage: dotnet run -c Release --project benchmarks/SunshineHelper.Benchmarks -- --filter "*" --exporters json
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
