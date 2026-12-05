using System.Globalization;
using System.Text;

namespace ProjectManagement.ConsoleApp.Benchmark;

// Модуль збереження результатів вимірювань у CSV (етап 4).
// Розділювач ';' — так файл відкривається в Excel з українською локаллю,
// де кома є десятковим розділювачем. Числа пишуться з InvariantCulture (крапка),
// тому файл однаково читається і Excel, і pandas (sep=';').
public static class BenchmarkCsvWriter
{
    public const string FileName = "benchmark_results.csv";

    private const char Separator = ';';

    public static string Header => string.Join(Separator,
        "Algorithm", "DataSet", "Size", "Comparisons", "Swaps", "Milliseconds", "SortedCorrectly");

    public static string FormatRow(BenchmarkRow row) => string.Join(Separator,
        row.Algorithm,
        row.DataSet,
        row.Size.ToString(CultureInfo.InvariantCulture),
        row.Comparisons.ToString(CultureInfo.InvariantCulture),
        row.Swaps.ToString(CultureInfo.InvariantCulture),
        row.Milliseconds.ToString("F3", CultureInfo.InvariantCulture),
        row.SortedCorrectly ? "true" : "false");

    // Файл кладемо в корінь рішення (поруч із .sln), а не в bin/Debug,
    // щоб результат бенчмарку легко знайти й додати до звіту.
    public static string ResolveOutputPath()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

        while (directory is not null)
        {
            if (directory.EnumerateFiles("*.sln").Any())
                return Path.Combine(directory.FullName, FileName);

            directory = directory.Parent;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), FileName);
    }

    // BOM потрібен, щоб Excel правильно визначив UTF-8.
    public static StreamWriter CreateWriter(string path) =>
        new(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
}
