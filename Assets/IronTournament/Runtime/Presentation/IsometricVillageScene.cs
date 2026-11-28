#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static IronTournament.Presentation.IsometricGrid;
using Tile = IronTournament.Presentation.IsometricVillageArt.Tile;

namespace IronTournament.Presentation
{
    public sealed class IsometricVillageScene : MonoBehaviour, IPointerClickHandler
    {
        public enum Area { Arrival, Street, Room, Bedroom }

        public sealed class Position
        {
            public Vector2Int Cell;
            internal int Facing;
            public bool Overview { get; internal set; }
            public Position(Vector2Int cell) => Cell = cell;
        }

        private static readonly (Vector2Int corner, bool leftDoor, Tile sprite)[] Houses =
        {
            (new Vector2Int(1, 4), false, Tile.House1), (new Vector2Int(4, 1), true, Tile.House2),
            (new Vector2Int(3, 7), false, Tile.House3), (new Vector2Int(7, 3), true, Tile.House4),
            (new Vector2Int(7, 7), false, Tile.House5)
        };

        private const int WorldLayer = 30;
        private const int TextureSize = 640;
        private static readonly int CameraGround = Shader.PropertyToID("_CameraGround");
        private static readonly int GridBounds = Shader.PropertyToID("_GridBounds");
        private readonly List<(Light2D light, float intensity, float phase)> flames = new();
        private readonly List<(Transform fly, Vector2 center, float phase)> flies = new();
        private readonly List<(Vector2Int cell, Vector2 point, Button button)> actions = new();
        private readonly List<SpriteRenderer> canopies = new();
        private readonly List<(SpriteRenderer sprite, Vector2 origin, float phase)> mist = new();
        private readonly HashSet<Vector2Int> solid = new();
        private readonly Queue<Vector2Int> path = new();
        private IsometricVillageArt art;
        private Transform world, shadow;
        private RectTransform stage;
        private Material litMaterial, edgeMaterial;
        private RenderTexture target;
        private Camera villageCamera;
        private SpriteRenderer hero;
        private Sprite[,] steps;
        private Position position;
        private Vector2 displayCell, cameraCenter, overviewCenter, cameraVelocity;
        private float cameraHalf, overviewHalf, explorationHalf, walkTime;
        private int width, height;
        private bool outdoors, arrival;

        public void Initialize(Area area, int house, bool inspected, bool mage, Position player, bool portrait)
        {
            stage = (RectTransform)transform;
            position = player;
            displayCell = player.Cell;
            art = new IsometricVillageArt();
            steps = LoadWalk(mage ? "IsometricMageWalk" : "IsometricWarriorWalk");
            var litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (litShader != null) litMaterial = new Material(litShader);
            world = new GameObject("Vila isométrica · Mundo").transform;
            world.position = new Vector3(4096, 0, 0);
            arrival = area == Area.Arrival;
            outdoors = area is Area.Arrival or Area.Street;
            (width, height) = outdoors ? (10, 10) : area == Area.Bedroom ? (4, 4) : (5, 5);
            overviewCenter = area switch
            {
                Area.Arrival or Area.Street => new Vector2(0, 175),
                Area.Bedroom => new Vector2(0, 79),
                _ => new Vector2(0, 98)
            };
            overviewHalf = area switch { Area.Arrival or Area.Street => 350, Area.Bedroom => 151, _ => 183 };
            explorationHalf = arrival ? (portrait ? 145 : 167) : (portrait ? 165 : 196);
            cameraCenter = overviewCenter;
            cameraHalf = overviewHalf;
            CreateCamera();
            Ambient(outdoors ? new Color(.79f, .85f, 1f) : new Color(.76f, .82f, 1f), outdoors ? .91f : .89f);

            if (outdoors) BuildStreet();
            else BuildInterior(house, area == Area.Bedroom, inspected);

            hero = Sprite("Protagonista", steps[player.Facing, 0], Vector2.zero, 0);
            hero.transform.localScale = Vector3.one * (mage ? .71f : .65f);
            shadow = Piece("Sombra do protagonista", Tile.Shadow, Vector2.zero, -999, unlit: true).transform;
            shadow.localScale = new Vector3(.76f, .57f, 1);
            PlaceHero();
            ApplyCamera(true);
            GetComponent<Image>().raycastTarget = true;
        }

        public static Vector2Int DoorCell(int slot)
        {
            var (corner, left, _) = Houses[slot];
            return corner - (left ? Vector2Int.right : Vector2Int.up);
        }

        public static Vector2 DoorMarker(int slot)
        {
            var (corner, left, _) = Houses[slot];
            return Project(corner - Vector2.one * .25f) + new Vector2(left ? -32 : 32, 27);
        }

        public static Vector2Int BedroomDoor(int house) =>
            house == 3 ? new Vector2Int(2, 4) : new Vector2Int(4, 2);

        public Vector2 ScreenAnchor(Vector2 point) => (point - cameraCenter) / (2 * cameraHalf) + Vector2.one / 2;

        public static Vector2 PointAt(Vector2Int cell, float rise) => Project(cell) + Vector2.up * rise;

        public void SetOverview(bool overview)
        {
            position.Overview = overview;
            cameraVelocity = Vector2.zero;
            ApplyCamera(true);
        }

        public void Bind(Vector2Int cell, Vector2 point, Button button)
        {
            actions.Add((cell, point, button));
            PlaceMarker(point, button);
        }

        private void PlaceMarker(Vector2 point, Button button)
        {
            var anchor = ScreenAnchor(point);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            var margin = 22f / Mathf.Max(240, stage.rect.width);
            var visible = anchor.x >= margin && anchor.x <= 1 - margin && anchor.y >= margin && anchor.y <= 1 - margin;
            if (!visible && EventSystem.current?.currentSelectedGameObject == button.gameObject)
                EventSystem.current.SetSelectedGameObject(null);
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
        }

        private void ApplyCamera(bool snap)
        {
            var close = outdoors && !position.Overview;
            cameraHalf = close ? explorationHalf : overviewHalf;
            var destination = overviewCenter;
            if (close)
            {
                var lead = path.Count > 0 ? Project((Vector2)Directions[position.Facing]) * .45f : Vector2.zero;
                destination = Project(displayCell) + lead + Vector2.up * (arrival ? 43 : 33);
            }
            cameraCenter = snap ? destination : Vector2.SmoothDamp(cameraCenter, destination, ref cameraVelocity,
                .18f, Mathf.Infinity, Time.unscaledDeltaTime);
            if (villageCamera != null)
            {
                villageCamera.transform.localPosition = new Vector3(cameraCenter.x, cameraCenter.y, -100);
                villageCamera.orthographicSize = cameraHalf;
                if (edgeMaterial != null)
                    edgeMaterial.SetVector(CameraGround, new Vector4(cameraCenter.x, cameraCenter.y, 2 * cameraHalf, 2f / TileWidth));
            }
            foreach (var (_, point, button) in actions) PlaceMarker(point, button);
        }

        private void CreateCamera()
        {
            var holder = new GameObject("Imagem da vila", typeof(RectTransform), typeof(RawImage));
            var panel = (RectTransform)holder.transform;
            panel.SetParent(stage, false);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            var monitor = holder.GetComponent<RawImage>();
            monitor.raycastTarget = false;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                monitor.color = new Color32(26, 29, 39, 255);
                return;
            }

            target = new RenderTexture(TextureSize, TextureSize, 24, RenderTextureFormat.ARGB32)
            {
                name = "Vila Maldita · Vista isométrica", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            monitor.texture = target;
            if (outdoors)
            {
                var shader = Resources.Load<Shader>("IsometricVillageEdges");
                if (shader != null)
                {
                    edgeMaterial = new Material(shader);
                    edgeMaterial.SetVector(GridBounds, new Vector4(width, height, 1f / HalfTileHeight, 0));
                    monitor.material = edgeMaterial;
                }
            }
            villageCamera = WorldObject("Câmera isométrica").AddComponent<Camera>();
            villageCamera.orthographic = true;
            villageCamera.clearFlags = CameraClearFlags.SolidColor;
            villageCamera.backgroundColor = new Color32(8, 10, 17, 255);
            villageCamera.allowHDR = false;
            villageCamera.allowMSAA = false;
            villageCamera.cullingMask = 1 << WorldLayer;
            villageCamera.targetTexture = target;
            villageCamera.GetUniversalAdditionalCameraData().SetRenderer(0);
        }

        private GameObject WorldObject(string name)
        {
            var item = new GameObject(name) { layer = WorldLayer };
            item.transform.SetParent(world, false);
            return item;
        }

        private SpriteRenderer Sprite(string name, Sprite sprite, Vector2 point, int order, bool unlit = false)
        {
            var item = WorldObject(name);
            item.transform.localPosition = point;
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (!unlit && litMaterial != null) renderer.sharedMaterial = litMaterial;
            renderer.sortingOrder = order;
            return renderer;
        }

        private SpriteRenderer Piece(string name, Tile tile, Vector2 cell, int? order = null, Vector2 offset = default, bool unlit = false) =>
            Sprite(name, art[tile], Project(cell) + offset, order ?? Depth(cell), unlit);

        private static int Depth(Vector2 cell) => -Mathf.RoundToInt((cell.x + cell.y) * 40);

        private void Ambient(Color color, float intensity)
        {
            var light = WorldObject("Luz ambiente").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
        }

        private void Lamp(Vector2 cell, Vector2 offset, float radius, float power, bool flicker = true)
        {
            var light = WorldObject("Luz da chama").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1, .58f, .29f);
            light.intensity = power;
            light.pointLightInnerRadius = radius * .22f;
            light.pointLightOuterRadius = radius;
            light.transform.localPosition = Project(cell) + offset;
            if (flicker) flames.Add((light, power, cell.x * 1.7f + cell.y * .9f));
        }

        private void BuildApproach()
        {
            var left = new Vector2Int(-1, 1);
            var right = new Vector2Int(1, -1);
            Prop("Pilar de pedra da entrada", Tile.Chimney, left).transform.localScale = new Vector3(1.22f, 1.18f, 1);
            Piece("Coroamento rachado", Tile.Chimney, left, Depth(left) + 1, Vector2.up * 30)
                .transform.localScale = new Vector3(1.09f, .87f, 1);
            Prop("Pilar desabado da entrada", Tile.Chimney, right).transform.localScale = new Vector3(1.17f, .76f, 1);
            Piece("Muralha em ruínas", Tile.StoneMuret, new Vector2(-1.02f, 1.92f)).flipX = true;
            Piece("Muralha desabada", Tile.StoneMuret, new Vector2(1.82f, -1.02f));
            Piece("Travessa caída", Tile.WoodDebris, new Vector2(1.28f, -.64f)).flipX = true;
            Piece("Portão partido", Tile.Fence, new Vector2(-1.24f, .58f)).flipX = true;
            Piece("Lanterna do portão", Tile.ShortLanternPost, new Vector2(.4f, -1.4f));
            Lamp(new Vector2(.4f, -1.4f), new Vector2(6, 25), 110, .68f);
            Lamp(left, new Vector2(0, 34), 77, .27f, false);

            Tree(new Vector2(-4.55f, -2));
            Tree(new Vector2(-.85f, -4.25f));
            Piece("Pinheiro na encosta", Tile.TallPine, new Vector2(-4, -.9f));
            Piece("Arbusto da trilha", Tile.Shrub, new Vector2(-2.35f, -3.65f));
            Piece("Afloramento", Tile.Rock, new Vector2(-.65f, -2.75f));
            ScatterDebris(new Vector2(-3.3f, -1.85f), new Vector2(-2.05f, -3.25f),
                new Vector2(-.55f, -1.83f), new Vector2(1.42f, -.61f), new Vector2(.35f, .95f));

            DriftMist(new Vector2(-3.85f, -1.6f), 1.12f, .27f);
            DriftMist(new Vector2(-1.25f, -3.38f), .96f, .22f);
        }

        private void DriftMist(Vector2 cell, float size, float opacity)
        {
            var fog = Piece("Névoa rente ao chão", Tile.Fog, cell, -1150, Vector2.up * 8, unlit: true);
            fog.transform.localScale = new Vector3(size, size * .75f, 1);
            fog.color = new Color(.59f, .68f, .79f, opacity);
            mist.Add((fog, fog.transform.localPosition, cell.x * .7f + cell.y * .45f));
        }

        private void ScatterDebris(params Vector2[] cells)
        {
            foreach (var cell in cells)
            {
                var wood = Piece("Madeira entre os escombros", Tile.WoodDebris, cell);
                wood.transform.localScale *= .63f;
                wood.flipX = cell.x > cell.y;
                Piece("Pedras espalhadas", Tile.Gravel, cell + new Vector2(.38f, -.18f), -1500);
                Piece("Capim junto aos escombros", Tile.GrassClumps, cell + new Vector2(-.26f, .25f));
            }
        }

        private void BuildStreet()
        {
            var terrain = Instantiate(Resources.Load<GameObject>("VilaMalditaDev/RuaTerreno"), world, false);
            var renderer = terrain.GetComponentInChildren<TilemapRenderer>();
            renderer.gameObject.layer = WorldLayer;
            if (litMaterial != null) renderer.sharedMaterial = litMaterial;
            BuildApproach();

            for (var i = 0; i < Houses.Length; i++) BuildHouseFront(i);
            BuildCollapsedHouse(new Vector2Int(-1, 4), Tile.DamagedWall, Tile.WoodDebris);
            BuildCollapsedHouse(new Vector2Int(1, 7), Tile.Ruins, Tile.FallenRoof);
            BuildCollapsedHouse(new Vector2Int(10, 3), Tile.BrokenWall, Tile.StoneHeap);
            BuildCollapsedHouse(new Vector2Int(7, -1), Tile.Ruins, Tile.FallenRoof);
            BuildCollapsedHouse(new Vector2Int(4, 10), Tile.Pillar, Tile.StoneHeap);
            BuildCollapsedHouse(new Vector2Int(-1, 1), Tile.BrokenWall, Tile.WoodDebris);
            Prop("Rochedo", Tile.Rock, new Vector2Int(9, 0));
            Prop("Caixotes da praça", Tile.CrateAndBarrel, new Vector2Int(2, 6));
            Prop("Caixote junto à cerca", Tile.Crate, new Vector2Int(7, 1));
            Prop("Barril junto à trilha", Tile.Barrel, new Vector2Int(9, 6));
            Prop("Cerca do quintal", Tile.CornerFence, new Vector2Int(5, 9));
            Prop("Cerca caída", Tile.Fence, new Vector2Int(3, 0));
            var well = new Vector2Int(4, 4);
            Prop("Poço seco da praça", Tile.Chimney, well).transform.localScale = new Vector3(1.62f, .79f, 1);
            Piece("Pedras junto ao poço", Tile.StoneHeap, new Vector2(4.3f, 3.91f)).transform.localScale *= .51f;
            var entranceLamp = new Vector2Int(1, 2);
            var trailLamp = new Vector2Int(8, 5);
            Prop("Poste da entrada", Tile.LanternPost, entranceLamp);
            Prop("Poste da trilha", Tile.ShortLanternPost, trailLamp);
            Lamp(entranceLamp, new Vector2(6, 28), 78, .42f);
            Lamp(trailLamp, new Vector2(6, 27), 82, .53f);
            Piece("Raiz na entrada", Tile.Root, new Vector2(.25f, 2), -1400);
            Piece("Raiz na trilha", Tile.Root, new Vector2(9, 7), -1400).flipX = true;
            Piece("Lenha sob a janela", Tile.Firewood, new Vector2(3.83f, 1.23f));
            Piece("Lenha espalhada", Tile.Firewood, new Vector2(7.48f, 5.5f)).flipX = true;
            Piece("Poste de cerca quebrado", Tile.Post, new Vector2(5.42f, 7.85f));
            Piece("Mureta junto à praça", Tile.StoneMuret, new Vector2(2.2f, 7.88f));
            Piece("Mureta desabada no quintal", Tile.StoneMuret, new Vector2(8.7f, 1.45f)).flipX = true;
            Prop("Pilar solto", Tile.Pillar, new Vector2Int(6, 6));
            ScatterDebris(new Vector2(.3f, 3.7f), new Vector2(1.9f, 6.6f), new Vector2(6.18f, 6.65f),
                new Vector2(9.1f, 4.6f), new Vector2(6.8f, 1.19f), new Vector2(5.85f, 8.29f), new Vector2(2.68f, -.6f));

            Piece("Barril do poço", Tile.Barrel, new Vector2(4.41f, 4.32f)).transform.localScale *= .78f;
            Piece("Tábuas apoiadas no poço", Tile.WoodDebris, new Vector2(4.47f, 3.78f)).transform.localScale *= .56f;
            Piece("Louça quebrada na praça", Tile.Shards, new Vector2(3.64f, 4.28f), -1498);
            Piece("Banco do poço", Tile.Stool, new Vector2(4.36f, 4.54f)).flipX = true;
            Piece("Saco rasgado do quintal", Tile.Sack, new Vector2(2.28f, 5.83f));
            Piece("Pilha de lenha no quintal", Tile.Firewood, new Vector2(5.15f, .4f)).flipX = true;
            Piece("Barril partido do quintal", Tile.BrokenBarrel, new Vector2(5.87f, .4f));
            Piece("Cerca baixa junto à lenha", Tile.CornerFence, new Vector2(6.31f, .1f));
            Piece("Móvel arrastado para a rua", Tile.Furniture, new Vector2(8.56f, 4.35f)).transform.localScale *= .7f;
            Piece("Brasas entre as tábuas", Tile.Embers, new Vector2(8.27f, 4.41f));
            Lamp(new Vector2(8.27f, 4.41f), Vector2.up * 5, 51, .45f);
            DriftMist(new Vector2(.05f, 5.35f), .95f, .19f);
            DriftMist(new Vector2(7.95f, 8.9f), 1.32f, .24f);
            DriftMist(new Vector2(9.34f, 1.8f), .91f, .17f);

            foreach (var cell in new[] { new Vector2(0, 5.8f), new Vector2(1, -.8f), new Vector2(6, 1.4f),
                         new Vector2(7.2f, 8.8f), new Vector2(9.5f, 6), new Vector2(10, 7.3f), new Vector2(2.3f, 9) })
            {
                Piece("Arbusto", Tile.Shrub, cell).color = new Color(.70f, .75f, .73f);
                Piece("Touceira", Tile.Tuft, cell + new Vector2(-.27f, .43f), -1300).flipX = cell.x > 4;
            }
            foreach (var cell in new[] { new Vector2(-.6f, 7), new Vector2(0, 9.5f), new Vector2(2, 10), new Vector2(3.5f, 11.5f),
                         new Vector2(8, 10), new Vector2(10, 8), new Vector2(10.8f, 5.4f), new Vector2(10.3f, 1.9f), new Vector2(1.65f, -2.25f),
                         new Vector2(-3.2f, 3.4f), new Vector2(4.6f, -3.6f), new Vector2(-2.65f, .15f), new Vector2(11.8f, 7.8f) })
                Tree(cell);
            Piece("Pinheiro alto", Tile.TallPine, new Vector2(2, 12));
            Piece("Pinheiro na trilha", Tile.MediumPine, new Vector2(11.1f, 8.7f));
            Piece("Pinheiro jovem", Tile.SmallPine, new Vector2(10, -.5f));
            Lamp(new Vector2(4, 4), new Vector2(-12, 62), 210, .19f, false);
        }

        private void BuildCollapsedHouse(Vector2Int cell, Tile remnant, Tile rubble)
        {
            solid.Add(cell);
            Piece("Assoalho exposto", Tile.DarkPlanks, cell, -1700).color = new Color(.62f, .58f, .62f);
            Piece("Assoalho entre os escombros", Tile.SmoothPlanks, (Vector2)cell + Vector2.up * .75f, -1701)
                .color = new Color(.48f, .43f, .49f);
            var wallCell = (Vector2)cell + Vector2.one * .45f;
            var wall = Piece("Casa desabada", remnant, wallCell);
            wall.color = new Color(.78f, .74f, .76f);
            var baseCell = (Vector2)cell + Vector2.up * .68f;
            Piece("Pedras da fundação", rubble, baseCell);
            Piece("Mobília exposta", remnant == Tile.Ruins ? Tile.FallenChair : Tile.Furniture, (Vector2)cell - Vector2.one * .22f);
        }

        private void BuildHouseFront(int slot)
        {
            var (corner, left, houseArt) = Houses[slot];
            for (var x = 0; x < 2; x++)
                for (var y = 0; y < 2; y++) solid.Add(corner + new Vector2Int(x, y));
            var nearLeft = (Vector2)corner - Vector2.right / 2;
            var nearRight = (Vector2)corner - Vector2.up / 2;
            var front = (Vector2)corner - Vector2.one * .25f;
            var facade = Piece("Casa " + (slot + 1), houseArt, front);
            facade.color = slot == 4 ? new Color(.88f, .94f, 1f) : Color.white;
            var lanternCell = left ? nearLeft + Vector2.up : nearRight + Vector2.right;
            Lamp(lanternCell, new Vector2(left ? 2 : -6, 14), 72, .27f);
            var contact = Piece("Sombra da casa", Tile.Shadow, front, -1100, unlit: true);
            contact.transform.localScale = new Vector3(3, 1.5f, 1);
        }

        private void Tree(Vector2 cell)
        {
            var order = Depth(cell);
            var size = .86f + .22f * Mathf.PerlinNoise(cell.x + 17, cell.y + 17);
            var tree = Piece("Tronco", Tile.Trunk, cell, order);
            var crown = Piece("Copa", Tile.Crown, cell, order + 1, Vector2.up * (39 * size));
            var color = new Color(.77f, .83f, .90f);
            tree.color = crown.color = color;
            tree.transform.localScale = crown.transform.localScale = Vector3.one * size;
            canopies.Add(crown);
        }

        private void BuildInterior(int house, bool bedroom, bool inspected)
        {
            for (var x = 0; x < width; x++)
                for (var y = 0; y < height; y++)
                {
                    var board = (x * 3 + y + house) % 7;
                    var floor = Piece($"Piso {x}, {y}", board == 0 ? Tile.Planks : board <= 2 ? Tile.DarkPlanks
                        : Tile.SmoothPlanks, new Vector2(x, y), -2000 + x + y);
                    floor.color = new Color(.92f, .91f, .94f);
                }

            var edge = width - .5f;
            Piece("Canto de reboco", Tile.WallCorner, new Vector2(edge, edge), -1001);
            var roomDoor = !bedroom && house >= 2;
            for (var i = 0; i < 2; i++)
            {
                var offset = i == 0 ? .5f : bedroom ? 1.75f : 2.45f;
                var leftWall = i == 0 ? Tile.LeftWindow : house == 0 && !bedroom ? Tile.CrumblingLeft : Tile.LeftInterior;
                var rightWall = i == 0 && house != 4 ? Tile.Window : Tile.RightInterior;
                var leftDoor = roomDoor && i == 1 && house != 3;
                var rightDoor = roomDoor && i == 1 && house == 3;
                Piece("Parede lateral", leftDoor ? Tile.Passage : leftWall, new Vector2(edge, offset), -998 + i).flipX = leftDoor;
                Piece("Parede de fundo", rightDoor ? Tile.Passage : rightWall, new Vector2(offset, edge), -998 + i);
            }
            Piece("Passagem de entrada", Tile.Passage, new Vector2(-.5f, 1)).flipX = true;
            if (house is not (0 or 4))
                Piece("Meia-parede da entrada", Tile.HalfWall, new Vector2(.5f, -.5f));
            else
                Piece("Escombros na entrada", Tile.StoneHeap, new Vector2(.4f, -.5f));
            if (!bedroom || house == 3)
                Piece("Meia-parede lateral", Tile.HalfWallLeft, new Vector2(-.5f, bedroom ? 2.5f : 3.5f));

            if (bedroom)
            {
                var bed = house switch { 2 => Tile.DoubleBed, 3 => Tile.BedWithSpear, _ => Tile.StainedBed };
                var bedCell = new Vector2Int(2, 2);
                var wallCell = new Vector2Int(2, 3);
                Prop("Cama", bed, bedCell);
                Piece("Móvel derrubado", Tile.Furniture, new Vector2(.1f, 2.9f)).flipX = house == 3;
                Piece("Banco junto à parede", Tile.Stool, new Vector2(3.05f, 1.7f));
                Piece("Mancha seca", Tile.Stain, new Vector2(1.35f, 2.35f), -1500);
                Piece("Prato quebrado", Tile.Shards, new Vector2(2.65f, 1.45f), -1500);
                Piece("Tábuas na parede", Tile.WoodDebris, new Vector2(.52f, 3.05f), -1450);
                if (house == 2)
                {
                    Piece("Vestígio sobre a cama", Tile.Fallen, bedCell, Depth(bedCell) + 1, new Vector2(-3, 14));
                    Prop("Vestígio preso à parede", Tile.Pinned, wallCell);
                    Piece("Espada antiga", Tile.OldSword, wallCell, Depth(wallCell) + 1, Vector2.up * 21);
                }
                else if (house == 3)
                {
                    Piece("Mão sob a cama", Tile.UnderBed, new Vector2(1.7f, 1.7f));
                }
                else
                {
                    Prop("Última resistência", Tile.LastStand, wallCell);
                    Piece("Lança", Tile.Spear, new Vector2(2.2f, 3), -195, Vector2.up * 6);
                    Piece("Lança", Tile.Spear, new Vector2(2.5f, 3), -194, Vector2.up * 9);
                    Piece("Espada curta", Tile.OldSword, new Vector2(1.5f, 2.7f));
                }
                return;
            }

            Prop("Móveis quebrados", Tile.Furniture, house == 4 ? new Vector2Int(0, 4) : new Vector2Int(1, 3));
            Piece("Mancha seca", Tile.Stain, new Vector2(2, 1), -1500);
            if (house is 0 or 3)
                Piece("Fuligem na parede", Tile.Soot, new Vector2(1, 4.44f), -990, Vector2.up * 19);
            if (house <= 2) Prop("Mesa partida", house == 2 ? Tile.SplitTable : Tile.Table, new Vector2Int(3, 3));
            if (house is 1 or 2) Prop("Cadeira caída", Tile.FallenChair, new Vector2Int(2, 3));
            switch (house)
            {
                case 0:
                case 1:
                    solid.Add(new Vector2Int(3, 1));
                    Piece("Alçapão", inspected ? Tile.BrokenPlanks : Tile.Hatch, new Vector2(3, 1), -1400);
                    Piece(inspected ? "Relíquia sob o piso" : "Sopro frio",
                        inspected ? house == 0 ? Tile.ChaosSword : Tile.Cloak : Tile.Draft,
                        new Vector2(3, 1), -1399, Vector2.up * (inspected ? 1 : 7)).transform.localScale *= .77f;
                    if (inspected && house == 0)
                        Piece("Carta selada", Tile.Envelope, new Vector2(3.24f, .82f), -1398);
                    Piece("Louça estilhaçada", Tile.Shards, new Vector2(2.35f, 2.3f), -1400);
                    if (house == 1)
                    {
                        Prop("Cama", Tile.DoubleBed, new Vector2Int(1, 4));
                        Prop("Bancada de preparo", Tile.Worktop, new Vector2Int(3, 4));
                        Prop("Lareira em brasa", Tile.Hearth, new Vector2Int(4, 3));
                        Prop("Armário de louça", Tile.DishCabinet, new Vector2Int(4, 4));
                        Piece("Restos da refeição", Tile.Meal, new Vector2(3, 3), -239, new Vector2(4, 16));
                        Piece("Tigela na bancada", Tile.Bowl, new Vector2(3, 4), -279, new Vector2(9, 17));
                        Piece("Restos em brasa", Tile.Embers, new Vector2(3.7f, .6f));
                        Lamp(new Vector2(4, 3), new Vector2(0, 14), 110, .85f);
                        Lamp(new Vector2(3.7f, .6f), Vector2.up * 9, 57, .36f);
                    }
                    else
                    {
                        Prop("Armário quebrado", Tile.BrokenCabinet, new Vector2Int(3, 4));
                        Piece("Madeira junto à mesa", Tile.WoodDebris, new Vector2(2.7f, 2.35f)).transform.localScale *= .73f;
                    }
                    break;
                case 2:
                    Piece("Rastro até o quarto", Tile.Trail, new Vector2(3.5f, 2), -1500);
                    Piece("Restos de mobília junto à parede", Tile.Debris, new Vector2(3.45f, 4.2f)).flipX = true;
                    Prop("Estante", Tile.Bookcase, new Vector2Int(4, 4));
                    Prop("Banco sob a janela", Tile.Stool, new Vector2Int(1, 4));
                    Piece("Louça no rastro", Tile.Shards, new Vector2(3.64f, 2.21f), -1499);
                    break;
                case 3:
                    Prop("Caldeirão tombado", Tile.FullCauldron, new Vector2Int(2, 2));
                    if (!inspected) Piece("Porção de comida", Tile.Food, new Vector2(2.3f, 1.7f));
                    var counter = new Vector2Int(1, 4);
                    Prop("Bancada da cozinha", Tile.Worktop, counter);
                    Piece("Cesto de legumes", Tile.Basket, counter, Depth(counter) + 1, new Vector2(-12, 17));
                    Piece("Tábua de corte", Tile.Board, counter, Depth(counter) + 2, new Vector2(9, 17));
                    Prop("Vestígio atrás do caldeirão", Tile.Fallen, new Vector2Int(4, 2));
                    Piece("Cadeira virada junto à parede", Tile.FallenChair, new Vector2(4, 3.7f)).flipX = true;
                    Prop("Caixas da despensa", Tile.StackOfCrates, new Vector2Int(4, 4));
                    Piece("Saco encostado", Tile.Sack, new Vector2(3.5f, 4.1f));
                    break;
                case 4:
                    Prop("Círculo de vestígios", Tile.Circle, new Vector2Int(3, 2));
                    Piece("Mobília amontoada", Tile.Furniture, new Vector2(.64f, 4.22f));
                    Piece("Vestígio junto à parede", Tile.Fallen, new Vector2(3.45f, 3.45f));
                    Piece("Vestígio no centro", Tile.Fallen, new Vector2(2.85f, 2.1f)).flipX = true;
                    Piece("Mancha sob o vestígio", Tile.Stain, new Vector2(2.85f, 2.1f), -1501).transform.localScale *= 1.7f;
                    Piece("Rastros de arrasto", Tile.Trail, new Vector2(2, 2), -1500);
                    Piece("Tábuas junto aos móveis", Tile.Debris, new Vector2(.45f, 3.45f)).transform.localScale *= .76f;
                    Piece("Barril partido no canto", Tile.BrokenBarrel, new Vector2(.8f, 4.1f));
                    for (var i = 0; i < 5; i++)
                    {
                        var fly = Piece("Mosca", Tile.Spark, new Vector2(3, 2), 40, unlit: true);
                        fly.color = new Color32(137, 125, 114, 219);
                        flies.Add((fly.transform, Project(new Vector2(3, 2)) + new Vector2(0, 22), i * 1.24f));
                    }
                    break;
            }
        }

        private SpriteRenderer Prop(string name, Tile tile, Vector2Int cell)
        {
            solid.Add(cell);
            var contact = Piece("Sombra de " + name, Tile.Shadow, cell, -1200, unlit: true);
            contact.transform.localScale = new Vector3(1.15f, .65f, 1);
            return Piece(name, tile, cell);
        }

        private bool Walkable(Vector2Int cell) => !solid.Contains(cell) && (arrival
            ? cell.x is >= -4 and <= 1 && cell.y is >= -4 and <= 1 && Mathf.Abs(cell.x - cell.y) <= 2
            : (uint)cell.x < width && (uint)cell.y < height);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (position == null || eventData.button != PointerEventData.InputButton.Left || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    stage, eventData.position, eventData.pressEventCamera, out var local)) return;
            var rect = stage.rect;
            var normalized = new Vector2(local.x / rect.width, local.y / rect.height);
            WalkTo(Unproject(normalized * (2 * cameraHalf) + cameraCenter));
        }

        private void WalkTo(Vector2Int target)
        {
            if (path.Count == 0) FindPath(position.Cell, target, Walkable, path);
        }

        private void Update()
        {
            if (position == null) return;
            var time = Time.unscaledTime;
            foreach (var (light, intensity, phase) in flames)
                light.intensity = intensity * (1 + .06f * Mathf.Sin(time * 8 + phase) + .035f * Mathf.Sin(time * 17 + phase));
            foreach (var (fly, center, phase) in flies)
                fly.localPosition = center + new Vector2(12 * Mathf.Sin(time * 3.3f + phase), 6 * Mathf.Sin(time * 4.8f + phase));
            foreach (var (fog, origin, phase) in mist)
                fog.transform.localPosition = origin + new Vector2(17 * Mathf.Sin(time * .21f + phase),
                    3 * Mathf.Sin(time * .18f + phase));

            if (path.Count == 0)
            {
                if (Input.GetKeyDown(KeyCode.E))
                {
                    foreach (var (cell, _, button) in actions)
                        if (Vector2Int.Distance(position.Cell, cell) <= 1 && button.isActiveAndEnabled && button.IsInteractable())
                        {
                            button.onClick.Invoke();
                            return;
                        }
                }
                if (Input.GetKey(KeyCode.RightArrow)) WalkTo(position.Cell + Vector2Int.right);
                else if (Input.GetKey(KeyCode.UpArrow)) WalkTo(position.Cell + Vector2Int.up);
                else if (Input.GetKey(KeyCode.LeftArrow)) WalkTo(position.Cell + Vector2Int.left);
                else if (Input.GetKey(KeyCode.DownArrow)) WalkTo(position.Cell + Vector2Int.down);
            }
            if (path.Count == 0) return;
            var next = path.Peek();
            position.Facing = Array.IndexOf(Directions, next - position.Cell);
            var frame = Mathf.Min(WalkFrames - 1, Mathf.FloorToInt(walkTime / WalkFrameSeconds));
            hero.sprite = steps[position.Facing, frame + 1];
            walkTime = (walkTime + Time.unscaledDeltaTime) % (WalkFrameSeconds * WalkFrames);
            displayCell = Vector2.MoveTowards(displayCell, next, Time.unscaledDeltaTime * 3.35f);
            PlaceHero();
            if (displayCell != (Vector2)next) return;
            position.Cell = path.Dequeue();
            if (path.Count != 0 || Walkable(position.Cell + Directions[position.Facing]) && Input.GetKey(DirectionKey[position.Facing])) return;
            walkTime = 0;
            hero.sprite = steps[position.Facing, 0];
        }

        private static readonly KeyCode[] DirectionKey = { KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.LeftArrow, KeyCode.DownArrow };

        private void PlaceHero()
        {
            var feet = Project(displayCell);
            hero.transform.localPosition = feet;
            hero.sortingOrder = Depth(displayCell);
            shadow.localPosition = feet;
        }

        private void LateUpdate()
        {
            if (position == null) return;
            ApplyCamera(false);
            foreach (var crown in canopies)
            {
                var obscuresHero = crown.sortingOrder > hero.sortingOrder &&
                    crown.bounds.SqrDistance(hero.bounds.center) < 45;
                var color = crown.color;
                color.a = Mathf.MoveTowards(color.a, obscuresHero ? .32f : 1f, Time.unscaledDeltaTime * 6);
                crown.color = color;
            }
        }

        private void OnDisable()
        {
            if (world != null) world.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (world != null) Destroy(world.gameObject);
            if (target != null) { target.Release(); Destroy(target); }
            if (litMaterial != null) Destroy(litMaterial);
            if (edgeMaterial != null) Destroy(edgeMaterial);
            if (steps != null) foreach (var sprite in steps) Destroy(sprite);
            art?.Dispose();
        }
    }
}
#endif
