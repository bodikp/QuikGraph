using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using NUnit.Framework;
using QuikGraph.Algorithms.Search;
using static QuikGraph.Tests.Algorithms.AlgorithmTestHelpers;
using static QuikGraph.Tests.GraphTestHelpers;

namespace QuikGraph.Tests.Algorithms.Search
{
    /// <summary>
    /// Tests for <see cref="CycleDetectionAlgorithm{TVertex,TEdge}"/>.
    /// </summary>
    [TestFixture]
    internal sealed class CycleDetectionAlgorithmTests
    {
        [Test]
        public void Constructor()
        {
            var graph = new AdjacencyGraph<int, Edge<int>>();
            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
            AssertAlgorithmProperties(algorithm, graph);

            algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(null, graph);
            AssertAlgorithmProperties(algorithm, graph);

            #region Local function

            void AssertAlgorithmProperties<TVertex, TEdge>(
                CycleDetectionAlgorithm<TVertex, TEdge> algo,
                IVertexListGraph<TVertex, TEdge> g)
                where TEdge : IEdge<TVertex>
            {
                AssertAlgorithmState(algo, g);
                Assert.IsFalse(algo.HasCycle);
                Assert.IsNull(algo.Cycle);
            }

            #endregion
        }

        [Test]
        public void Constructor_Throws()
        {
            // ReSharper disable once ObjectCreationAsStatement
            // ReSharper disable once AssignNullToNotNullAttribute
            Assert.Throws<ArgumentNullException>(
                () => new CycleDetectionAlgorithm<int, Edge<int>>(null));

            // ReSharper disable once ObjectCreationAsStatement
            // ReSharper disable once AssignNullToNotNullAttribute
            Assert.Throws<ArgumentNullException>(
                () => new CycleDetectionAlgorithm<int, Edge<int>>(null, null));
        }

        #region Test Cases

        [NotNull, ItemNotNull]
        private static IEnumerable<TestCaseData> CycleDetectionTestCases
        {
            [UsedImplicitly]
            get
            {
                // No cycle - empty graph
                yield return new TestCaseData(new AdjacencyGraph<int, Edge<int>>())
                {
                    TestName = "Empty graph",
                    ExpectedResult = false
                };

                // No cycle - single vertex
                var singleVertexGraph = new AdjacencyGraph<int, Edge<int>>();
                singleVertexGraph.AddVertex(1);
                yield return new TestCaseData(singleVertexGraph)
                {
                    TestName = "Single vertex",
                    ExpectedResult = false
                };

                // No cycle - linear path
                var linearGraph = new AdjacencyGraph<int, Edge<int>>();
                linearGraph.AddVerticesAndEdgeRange(new[]
                {
                    new Edge<int>(1, 2),
                    new Edge<int>(2, 3),
                    new Edge<int>(3, 4)
                });
                yield return new TestCaseData(linearGraph)
                {
                    TestName = "Linear path",
                    ExpectedResult = false
                };

                // Self loop
                var selfLoopGraph = new AdjacencyGraph<int, Edge<int>>();
                selfLoopGraph.AddVerticesAndEdgeRange(new[]
                {
                    new Edge<int>(1, 1)
                });
                yield return new TestCaseData(selfLoopGraph)
                {
                    TestName = "Self loop",
                    ExpectedResult = true
                };

                // Simple cycle
                var simpleCycleGraph = new AdjacencyGraph<int, Edge<int>>();
                simpleCycleGraph.AddVerticesAndEdgeRange(new[]
                {
                    new Edge<int>(1, 2),
                    new Edge<int>(2, 3),
                    new Edge<int>(3, 1)
                });
                yield return new TestCaseData(simpleCycleGraph)
                {
                    TestName = "Simple 3-vertex cycle",
                    ExpectedResult = true
                };

                // Complex graph with cycle
                var complexGraph = new AdjacencyGraph<int, Edge<int>>();
                complexGraph.AddVerticesAndEdgeRange(new[]
                {
                    new Edge<int>(1, 2),
                    new Edge<int>(2, 3),
                    new Edge<int>(3, 4),
                    new Edge<int>(4, 2), // Creates cycle: 2 -> 3 -> 4 -> 2
                    new Edge<int>(1, 5)
                });
                yield return new TestCaseData(complexGraph)
                {
                    TestName = "Complex graph with cycle",
                    ExpectedResult = true
                };

                // Tree structure (no cycles)
                var treeGraph = new AdjacencyGraph<int, Edge<int>>();
                treeGraph.AddVerticesAndEdgeRange(new[]
                {
                    new Edge<int>(1, 2),
                    new Edge<int>(1, 3),
                    new Edge<int>(2, 4),
                    new Edge<int>(2, 5),
                    new Edge<int>(3, 6)
                });
                yield return new TestCaseData(treeGraph)
                {
                    TestName = "Tree structure",
                    ExpectedResult = false
                };

                // Multiple cycles - should find one
                var multipleCyclesGraph = new AdjacencyGraph<int, Edge<int>>();
                multipleCyclesGraph.AddVerticesAndEdgeRange(new[]
                {
                    new Edge<int>(1, 2),
                    new Edge<int>(2, 1), // First cycle: 1 -> 2 -> 1
                    new Edge<int>(3, 4),
                    new Edge<int>(4, 5),
                    new Edge<int>(5, 3)  // Second cycle: 3 -> 4 -> 5 -> 3
                });
                yield return new TestCaseData(multipleCyclesGraph)
                {
                    TestName = "Multiple cycles",
                    ExpectedResult = true
                };
            }
        }

        #endregion

        [TestCaseSource(nameof(CycleDetectionTestCases))]
        public bool CycleDetection([NotNull] AdjacencyGraph<int, Edge<int>> graph)
        {
            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
            algorithm.Compute();

            if (algorithm.HasCycle)
            {
                Assert.IsNotNull(algorithm.Cycle);
                Assert.IsTrue(algorithm.Cycle.Count > 0);
                ValidateCycle(graph, algorithm.Cycle);
            }
            else
            {
                Assert.IsNull(algorithm.Cycle);
            }

            return algorithm.HasCycle;
        }

        [Test]
        public void CycleDetection_Events()
        {
            var graph = new AdjacencyGraph<int, Edge<int>>();
            graph.AddVerticesAndEdgeRange(new[]
            {
                new Edge<int>(1, 2),
                new Edge<int>(2, 3),
                new Edge<int>(3, 1)
            });

            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
            bool cycleDetectedEventFired = false;
            Edge<int> detectedBackEdge = null;

            algorithm.CycleDetected += edge =>
            {
                cycleDetectedEventFired = true;
                detectedBackEdge = edge;
            };

            algorithm.Compute();

            Assert.IsTrue(cycleDetectedEventFired);
            Assert.IsNotNull(detectedBackEdge);
            Assert.IsTrue(algorithm.HasCycle);
        }

        [Test]
        public void CycleContent_SimpleTriangle()
        {
            var graph = new AdjacencyGraph<int, Edge<int>>();
            var edges = new[]
            {
                new Edge<int>(1, 2),
                new Edge<int>(2, 3),
                new Edge<int>(3, 1)
            };
            graph.AddVerticesAndEdgeRange(edges);

            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
            algorithm.Compute();

            Assert.IsTrue(algorithm.HasCycle);
            Assert.IsNotNull(algorithm.Cycle);

            var cycle = algorithm.Cycle.ToArray();
            Assert.AreEqual(3, cycle.Length);

            // Verify the cycle forms a valid path
            ValidateCycle(graph, cycle);
        }

        [Test]
        public void CycleContent_SelfLoop()
        {
            var graph = new AdjacencyGraph<int, Edge<int>>();
            var selfLoopEdge = new Edge<int>(1, 1);
            graph.AddVerticesAndEdge(selfLoopEdge);

            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
            algorithm.Compute();

            Assert.IsTrue(algorithm.HasCycle);
            Assert.IsNotNull(algorithm.Cycle);

            var cycle = algorithm.Cycle.ToArray();
            Assert.AreEqual(1, cycle.Length);
            Assert.AreEqual(selfLoopEdge, cycle[0]);
        }

        [Test]
        public void CycleContent_ComplexGraph()
        {
            var graph = new AdjacencyGraph<int, Edge<int>>();
            graph.AddVerticesAndEdgeRange(new[]
            {
                new Edge<int>(1, 2),
                new Edge<int>(2, 3),
                new Edge<int>(3, 4),
                new Edge<int>(4, 2), // Creates cycle: 2 -> 3 -> 4 -> 2
                new Edge<int>(1, 5),
                new Edge<int>(5, 6)
            });

            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
            algorithm.Compute();

            Assert.IsTrue(algorithm.HasCycle);
            Assert.IsNotNull(algorithm.Cycle);

            var cycle = algorithm.Cycle.ToArray();
            Assert.IsTrue(cycle.Length >= 3); // Should be the 3-vertex cycle

            // Verify the cycle forms a valid path
            ValidateCycle(graph, cycle);

            // Check that the cycle involves vertices 2, 3, 4
            var cycleVertices = cycle.SelectMany(e => new[] { e.Source, e.Target }).Distinct().ToArray();
            CollectionAssert.IsSubsetOf(cycleVertices, new[] { 2, 3, 4 });
        }

        private static void ValidateCycle<TVertex, TEdge>([NotNull] IVertexListGraph<TVertex, TEdge> graph, [NotNull] IEnumerable<TEdge> cycle)
            where TEdge : IEdge<TVertex>
        {
            var cycleEdges = cycle.ToArray();
            Assert.IsTrue(cycleEdges.Length > 0, "Cycle should not be empty");

            // All edges in cycle should exist in the graph
            foreach (var edge in cycleEdges)
            {
                Assert.IsTrue(graph.ContainsEdge(edge.Source, edge.Target), $"Edge {edge} should exist in graph");
            }

            // Cycle should form a valid path (each edge's target should be the next edge's source)
            for (int i = 0; i < cycleEdges.Length; i++)
            {
                var currentEdge = cycleEdges[i];
                var nextEdge = cycleEdges[(i + 1) % cycleEdges.Length]; // Wrap around for last edge

                Assert.AreEqual(currentEdge.Target, nextEdge.Source, 
                    $"Cycle should be continuous: edge {currentEdge} target should match next edge {nextEdge} source");
            }
        }

        [Test]
        public void CycleDetection_Compute_DoesNotThrow()
        {
            var emptyGraph = new AdjacencyGraph<int, Edge<int>>();
            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(emptyGraph);
            Assert.DoesNotThrow(() => algorithm.Compute());

            var graph = new AdjacencyGraph<int, Edge<int>>();
            graph.AddVerticesAndEdgeRange(new[]
            {
                new Edge<int>(0, 1),
                new Edge<int>(1, 1),
                new Edge<int>(1, 2),
                new Edge<int>(2, 1)
            });

            algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
            Assert.DoesNotThrow(() => algorithm.Compute());
        }

        [Test]
        public void CycleDetection_MultipleRuns()
        {
            var graph = new AdjacencyGraph<int, Edge<int>>();
            graph.AddVerticesAndEdgeRange(new[]
            {
                new Edge<int>(1, 2),
                new Edge<int>(2, 3),
                new Edge<int>(3, 1)
            });

            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);

            // First run
            algorithm.Compute();
            Assert.IsTrue(algorithm.HasCycle);
            var firstCycle = algorithm.Cycle;

            // Second run should produce same result
            algorithm.Compute();
            Assert.IsTrue(algorithm.HasCycle);
            var secondCycle = algorithm.Cycle;

            Assert.AreEqual(firstCycle.Count, secondCycle.Count);
        }

        [Test]
        public void CycleDetection_GraphWithoutCycles()
        {
            var graph = new AdjacencyGraph<int, Edge<int>>();
            graph.AddVerticesAndEdgeRange(new[]
            {
                new Edge<int>(1, 2),
                new Edge<int>(2, 3),
                new Edge<int>(1, 4),
                new Edge<int>(4, 5)
            });

            var algorithm = new CycleDetectionAlgorithm<int, Edge<int>>(graph);
            algorithm.Compute();

            Assert.IsFalse(algorithm.HasCycle);
            Assert.IsNull(algorithm.Cycle);
        }
    }
}