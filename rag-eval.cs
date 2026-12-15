#:property PublishAot=false

using System.Globalization;
using System.Text.Json;

var cutoff = 3;
if (args.Length > 2 ||
    (args.Length > 0 &&
     (!int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out cutoff) || cutoff < 1)))
{
    Console.Error.WriteLine("Usage: dotnet run --file rag-eval.cs -- [positive-k] [cases.json]");
    return 2;
}

EvaluationCase[] cases;
try
{
    cases = args.Length == 2
        ? JsonSerializer.Deserialize<EvaluationCase[]>(
            File.ReadAllText(args[1]), new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("Expected a JSON array of cases.")
        :
        [
            new("refund-window", ["policy-returns", "policy-refunds"],
                ["shipping", "policy-refunds", "faq"], ["policy-refunds", "policy-returns", "shipping"]),
            new("invoice-copy", ["billing-invoice"],
                ["status", "payments", "shipping"], ["payments", "status", "shipping"])
        ];

    if (cases.Length == 0)
        throw new InvalidDataException("Supply at least one evaluation case.");

    var names = new HashSet<string>(StringComparer.Ordinal);
    foreach (var item in cases)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.Name) || !names.Add(item.Name))
            throw new InvalidDataException("Every case needs a unique, non-empty name.");

        if (item.Relevant is not { Length: > 0 } || item.Before is null || item.After is null ||
            item.Relevant.Concat(item.Before).Concat(item.After).Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException($"{item.Name}: provide relevant, before, and after ID arrays with no blank IDs.");
    }
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

var results = cases.Select(item =>
{
    var relevant = item.Relevant.ToHashSet(StringComparer.Ordinal);
    return (item.Name, Before: Score(item.Before, relevant, cutoff), After: Score(item.After, relevant, cutoff));
}).ToArray();

Console.WriteLine($"Cutoff k = {cutoff}");
Console.WriteLine("Case | Recall before → after | RR before → after | nDCG before → after");
foreach (var item in results)
    Print(item.Name, item.Before, item.After);

Print("Macro average",
    new(results.Average(row => row.Before.Recall), results.Average(row => row.Before.ReciprocalRank),
        results.Average(row => row.Before.Ndcg)),
    new(results.Average(row => row.After.Recall), results.Average(row => row.After.ReciprocalRank),
        results.Average(row => row.After.Ndcg)));
return 0;

static Metrics Score(string[] ranking, HashSet<string> relevant, int cutoff)
{
    var seen = new HashSet<string>(StringComparer.Ordinal);
    var hits = 0;
    var reciprocalRank = 0.0;
    var discountedGain = 0.0;
    for (var index = 0; index < Math.Min(cutoff, ranking.Length); index++)
    {
        var id = ranking[index];
        if (!seen.Add(id) || !relevant.Contains(id))
            continue;

        var rank = index + 1;
        hits++;
        if (hits == 1)
            reciprocalRank = 1.0 / rank;
        discountedGain += 1.0 / Math.Log2(rank + 1.0);
    }

    var idealGain = Enumerable.Range(1, Math.Min(cutoff, relevant.Count))
        .Sum(rank => 1.0 / Math.Log2(rank + 1.0));
    return new((double)hits / relevant.Count, reciprocalRank, discountedGain / idealGain);
}

static void Print(string name, Metrics before, Metrics after) =>
    Console.WriteLine(FormattableString.Invariant(
        $"{name} | {before.Recall:F3} → {after.Recall:F3} | {before.ReciprocalRank:F3} → {after.ReciprocalRank:F3} | {before.Ndcg:F3} → {after.Ndcg:F3}"));

sealed record EvaluationCase(string Name, string[] Relevant, string[] Before, string[] After);
readonly record struct Metrics(double Recall, double ReciprocalRank, double Ndcg);
