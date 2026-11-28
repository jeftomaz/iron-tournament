"""Gera o atlas da Casa isométrica. Execute com Python 3 e Pillow."""
from pathlib import Path

from PIL import Image, ImageDraw, ImageEnhance, ImageOps

SOURCE = Path(__file__).resolve().parent
OUTPUT = SOURCE.parents[2] / 'Assets/Resources/VilaMalditaPreview.png'
SLOT_WIDTH, SLOT_HEIGHT, COLUMNS = 128, 160, 8
PIVOT_Y = 24


def load(path):
    return Image.open(SOURCE / (path + '.png')).convert('RGBA')


def trimmed(path):
    image = load(path)
    bounds = image.getchannel('A').point(lambda alpha: 255 if alpha >= 160 else 0).getbbox()
    return image.crop(bounds or image.getbbox())


def ground(path, inset=0.91):
    source = trimmed(path)
    source = source.resize((64, 40), Image.Resampling.BOX)
    tile = Image.new('RGBA', (64, 40))
    for y in range(40):
        for x in range(64):
            if abs(x - 31.5) / 32 + abs(y - 19.5) / 18.48 > 1.04:
                continue
            for factor in (inset, inset * .9, inset * .8):
                sx = round(31.5 + (x - 31.5) * factor)
                sy = round(19.5 + (y - 19.5) * factor)
                r, g, b, a = source.getpixel((sx, sy))
                if a >= 155:
                    tile.putpixel((x, y), (r, g, b, 255))
                    break
    return tile


def prop(path, width, height=None):
    source = trimmed(path)
    height = height or round(width * source.height / source.width)
    sprite = source.resize((width, height), Image.Resampling.BOX)
    alpha = sprite.getchannel('A')
    if alpha.getextrema()[1] >= 128:
        sprite.putalpha(alpha.point(lambda value: 255 if value >= 128 else 0))
    return sprite


# Ordem dos slots acompanha LoadPreview em IsometricVillageArt.
grounds = [
    ('Exterior/Isometric Dirt and Gravel Tile-6', False),
    ('Exterior/Isometric Dirt and Gravel Tile-5', True),
    ('Exterior/Isometric Dirt-Tile-4', False),
    ('Exterior/Isometric Dirt and Grass Tile-3', False),
    ('Exterior/Isometric Dirt-to-Grass Tile-5', True),
    ('Exterior/Isometric Dirt Tile with Grass Tufts-2', False),
    ('Interior/ChatGPT Image Nov 27, 2026 at 12_30_08 AM-1', False),
    ('Interior/ChatGPT Image Nov 27, 2026 at 12_30_08 AM-2', False),
    ('Interior/ChatGPT Image Nov 27, 2026 at 12_30_09 AM-3', False),
    ('Investigaveis/Worn Wooden Trapdoor Tile', False),
    ('Investigaveis/Isometric Floorboard Hiding Hole', False),
]
# Altura do apoio em pixels acima da base de cada recorte.
props = [
    ('Interior/Weathered Isometric Plaster Wall Corner-4', 71, 65, 19, False),
    ('Interior/Cracked Timber-Framed Plaster Wall-3', 65, 70, 18, False),
    ('Interior/Cracked Timber-Framed Plaster Wall-3', 65, 70, 18, True),
    ('Interior/ChatGPT Image Nov 27, 2026 at 12_23_35 AM-4', 65, 70, 18, False),
    ('Interior/ChatGPT Image Nov 27, 2026 at 12_23_36 AM-7', 65, 70, 18, False),
    ('Interior/Worn Isometric Plaster Wall Segment-2', 64, 40, 18, False),
    ('Interior/Worn Isometric Plaster Wall Segment-2', 64, 40, 18, True),
    ('Interior/Broken Rustic Wooden Dining Table-1', 69, 35, 12, False),
    ('Interior/Overturned Weathered Wooden Chair-2', 40, 29, 7, False),
    ('Interior/Broken Wooden Shelf with Debris-1', 43, 32, 7, False),
    ('Interior/ChatGPT Image Nov 27, 2026 at 01_10_41 AM-1', 40, 54, 8, False),
    ('Interior/Scattered Broken Wooden Planks-3', 37, 17, 7, False),
    ('Interior/Cracked Plate with Food Remnants-2', 19, 10, 4, False),
    ('Investigaveis/brasa-piso-01', 30, None, 7, False),
    ('Investigaveis/vestigio-rastro-curto', 32, 18, 9, False),
    ('Investigaveis/Pixel-Art Cold Air Wisps-2', 37, 24, 4, False),
    ('Interior/ChatGPT Image Nov 27, 2026 at 12_23_33 AM-2', 66, 68, 18, False),
    ('Interior/ChatGPT Image Nov 27, 2026 at 12_23_33 AM-1', 65, 72, 18, False),
    ('Exterior/Weathered Isometric Timber-Framed Wall-2', 65, 72, 18, True),
    ('Exterior/Ruined Isometric Timber Wall-4', 65, 72, 18, True),
    ('Exterior/Ruined Mossy Roof Tile】【。-6', 105, 45, 12, False),
    ('Exterior/Isometric Ruined Timber Corner Wall-3', 53, 58, 11, False),
    ('Exterior/Dark Fantasy Isometric Stone Wall', 65, 35, 16, False),
    ('Exterior/Weathered Isometric Fence Corner Sprite-2', 36, 39, 9, False),
    ('Exterior/Weathered Broken Post with Stone Base-4', 14, 32, 5, False),
    ('Exterior/Isometric Pixel Art Firewood Pile-3', 32, 22, 7, False),
    ('Exterior/Isometric Pile of Broken Wooden Planks-1', 43, 24, 8, False),
    ('Exterior/Isometric Pixel Rock Pile-2', 42, 24, 8, False),
    ('Exterior/Isometric Dry Grass Clump-2', 23, 14, 4, False),
    ('Exterior/Diagonal Pixel Rock Clusters-3', 42, 18, 7, False),
    ('Interior/Broken Wooden Furniture Debris-4', 53, 30, 9, False),
    ('Interior/Broken Pixel-Art Dining Table-1', 72, 39, 11, False),
    ('Interior/Pixel Art Pottery Shard-5', 17, 11, 4, False),
    ('Interior/Worn Rustic Wooden Bench-2', 46, 22, 7, False),
    ('Interior/bancada-rustica', 58, 34, 7, False),
    ('Interior/cesto-de-legumes', 22, 17, 5, False),
    ('Interior/tabua-de-corte', 20, 12, 5, False),
    ('Interior/tigela-de-barro', 15, 11, 4, False),
    ('Investigaveis/caldeirao-tombado', 39, 37, 6, False),
    ('Investigaveis/sopa-porcao-chao', 18, 14, 4, False),
    ('Investigaveis/manto-de-chamas-chao', 33, 21, 5, False),
    ('Investigaveis/Pixel Art Sword with Shadow-3', 30, 18, 4, False),
    ('Investigaveis/Pixel Art Chaos Sword Icon-2', 35, 21, 4, True),
    ('Investigaveis/lanca-cravada-madeira', 31, 47, 5, False),
    ('Investigaveis/vestigio-circulo', 58, 30, 12, False),
    ('Investigaveis/vestigio-mancha-irregular', 32, 18, 8, False),
    ('Investigaveis/Pixel Art Sealed Parchment Envelope-1', 15, 10, 4, False),
    ('Investigaveis/fuligem-intensa', 36, 18, 8, False),
    ('Exterior/Isometric Ruined Wall Sprite-5', 64, 64, 17, False),
    ('Exterior/Weathered Isometric Pixel-Art Fence Post-1', 24, 33, 7, False),
    ('Exterior/Pixel Art Dry Grass Tufts-1', 38, 18, 6, False),
    ('Exterior/Pixel-Art Wooden Support Pillar-3', 20, 43, 5, False),
    ('Interior/Cracked Timber-Framed Plaster Wall-3', 64, 68, 18, True),

]


ROOF = 'Exterior/Ruined Mossy Roof Tile】【。-6'


def shingle_plane(roof, corner, along, across, shade, damage):
    layer = Image.new('RGBA', (128, 144))
    determinant = along[0] * across[1] - along[1] * across[0]
    for y in range(layer.height):
        for x in range(layer.width):
            dx, dy = x - corner[0], y - corner[1]
            u = (dx * across[1] - dy * across[0]) / determinant
            v = (dy * along[0] - dx * along[1]) / determinant
            if not (0 <= u < 1 and 0 <= v < 1) or damage > 0 and u + .3 * v > 1.18 - damage:
                continue
            sx = int(roof.width * (.045 + u * .76 + v * .16))
            sy = int(roof.height * (.69 - u * .59 + v * .27))
            r, g, b, alpha = roof.getpixel((sx, sy))
            if alpha >= 128:
                layer.putpixel((x, y), (round(r * shade), round(g * shade), round(b * shade), 255))
    return layer


def house(roof, left, right, color, depth, damage, mirrored=False, chimney=False):
    facade = Image.new('RGBA', (128, 144))
    left_panel = ImageOps.mirror(prop(left, 65, 69))
    right_panel = prop(right, 65, 69)
    facade.alpha_composite(ImageEnhance.Brightness(left_panel).enhance(color * .84), (0, 58))
    facade.alpha_composite(ImageEnhance.Brightness(right_panel).enhance(color), (63, 58))

    ridge = (33, 14 + depth)
    gable = Image.new('L', facade.size)
    ImageDraw.Draw(gable).polygon([(62, 88), (94, 49 + depth), (126, 56)], fill=255)
    timber = Image.new('RGBA', facade.size)
    for y in range(49, 89):
        for x in range(62, 127):
            plank = (y + x // 2) % 5
            grain = (x * 29 + (y + x // 2) * 17) % 11
            value = (57 if plank == 0 else 77 + grain) * color
            timber.putpixel((x, y), (round(value), round(value * .75), round(value * .57), 255))
    facade.paste(timber, mask=gable)

    # As duas águas partem da cumeeira. A face mais próxima encobre a empena.
    facade.alpha_composite(shingle_plane(roof, ridge, (61, 35), (31, 8 - depth), color * .74, damage * .4))
    facade.alpha_composite(shingle_plane(roof, ridge, (61, 35), (-32, 38 - depth), color, damage))
    if chimney:
        hearth = prop('Interior/ChatGPT Image Nov 27, 2026 at 01_10_41 AM-1', 22, 29)
        facade.alpha_composite(hearth.crop((0, 0, 22, 15)), (29, 17 + depth))
    if mirrored:
        facade = ImageOps.mirror(facade)
    return facade


def buildings():
    open_door = 'Interior/ChatGPT Image Nov 27, 2026 at 12_23_33 AM-2'
    closed_door = 'Interior/ChatGPT Image Nov 27, 2026 at 12_23_33 AM-1'
    shutter = 'Interior/ChatGPT Image Nov 27, 2026 at 12_23_34 AM-3'
    window = 'Interior/ChatGPT Image Nov 27, 2026 at 12_23_35 AM-4'
    breach = 'Exterior/Ruined Isometric Timber Wall-4'
    timber = 'Exterior/Weathered Isometric Timber-Framed Wall-2'
    roof = trimmed(ROOF)
    return [
        house(roof, window, open_door, .96, 0, .09),
        house(roof, timber, closed_door, 1.0, -2, 0, mirrored=True, chimney=True),
        house(roof, breach, open_door, .9, 7, .28),
        house(roof, shutter, open_door, 1.0, 2, .06, mirrored=True, chimney=True),
        house(roof, window, closed_door, .82, 9, .44),
    ]


def save_street_tiles(prepared_ground):
    legacy = Image.open(OUTPUT.with_name('IsometricVillageProps.png')).convert('RGBA')
    foundation_row_end = 576 + 128
    stones = [legacy.crop((slot * 128 + 32, foundation_row_end - 38, slot * 128 + 96, foundation_row_end))
              for slot in (2, 3)]
    sheet = Image.new('RGBA', (64 * 9, 40))
    for index, (sprite, _, flip) in enumerate(prepared_ground[:6]):
        sheet.paste(ImageOps.mirror(sprite) if flip else sprite, (index * 64, 0))
    for index, sprite in enumerate(stones, 6):
        sheet.paste(sprite, (index * 64, 1))
    sheet.paste(prepared_ground[4][0], (8 * 64, 0))
    sheet.save(OUTPUT.parent / 'VilaMalditaDev' / 'RuaSprites.png', optimize=True)


def main():
    tiles = [(ground(path), 20, flip) for path, flip in grounds]
    save_street_tiles(tiles)
    tiles += [(prop(path, width, height), base, flip) for path, width, height, base, flip in props]
    tiles += [(building, 21, False) for building in buildings()]
    rows = (len(tiles) + COLUMNS - 1) // COLUMNS
    atlas = Image.new('RGBA', (SLOT_WIDTH * COLUMNS, rows * SLOT_HEIGHT + 32))
    for index, (sprite, base, flip) in enumerate(tiles):
        if flip:
            sprite = ImageOps.mirror(sprite)
        x = index % COLUMNS * SLOT_WIDTH + (SLOT_WIDTH - sprite.width) // 2
        y = (index // COLUMNS + 1) * SLOT_HEIGHT - PIVOT_Y + base - sprite.height
        atlas.paste(sprite, (x, y))
    mist = load('Opening/04.09-neblina-do-sope-faixa').resize((256, 32), Image.Resampling.BOX)
    atlas.paste(mist, (0, rows * SLOT_HEIGHT))
    atlas.save(OUTPUT, optimize=True)


if __name__ == '__main__':
    main()
