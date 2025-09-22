using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using QuikGraph.Algorithms.Services;

namespace QuikGraph.Algorithms.Search
{
    /// <summary>
    /// Algorithm that detects and finds cycles in a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">Vertex type.</typeparam>
    /// <typeparam name="TEdge">Edge type.</typeparam>
    public sealed class CycleDetectionAlgorithm<TVertex, TEdge> : AlgorithmBase<IVertexListGraph<TVertex, TEdge>>
        where TEdge : IEdge<TVertex>
    {
        private readonly Dictionary<TVertex, TVertex> _predecessors;
        private readonly Dictionary<TVertex, GraphColor> _colors;
        private ICollection<TEdge> _currentCycle;

        /// <summary>
        /// Initializes a new instance of the <see cref="CycleDetectionAlgorithm{TVertex,TEdge}"/> class.
        /// </summary>
        /// <param name="visitedGraph">Graph to visit.</param>
        /// <exception cref="T:System.ArgumentNullException"><paramref name="visitedGraph"/> is <see langword="null"/>.</exception>
        public CycleDetectionAlgorithm([NotNull] IVertexListGraph<TVertex, TEdge> visitedGraph)
            : base(visitedGraph)
        {
            _predecessors = new Dictionary<TVertex, TVertex>();
            _colors = new Dictionary<TVertex, GraphColor>();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CycleDetectionAlgorithm{TVertex,TEdge}"/> class.
        /// </summary>
        /// <param name="host">Host to use if set, otherwise use this reference.</param>
        /// <param name="visitedGraph">Graph to visit.</param>
        /// <exception cref="T:System.ArgumentNullException"><paramref name="visitedGraph"/> is <see langword="null"/>.</exception>
        public CycleDetectionAlgorithm(
            [CanBeNull] IAlgorithmComponent host,
            [NotNull] IVertexListGraph<TVertex, TEdge> visitedGraph)
            : base(host, visitedGraph)
        {
            _predecessors = new Dictionary<TVertex, TVertex>();
            _colors = new Dictionary<TVertex, GraphColor>();
        }

        /// <summary>
        /// Gets a value indicating whether a cycle has been found.
        /// </summary>
        public bool HasCycle => _currentCycle != null && _currentCycle.Count > 0;

        /// <summary>
        /// Gets the cycle found by the algorithm, or null if no cycle exists.
        /// </summary>
        [CanBeNull]
        public ICollection<TEdge> Cycle => _currentCycle?.ToArray();

        /// <summary>
        /// Fired when a cycle is detected.
        /// </summary>
        public event EdgeAction<TVertex, TEdge> CycleDetected;

        private void OnCycleDetected([NotNull] TEdge backEdge)
        {
            CycleDetected?.Invoke(backEdge);
        }

        #region AlgorithmBase<TGraph>

        /// <inheritdoc />
        protected override void Initialize()
        {
            base.Initialize();
            
            _predecessors.Clear();
            _colors.Clear();
            _currentCycle = null;

            // Initialize all vertices as white (unvisited)
            foreach (var vertex in VisitedGraph.Vertices)
            {
                _colors[vertex] = GraphColor.White;
            }
        }

        /// <inheritdoc />
        protected override void InternalCompute()
        {
            var dfs = new DepthFirstSearchAlgorithm<TVertex, TEdge>(VisitedGraph, _colors);
            
            try
            {
                // Track predecessors for cycle reconstruction
                dfs.TreeEdge += edge => _predecessors[edge.Target] = edge.Source;
                
                // When we find a back edge, we've found a cycle
                dfs.BackEdge += OnBackEdgeFound;
                
                dfs.Compute();
            }
            finally
            {
                dfs.TreeEdge -= edge => _predecessors[edge.Target] = edge.Source;
                dfs.BackEdge -= OnBackEdgeFound;
            }
        }

        #endregion

        private void OnBackEdgeFound([NotNull] TEdge backEdge)
        {
            // Build the cycle from the back edge
            _currentCycle = BuildCycleFromBackEdge(backEdge);
            OnCycleDetected(backEdge);
            
            // Stop the search by throwing cancellation
            ThrowIfCancellationRequested();
        }

        [NotNull]
        private ICollection<TEdge> BuildCycleFromBackEdge([NotNull] TEdge backEdge)
        {
            var cycle = new List<TEdge>();
            var current = backEdge.Source;
            var target = backEdge.Target;

            // Trace back from source to target to build the cycle path
            while (!EqualityComparer<TVertex>.Default.Equals(current, target))
            {
                if (!_predecessors.TryGetValue(current, out var predecessor))
                    break;

                // Find the edge from predecessor to current
                var edge = VisitedGraph.OutEdges(predecessor)
                    .FirstOrDefault(e => EqualityComparer<TVertex>.Default.Equals(e.Target, current));
                
                if (edge != null)
                {
                    cycle.Insert(0, edge); // Insert at beginning to maintain order
                }

                current = predecessor;
            }

            // Add the back edge to complete the cycle
            cycle.Add(backEdge);
            
            return cycle;
        }
    }
}