using UnityEngine;
using UnityEngine.UI;

namespace IronTournament.Presentation
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StoryArenaAtmosphere : Graphic
    {
        public enum Style
        {
            ForestSpores, GraveDust, ForgeSparks, HallEmbers, SpectralWisps,
            VenomHaze, PrisonDrips, AcidBubbles, TreasureGlints, LibraryAsh,
            BoneShards, ProjectionFlare, StatueGleams, KingCinders, DimensionalRifts
        }

        private enum Shape { Mote, Trail, Glint, Ring, Shard }

        private const int Grid = 128;
        private const int FramesPerSecond = 6;
        private int frame = -1;
        private Style style;

        internal void SetStyle(Style value)
        {
            style = value;
            raycastTarget = false;
            SetVerticesDirty();
        }

        private void Update()
        {
            var next = Mathf.FloorToInt(Time.unscaledTime * FramesPerSecond);
            if (next == frame) return;
            frame = next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var (shape, light, shadow, dx, dy, count) = style switch
            {
                Style.ForestSpores => (Shape.Mote, 0xc6dd75u, 0x4d815bu, 13, 19, 18),
                Style.GraveDust => (Shape.Mote, 0xc8c4a8u, 0x7389a6u, 24, 5, 22),
                Style.ForgeSparks => (Shape.Trail, 0xffb141u, 0xd84b2au, 25, 29, 23),
                Style.HallEmbers => (Shape.Shard, 0xff8b42u, 0xb93540u, -18, 36, 22),
                Style.SpectralWisps => (Shape.Shard, 0xbbeeffu, 0x4e8dcau, -23, 18, 23),
                Style.VenomHaze => (Shape.Mote, 0x68f2b9u, 0x247563u, -16, 9, 20),
                Style.PrisonDrips => (Shape.Trail, 0x88dbebu, 0x315b81u, 0, -41, 20),
                Style.AcidBubbles => (Shape.Ring, 0xd6e966u, 0x799238u, 7, 18, 22),
                Style.TreasureGlints => (Shape.Glint, 0xffec86u, 0xcb7c32u, 3, 9, 18),
                Style.LibraryAsh => (Shape.Mote, 0xc986c4u, 0x73405fu, -12, -22, 22),
                Style.BoneShards => (Shape.Shard, 0xe9caa4u, 0x9f585fu, 25, -9, 20),
                Style.ProjectionFlare => (Shape.Trail, 0x9dff54u, 0x47793bu, 28, 19, 24),
                Style.StatueGleams => (Shape.Glint, 0xf8d49fu, 0xa75c46u, -6, -8, 18),
                Style.KingCinders => (Shape.Trail, 0xff6142u, 0x9d2847u, -13, 39, 24),
                _ => (Shape.Shard, 0xffd68bu, 0xda3850u, 34, -23, 26)
            };

            var rect = rectTransform.rect;
            var pixel = rect.size / Grid;
            for (var i = 0; i < count; i++)
            {
                var seed = (uint)(i + 1 + (int)style * 41);
                var lifetime = 14 + Sample(seed, 1, 16);
                var age = (Mathf.Max(0, frame) + Sample(seed, 2, lifetime)) % lifetime;
                var progress = (float)age / lifetime;
                var x = Sample(seed, 3, Grid) + Mathf.RoundToInt(dx * progress);
                var y = Sample(seed, 4, Grid) + Mathf.RoundToInt(dy * progress);
                var size = 1 + Sample(seed, 5, 2);
                var opacity = Mathf.Min(1f, Mathf.Min(age / 3f, (lifetime - age) / 5f));
                var color = Tint(size == 1 ? shadow : light, opacity);
                var tail = Tint(shadow, opacity * .65f);

                switch (shape)
                {
                    case Shape.Trail:
                        Quad(x, y, size, size, color);
                        Quad(x - (dx > 0 ? 1 : 0), y + (dy > 0 ? -2 : size), 1, 2, tail);
                        break;
                    case Shape.Glint:
                        Quad(x - size, y, 2 * size + 1, 1, tail);
                        Quad(x, y - size, 1, 2 * size + 1, tail);
                        Quad(x, y, 1, 1, color);
                        break;
                    case Shape.Ring:
                        var width = 2 + Mathf.FloorToInt(2 * progress);
                        Quad(x + 1, y, width, 1, tail);
                        Quad(x + 1, y + width + 1, width, 1, color);
                        Quad(x, y + 1, 1, width, tail);
                        Quad(x + width + 1, y + 1, 1, width, tail);
                        break;
                    case Shape.Shard:
                        var step = dx < 0 ? 1 : -1;
                        Quad(x, y, size + 1, 1, color);
                        Quad(x + step, y - 1, size + 1, 1, tail);
                        break;
                    default:
                        Quad(x, y, size, size, color);
                        break;
                }
            }

            void Quad(int x, int y, int width, int height, Color32 color)
            {
                var left = Mathf.Clamp(x, 0, Grid);
                var bottom = Mathf.Clamp(y, 0, Grid);
                var right = Mathf.Clamp(x + width, 0, Grid);
                var top = Mathf.Clamp(y + height, 0, Grid);
                if (left == right || bottom == top || color.a == 0) return;
                var index = mesh.currentVertCount;
                mesh.AddVert(new Vector3(rect.xMin + left * pixel.x, rect.yMin + bottom * pixel.y), color, Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMin + left * pixel.x, rect.yMin + top * pixel.y), color, Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMin + right * pixel.x, rect.yMin + top * pixel.y), color, Vector2.zero);
                mesh.AddVert(new Vector3(rect.xMin + right * pixel.x, rect.yMin + bottom * pixel.y), color, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index + 2, index + 3, index);
            }
        }

        private static int Sample(uint seed, uint channel, int range)
        {
            var hash = unchecked((seed + channel * 374761393u) * 668265263u);
            hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
            return (int)((hash ^ (hash >> 16)) % (uint)range);
        }

        private static Color32 Tint(uint rgb, float opacity) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(185 * opacity));
    }
}
