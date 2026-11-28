#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronTournament.Presentation
{
    internal static class IsometricGrid
    {
        internal const int TileWidth = 64;
        internal const float HalfTileHeight = TileWidth * .577350269f / 2;
        internal const float WalkFrameSeconds = .2f;
        internal const int WalkFrames = 6;
        internal static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        internal static Vector2 Project(Vector2 cell) =>
            new Vector2((cell.x - cell.y) * TileWidth / 2, (cell.x + cell.y) * HalfTileHeight);

        internal static Vector2Int Unproject(Vector2 point)
        {
            var x = point.x / (TileWidth / 2f);
            var y = point.y / HalfTileHeight;
            return new Vector2Int(Mathf.RoundToInt((x + y) / 2), Mathf.RoundToInt((y - x) / 2));
        }

        internal static void FindPath(Vector2Int origin, Vector2Int target, Func<Vector2Int, bool> walkable, Queue<Vector2Int> path)
        {
            if (!walkable(target) || target == origin) return;
            var previous = new Dictionary<Vector2Int, Vector2Int> { [origin] = origin };
            var candidates = new Queue<Vector2Int>();
            candidates.Enqueue(origin);
            while (candidates.Count > 0 && !previous.ContainsKey(target))
            {
                var cell = candidates.Dequeue();
                foreach (var direction in Directions)
                {
                    var next = cell + direction;
                    if (!walkable(next) || !previous.TryAdd(next, cell)) continue;
                    candidates.Enqueue(next);
                }
            }
            if (!previous.ContainsKey(target)) return;
            var steps = new Stack<Vector2Int>();
            for (var cell = target; cell != origin; cell = previous[cell]) steps.Push(cell);
            foreach (var step in steps) path.Enqueue(step);
        }

        internal static Sprite[,] LoadWalk(string resource)
        {
            var atlas = Resources.Load<Texture2D>(resource);
            if (atlas == null) return null;
            var frames = new Sprite[Directions.Length, WalkFrames + 1];
            var width = atlas.width / frames.GetLength(1);
            var height = atlas.height / frames.GetLength(0);
            for (var direction = 0; direction < frames.GetLength(0); direction++)
                for (var frame = 0; frame < frames.GetLength(1); frame++)
                {
                    var rect = new Rect(frame * width, atlas.height - (direction + 1) * height, width, height);
                    frames[direction, frame] = Sprite.Create(atlas, rect, new Vector2(.5f, 0), 1, 0, SpriteMeshType.FullRect);
                }
            return frames;
        }
    }
}
#endif
