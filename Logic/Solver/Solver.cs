//Algorithms contain a lot of repeating code, but I decided to leave it 
//so its easy to see the difference

using System;
using System.Collections.Generic;
using System.Linq;

public class Solver
{
	public SearchTree GetTree(string method, State initial)
	{
		//if initial.IsSolved
		
		if (!Algorithms.TryGetValue(method, out var algorithm))
			throw new ArgumentException("Unknown method: " + method);
		return algorithm(this, initial);
	}

//Heuristics
	public Func<State, int> h = Heuristics.Zero;

	public void SetHeuristic(string name)
	{
		if (!Heuristics.All.TryGetValue(name, out var heuristic))
			throw new ArgumentException("Unknown heuristic: " + name);
		h = heuristic;
	}
	
//Algorithms
	public static readonly Dictionary<string, Func<Solver, State, SearchTree>> Algorithms = new()
	{
		["BFS"]     = (solver, s) => solver.BFS(s),
		["DFS"]     = (solver, s) => solver.DFS(s),
		["IDDFS"]   = (solver, s) => solver.IDDFS(s),
		["Greedy"]  = (solver, s) => solver.Greedy(s),
		["Astar"]   = (solver, s) => solver.Astar(s),
		["SMAstar"] = (solver, s) => solver.SMAstar(s)
	};

	const int IDDFSmaxdepth = 1000;
	const int SMAstarmemlimit = 1000;

	public SearchTree BFS(State initial, bool full = false)
	{
		var tree = new SearchTree(initial);
		var queue = new Queue<State>();
		queue.Enqueue(initial);

		while (queue.Count > 0)
		{
			var cur = queue.Dequeue();
			if(cur.IsSolved() && !full) break;

			foreach (var next in tree.Expand(cur))
				queue.Enqueue(next);
		}
		return tree;
	}

	public SearchTree DFS(State initial, bool full = false)
	{
		var tree = new SearchTree(initial);
		var stack = new Stack<State>();
		stack.Push(initial);

		while (stack.Count > 0)
		{
			var cur = stack.Pop();
		
			if(cur.IsSolved() && !full) break;

			foreach (var next in tree.Expand(cur))
				stack.Push(next);
		}
		return tree;
	}

	//Memory advantage is absent because we keep the full path still. If we drop the storage of entire tree, this 
	//method would guarantee shortest path with smallest memory footprint.
	//MaxOpen is off somewaht because it counts nodes even tho we didnt actually expanded them 
	public SearchTree IDDFS(State initial, int maxDepth = IDDFSmaxdepth)
	{
		var tree = new SearchTree(initial);

		for (int limit = 0; limit <= maxDepth; limit++)
		{
			tree.Clear();

			var stack = new Stack<State>();
			stack.Push(initial);
			bool limitHit = false;

			while (stack.Count > 0)
			{
				var cur = stack.Pop();
				if (cur.IsSolved()) return tree;

				if (tree.DistanceTo(cur) >= limit)
				{
					limitHit = true;
					continue; //we dont reach expannd
				}

				foreach (var next in tree.Expand(cur))
					stack.Push(next);
			}

			if (!limitHit) break; //limit not hit == everything explored
		}
		return tree;
	}  
	
	public SearchTree Greedy(State initial)
	{
		var tree = new SearchTree(initial);
		var queue = new PriorityQueue<State, int>();
		queue.Enqueue(initial, h(initial));

		while (queue.Count > 0)
		{
			var cur = queue.Dequeue();
			if (cur.IsSolved()) break;

			foreach (var next in tree.Expand(cur))
			{
				int priority = h(next);
				queue.Enqueue(next, priority);
			}
		}
		return tree;
	}

	public SearchTree Astar(State initial)
	{
		var tree = new SearchTree(initial);
		var queue = new PriorityQueue<State, int>();
		queue.Enqueue(initial, h(initial) + 0); //g = 0 for initial

		while (queue.Count > 0)
		{
			var cur = queue.Dequeue();
			if (cur.IsSolved()) break; //goal can be found earlier and sit lower in priority. Unlike with other, its important to check this on pop

			var g = tree.DistanceTo(cur);

			foreach (var next in tree.Expand(cur))
			{
				int priority = h(next) + (g + 1);
				queue.Enqueue(next, priority);
			}
		}
		return tree;
	}

	public SearchTree SMAstar(State initial, int memoryLimit = SMAstarmemlimit)
	{
		var tree = new SearchTree(initial);
		var queue = new PriorityQueue<State, int>();
		queue.Enqueue(initial, h(initial));

		while (queue.Count > 0)
		{
			queue.TryDequeue(out var cur, out int curF); //cuz we need f
			if (!tree.Contains(cur)) continue; // Skip states that have already been pruned from the tree
			if (cur.IsSolved()) break;

			int g = tree.DistanceTo(cur);

			foreach (var next in tree.Expand(cur))
			{
				int priority = h(next) + (g + 1);
				int f = Math.Max(curF, priority); // Keep f from decreasing when regenerating a node whose subtree was previously forgotten.
				queue.Enqueue(next, f);
			}

			// Cut over memory limit
			while (tree.VisitedCount > memoryLimit)
			{
				// Find the worst node
				var worst = queue.UnorderedItems.MaxBy(item => item.Priority); 

				//hack to delete arbitrary element
				queue = new PriorityQueue<State, int>(
					queue.UnorderedItems
						.Where(item => !item.Element.Equals(worst.Element))
						.Select(item => (item.Element, item.Priority))
				);

				var parents = tree.GetParents(worst.Element);

				// Update parent priority 
				if (parents.Count > 0)
				{
					var parent = parents[0];

					int parentF = Math.Max(
						h(parent) + tree.DistanceTo(parent),
						worst.Priority
					);

					//hack to change arbitrary element
					queue = new PriorityQueue<State, int>(
						queue.UnorderedItems
							.Where(item => !item.Element.Equals(parent))
							.Select(item => (item.Element, item.Priority))
					);

					queue.Enqueue(parent, parentF);
				}

				tree.DropBranch(worst.Element);
				//drop droped from queue
				var newQueue = new PriorityQueue<State, int>();
				foreach (var item in queue.UnorderedItems)
				{
					if (tree.Contains(item.Element))
						newQueue.Enqueue(item.Element, item.Priority);
				}
				queue = newQueue;
			}
		}
		return tree;
	}
}
