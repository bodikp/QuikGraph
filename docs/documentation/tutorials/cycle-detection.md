# Cycle Detection

QuikGraph provides simple cycle detection capabilities for directed graphs.

## Basic Usage

```csharp
using QuikGraph;

var graph = new AdjacencyGraph<int, Edge<int>>();
graph.AddVerticesAndEdgeRange(new[]
{
    new Edge<int>(1, 2),
    new Edge<int>(2, 3),
    new Edge<int>(3, 1)  // Creates a cycle
});

// Find a cycle
var cycle = graph.FindCycle();
if (cycle != null)
{
    Console.WriteLine($"Found cycle with {cycle.Count()} edges");
}

// Alternative: Try pattern
if (graph.TryFindCycle(out var foundCycle))
{
    foreach (var edge in foundCycle)
    {
        Console.WriteLine($"{edge.Source} -> {edge.Target}");
    }
}
```

## Algorithm Class

For more control, use the algorithm class directly:

```csharp
using QuikGraph.Algorithms.Search;

var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
algorithm.Compute();

if (algorithm.HasCycle)
{
    var cycle = algorithm.Cycle;
    // Process the cycle edges
}
```

## Notes

- Returns the first cycle found
- Uses depth-first search with back-edge detection
- Stops immediately when a cycle is discovered
- Self-loops are detected as single-edge cycles