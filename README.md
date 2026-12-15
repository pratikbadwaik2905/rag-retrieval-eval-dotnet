# RAG Retrieval Evaluation for .NET

Compare the document IDs retrieved before and after reranking. This C# command-line sample reports Recall@k, reciprocal rank (RR@k), and binary nDCG@k for each query, plus their averages. The average of per-query reciprocal ranks is MRR@k.

## Quick start

Install the .NET 10 SDK, then run this from the repository:

```sh
dotnet run --file rag-eval.cs
```

The built-in example has two synthetic queries. Reranking improves the first but cannot recover the correct document for the second because it never reaches either ranking. At k = 3 the sample's macro-average recall improves from 0.250 to 0.500.

## Compare your own rankings

Save a JSON array as `cases.json`. Give each case a unique name, list all known relevant IDs, and order both rankings from best to worst.

```json
[
  {
    "name": "refund-window",
    "relevant": ["policy-returns", "policy-refunds"],
    "before": ["shipping", "policy-refunds", "faq"],
    "after": ["policy-refunds", "policy-returns", "shipping"]
  }
]
```

```sh
dotnet run --file rag-eval.cs -- 3 cases.json
```

- **Recall@k** is the fraction of known relevant IDs found in the top k.
- **RR@k** is the inverse rank of the first relevant hit, or zero when there is no hit.
- **nDCG@k** rewards placing more relevant IDs earlier. It compares the observed ranking with an ideal ordering.
- IDs are case-sensitive. A duplicate occupies its original rank slot and earns credit only once. An empty ranking scores zero.

The tool compares retrieval quality. To evaluate whether a generated answer actually uses the retrieved evidence, run a separate answer-quality assessment. The runner executes locally without API credentials, a model server, a database, or third-party NuGet packages.

## Related ASP.NET PB tutorials

- [Build a RAG reranker with ASP.NET Core and Ollama](https://aspdotnetpb.blogspot.com/2026/11/rag-reranking-aspnet-core-10-ollama-cross-encoder.html)
- [Evaluate a RAG application in ASP.NET Core](https://aspdotnetpb.blogspot.com/2026/11/rag-evaluation-aspnet-core-10-csharp.html)
