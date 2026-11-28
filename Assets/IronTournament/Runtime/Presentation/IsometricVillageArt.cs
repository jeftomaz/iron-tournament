#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronTournament.Presentation
{
    internal sealed class IsometricVillageArt : IDisposable
    {
        internal enum Tile
        {
            Barrel, Basket, BedWithSpear, Board, Bookcase, Bowl, BrokenBarrel, BrokenCabinet, BrokenPlanks,
            BrokenWall, ChaosSword, Chimney, Circle, Cloak, CornerFence, Crate, CrateAndBarrel, Crown,
            CrumblingLeft, DamagedWall, DarkPlanks, Debris, DishCabinet, DoubleBed, Draft, Embers,
            Envelope, Fallen, FallenChair, FallenRoof, Fence, Firewood, Fog, Food, FullCauldron, Furniture,
            GrassClumps, Gravel, HalfWall, HalfWallLeft, Hatch, Hearth, House1, House2, House3,
            House4, House5, LanternPost, LastStand, LeftInterior, LeftWindow, Meal, MediumPine,
            OldSword, Passage, Pillar, Pinned, Planks, Post, RightInterior, Rock, Root,
            Ruins, Sack, Shadow, Shards, ShortLanternPost, Shrub, SmallPine, SmoothPlanks, Soot, Spark,
            Spear, SplitTable, StackOfCrates, Stain, StainedBed, StoneHeap, StoneMuret,
            Stool, Table, TallPine, Trail, Trunk, Tuft, UnderBed, WallCorner,
            Window, WoodDebris, Worktop
        }

        private readonly Dictionary<Tile, Sprite> sprites = new();
        private readonly Texture2D effects;

        internal IsometricVillageArt()
        {
            var legacy = Resources.Load<Texture2D>("IsometricVillageProps");
            LoadLegacy(legacy, 64, 0,
                (Tile.Rock, 3, 50, 30, 5), (Tile.Fallen, 14, 47, 21, 5), (Tile.Pinned, 15, 25, 42, 4),
                (Tile.UnderBed, 16, 24, 17, 4), (Tile.LastStand, 17, 38, 31, 4),
                (Tile.Trunk, 23, 47, 60, 6), (Tile.Crown, 24, 99, 61, 0),
                (Tile.DoubleBed, 39, 61, 46, 8), (Tile.Shrub, 40, 44, 24, 4), (Tile.Root, 42, 40, 20, 6));
            LoadLegacy(legacy, 128, 576,
                (Tile.Chimney, 9, 28, 38, 4), (Tile.LanternPost, 15, 29, 50, 4),
                (Tile.ShortLanternPost, 16, 28, 46, 4), (Tile.Crate, 17, 22, 22, 4), (Tile.Barrel, 18, 19, 25, 2),
                (Tile.TallPine, 20, 49, 80, 3), (Tile.MediumPine, 21, 40, 63, 3), (Tile.SmallPine, 22, 31, 48, 3),
                (Tile.DishCabinet, 23, 38, 43, 8), (Tile.Bookcase, 26, 35, 43, 7),
                (Tile.StackOfCrates, 27, 29, 33, 5), (Tile.Sack, 28, 20, 20, 4),
                (Tile.BedWithSpear, 29, 54, 45, 6), (Tile.StainedBed, 30, 61, 48, 8),
                (Tile.BrokenBarrel, 32, 28, 24, 4), (Tile.CrateAndBarrel, 33, 42, 31, 5));
            LoadPreview();

            effects = new Texture2D(33, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[33 * 16];
            for (var y = 0; y < 16; y++)
                for (var x = 0; x < 32; x++)
                {
                    var radius = new Vector2((x - 15.5f) / 16, (y - 7.5f) / 8).sqrMagnitude;
                    pixels[y * 33 + x] = new Color32(10, 9, 18, (byte)(Mathf.Clamp01(1 - radius) * 137));
                }
            pixels[32] = Color.white;
            effects.SetPixels32(pixels);
            effects.Apply(false, true);
            sprites[Tile.Shadow] = Sprite.Create(effects, new Rect(0, 0, 32, 16), Vector2.one / 2, 1);
            sprites[Tile.Spark] = Sprite.Create(effects, new Rect(32, 0, 1, 1), Vector2.one / 2, 1);
        }

        internal Sprite this[Tile tile] => sprites[tile];

        private void LoadPreview()
        {
            var atlas = Resources.Load<Texture2D>("VilaMalditaPreview");
            const int width = 128, height = 160, columns = 8;
            var pieces = new Tile?[]
            {
                null, null, null, null, null, null,
                Tile.SmoothPlanks, Tile.Planks, Tile.DarkPlanks, Tile.Hatch, Tile.BrokenPlanks,
                Tile.WallCorner, Tile.RightInterior, Tile.LeftInterior, Tile.Window, Tile.LeftWindow,
                Tile.HalfWall, Tile.HalfWallLeft, Tile.Table, Tile.FallenChair, Tile.BrokenCabinet, Tile.Hearth,
                Tile.WoodDebris, Tile.Meal, Tile.Embers, Tile.Trail, Tile.Draft, Tile.Passage, null, null,
                Tile.DamagedWall, Tile.FallenRoof, Tile.Ruins, Tile.StoneMuret, Tile.CornerFence, Tile.Post,
                Tile.Firewood, Tile.Debris, Tile.StoneHeap, Tile.Tuft, Tile.Gravel,
                Tile.Furniture, Tile.SplitTable, Tile.Shards, Tile.Stool, Tile.Worktop, Tile.Basket, Tile.Board,
                Tile.Bowl, Tile.FullCauldron, Tile.Food, Tile.Cloak, Tile.OldSword, Tile.ChaosSword, Tile.Spear,
                Tile.Circle, Tile.Stain, Tile.Envelope, Tile.Soot, Tile.BrokenWall, Tile.Fence, Tile.GrassClumps,
                Tile.Pillar, Tile.CrumblingLeft, Tile.House1, Tile.House2, Tile.House3, Tile.House4, Tile.House5
            };
            for (var i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] is not Tile tile) continue;
                var rect = new Rect(i % columns * width, atlas.height - (i / columns + 1) * height, width, height);
                sprites[tile] = Sprite.Create(atlas, rect, new Vector2(.5f, 24f / height), 1, 0, SpriteMeshType.FullRect);
            }
            sprites[Tile.Fog] = Sprite.Create(atlas, new Rect(0, 0, 256, 32), Vector2.one / 2, 1);
        }

        private void LoadLegacy(Texture2D atlas, int height, int topOffset,
            params (Tile tile, int index, int width, int height, int pivot)[] pieces)
        {
            foreach (var piece in pieces)
            {
                var rect = new Rect(piece.index % 5 * 128 + (128 - piece.width) / 2,
                    atlas.height - topOffset - (piece.index / 5 + 1) * height, piece.width, piece.height);
                sprites[piece.tile] = Sprite.Create(atlas, rect, new Vector2(.5f, piece.pivot / (float)piece.height),
                    1, 0, SpriteMeshType.FullRect);
            }
        }

        public void Dispose()
        {
            foreach (var sprite in sprites.Values) UnityEngine.Object.Destroy(sprite);
            UnityEngine.Object.Destroy(effects);
        }
    }
}
#endif
