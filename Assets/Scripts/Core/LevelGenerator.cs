using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace ColorMelt.Core
{
    /// <summary>
    /// Builds a random level from a seed and keeps it only if the solver
    /// finds a solution of the wanted length. The same seed always gives the
    /// same level, so a daily puzzle can be rebuilt from the date alone.
    /// Mirrors the script that generated levels 12-100.
    /// </summary>
    public static class LevelGenerator
    {
        private const int MaxBlocksPerRoute = 2;
        private const float SingleBlockPosition = 0.85f;
        private static readonly float[] PairPositions = { 0.62f, 0.88f };

        // Weighted pool of source paints: pigments are the most common.
        private static readonly ColorType[] SourcePool =
        {
            ColorType.Red, ColorType.Red, ColorType.Red,
            ColorType.Blue, ColorType.Blue, ColorType.Blue,
            ColorType.Yellow, ColorType.Yellow, ColorType.Yellow,
            ColorType.White, ColorType.White, ColorType.White,
            ColorType.Black, ColorType.Black, ColorType.Black,
            ColorType.Purple, ColorType.Purple,
            ColorType.Green, ColorType.Green,
            ColorType.Orange, ColorType.Orange,
            ColorType.Pink, ColorType.SkyBlue, ColorType.Cream
        };

        public struct Settings
        {
            public int routes;
            public int minBlocks;
            public int maxBlocks;
            public int minOptimal;
            public int maxOptimal;
            /// <summary>Moves given on top of the optimal solution.</summary>
            public int extraMoves;
            public int maxAttempts;
        }

        /// <summary>
        /// A solvable level for the seed, or null if no candidate within
        /// maxAttempts had an optimal solution in [minOptimal, maxOptimal].
        /// The level is a runtime instance, not an asset.
        /// </summary>
        public static LevelData Generate(int seed, Settings settings)
        {
            var random = new Random(seed);
            var level = ScriptableObject.CreateInstance<LevelData>();
            level.name = $"Generated {seed}";

            for (var attempt = 0; attempt < settings.maxAttempts; attempt++)
            {
                if (!TryFill(level, random, settings)) continue;

                // Nothing may melt before the first move.
                if (new FlowModel(level).FindMeltable().Count > 0) continue;

                var solution = LevelSolver.Solve(level);
                if (solution == null || solution.Count < settings.minOptimal || solution.Count > settings.maxOptimal)
                    continue;

                level.optimalMoves = solution.Count;
                level.maxMoves = solution.Count + settings.extraMoves;
                return level;
            }

            UnityEngine.Object.Destroy(level);
            return null;
        }

        private static bool TryFill(LevelData level, Random random, Settings settings)
        {
            var count = settings.routes;
            var sources = new ColorType[count];
            for (var route = 0; route < count; route++)
            {
                sources[route] = SourcePool[random.Next(SourcePool.Length)];
                // Two equal neighbours make one of them pointless.
                if (route > 0 && sources[route] == sources[route - 1]) return false;
            }

            var blocks = new List<ColorType>[count];
            for (var route = 0; route < count; route++)
                blocks[route] = new List<ColorType>();

            var slots = new List<int>();
            for (var route = 0; route < count; route++)
                for (var slot = 0; slot < MaxBlocksPerRoute; slot++)
                    slots.Add(route);
            Shuffle(slots, random);

            var blockCount = random.Next(settings.minBlocks, settings.maxBlocks + 1);
            for (var index = 0; index < blockCount && index < slots.Count; index++)
            {
                var route = slots[index];
                var options = MixedColours(sources, route);
                if (options.Count == 0) return false;
                blocks[route].Add(options[random.Next(options.Count)]);
            }

            for (var route = 0; route < count; route++)
                if (blocks[route].Count == 2 && blocks[route][0] == blocks[route][1] && random.NextDouble() < 0.7)
                    return false;

            level.routes.Clear();
            for (var route = 0; route < count; route++)
            {
                var data = new RouteData { color = sources[route] };
                for (var block = 0; block < blocks[route].Count; block++)
                    data.blocks.Add(new BlockData
                    {
                        color = blocks[route][block],
                        position = blocks[route].Count == 1 ? SingleBlockPosition : PairPositions[block]
                    });
                level.routes.Add(data);
            }
            return true;
        }

        /// <summary>
        /// Mixed colours (two or more pigments) that the channel can hold: the
        /// mix of any non-empty set of its own and its neighbours' sources.
        /// </summary>
        private static List<ColorType> MixedColours(ColorType[] sources, int route)
        {
            var pool = new List<ColorType>(3);
            for (var neighbour = route - 1; neighbour <= route + 1; neighbour++)
                if (neighbour >= 0 && neighbour < sources.Length)
                    pool.Add(sources[neighbour]);

            var result = new List<ColorType>();
            for (var mask = 1; mask < 1 << pool.Count; mask++)
            {
                var paint = ColorType.None;
                for (var bit = 0; bit < pool.Count; bit++)
                    if ((mask & (1 << bit)) != 0)
                        paint = paint.Mix(pool[bit]);
                if (paint != ColorType.Mud && paint.PigmentCount() >= 2 && !result.Contains(paint))
                    result.Add(paint);
            }
            result.Sort();
            return result;
        }

        private static void Shuffle<T>(IList<T> list, Random random)
        {
            for (var index = list.Count - 1; index > 0; index--)
            {
                var other = random.Next(index + 1);
                (list[index], list[other]) = (list[other], list[index]);
            }
        }
    }
}
