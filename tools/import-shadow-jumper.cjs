// Rebuild the browser data from a checkout of the upstream Dev-Game branch.
const fs = require('node:fs');
const path = require('node:path');
const source = path.resolve(process.argv[2] || '');
const target = path.resolve(__dirname, '../src/BEAM.Web/wwwroot/games/shadow-jumper');
const scene = fs.readFileSync(path.join(source, 'Scenes/TowerScene.unity'), 'utf8');
fs.mkdirSync(path.join(target, 'assets'), { recursive: true });
const copy = (from, to) => fs.copyFileSync(path.join(source, from), path.join(target, 'assets', to));
copy('images/background/tower_background.png', 'tower.png');
copy('images/character/characterIdleFrame1.png', 'character.png');
copy('images/mainMenu/Background_main_menu.jpeg', 'menu.jpeg');
copy('2D Pixel Art Platformer Biome - Plains/Sprites.png', 'tiles.png');
const atlas = fs.readFileSync(path.join(source, '2D Pixel Art Platformer Biome - Plains/Sprites.png.meta'), 'utf8');
const rects = new Map([...atlas.matchAll(/      rect:\s+serializedVersion: 2\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)[\s\S]*?      internalID: (-?\d+)/g)]
    .map(m => [m[5], m.slice(1, 5).map(Number)]));
const spriteArray = scene.split('  m_TileSpriteArray:')[1].split('  m_TileMatrixArray:')[0];
const sprites = [...spriteArray.matchAll(/m_Data: \{fileID: (-?\d+),/g)].map(m => {
    if (!rects.has(m[1])) throw new Error(`Missing sprite ${m[1]}`);
    return rects.get(m[1]);
});
const tiles = [...scene.matchAll(/- first: \{x: (-?\d+), y: (-?\d+), z: 0\}\s+second:[\s\S]*?m_TileSpriteIndex: (\d+)/g)]
    .map(m => m.slice(1).map(Number));
// The collider tilemap's local translation is shared by its saved caster paths.
const offset = [-0.10813868, -0.03];
const casterText = scene.split(/--- !u!/).filter(block => block.includes('m_SelfShadows:')).join('\n');
const casters = [...casterText.matchAll(/  m_ShapePath:\s*\n((?:  - \{x: [^\n]+\n)+)/g)]
    .map(m => [...m[1].matchAll(/x: (-?[\d.]+), y: (-?[\d.]+)/g)].map(p => [Number(p[1]) + offset[0], Number(p[2]) + offset[1]]))
    .filter(p => p.length >= 3);
const level = { source: 'https://github.com/kev1n012/Shadow-Jumper/tree/Dev-Game',
    commit: '9d215f750e627629f333ec01a0dbf14c90d73e09', tiles, sprites, casters, offset,
    spawn: [-9.24, 0.7], physics: { maxSpeed: 8, acceleration: 15, deceleration: 20,
        jumpForce: 7, jumpCutMultiplier: 0.4, fallGravityMultiplier: 1.3, shadowLength: 5 } };
fs.writeFileSync(path.join(target, 'level.json'), JSON.stringify(level));
console.log(`Imported ${tiles.length} tiles, ${casters.length} shadow outlines, ${sprites.length} sprites.`);
