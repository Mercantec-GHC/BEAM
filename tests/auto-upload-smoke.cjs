// Requires a running migrated BEAM instance. Creates and deletes its own game.
const { chromium } = require('playwright');
const assert = require('node:assert/strict');
const base = process.env.BEAM_TEST_URL || 'http://localhost:18080';

function zip(name, data) {
    let crc = 0xffffffff;
    for (const byte of data) {
        crc ^= byte;
        for (let bit = 0; bit < 8; bit++) crc = (crc >>> 1) ^ ((crc & 1) ? 0xedb88320 : 0);
    }
    crc = (~crc) >>> 0;
    const filename = Buffer.from(name);
    const header = Buffer.alloc(30);
    header.writeUInt32LE(0x04034b50); header.writeUInt16LE(20, 4);
    header.writeUInt32LE(crc, 14); header.writeUInt32LE(data.length, 18);
    header.writeUInt32LE(data.length, 22); header.writeUInt16LE(filename.length, 26);
    const directory = Buffer.alloc(46);
    directory.writeUInt32LE(0x02014b50); directory.writeUInt16LE(20, 4); directory.writeUInt16LE(20, 6);
    directory.writeUInt32LE(crc, 16); directory.writeUInt32LE(data.length, 20);
    directory.writeUInt32LE(data.length, 24); directory.writeUInt16LE(filename.length, 28);
    const end = Buffer.alloc(22);
    end.writeUInt32LE(0x06054b50); end.writeUInt16LE(1, 8); end.writeUInt16LE(1, 10);
    end.writeUInt32LE(directory.length + filename.length, 12);
    end.writeUInt32LE(header.length + filename.length + data.length, 16);
    return Buffer.concat([header, filename, data, directory, filename, end]);
}

(async () => {
    const browser = await chromium.launch({ headless: true, executablePath: process.env.BEAM_CHROMIUM_PATH });
    const page = await browser.newPage();
    let gameId;
    try {
        await page.goto(`${base}/emulated-games`);
        await page.waitForFunction(() => !document.querySelector('fieldset').disabled);
        assert.equal(await page.getByLabel('System / emulator', { exact: true }).inputValue(), 'auto');
        const title = `BEAM auto check ${Date.now()}`;
        await page.getByLabel('ROM file (required)', { exact: true }).setInputFiles({
            name: `${title.replaceAll(' ', '_')}.zip`, mimeType: 'application/zip',
            buffer: zip('original.nes', Buffer.from([0x4e, 0x45, 0x53, 0x1a, 1, 1, ...Array(10).fill(0), ...Array(24576).fill(0)]))
        });
        await page.getByRole('status').filter({ hasText: 'Game saved.' }).waitFor({ timeout: 30000 });
        const link = page.getByRole('link', { name: `Play ${title}`, exact: true });
        const launch = await link.getAttribute('href');
        gameId = new URL(launch, base).searchParams.get('game');
        const config = await (await fetch(`${base}/emulator/games/${gameId}`)).json();
        assert.equal(config.core, 'fceumm'); assert.equal(config.title, title);
        assert.equal((await fetch(base + config.romUrl)).status, 200);
        await page.reload();
        await page.waitForFunction(() => !document.querySelector('fieldset').disabled);
        await page.getByRole('link', { name: `Play ${title}`, exact: true }).waitFor();
        console.log('PASS: choosing ZIP installs automatically, fills title/core, persists and serves ROM');

        await page.getByLabel('ROM file (required)', { exact: true }).setInputFiles({
            name: 'cfrogger.zip', mimeType: 'application/zip', buffer: zip('cfrogger.svg', Buffer.from('<svg/>'))
        });
        await page.getByRole('alert').filter({ hasText: 'requires newer MAME' }).waitFor({ timeout: 30000 });
        assert.equal(await page.getByRole('link', { name: 'Play cfrogger', exact: true }).count(), 0);
        console.log('PASS: unsupported tabletop Frogger displays compatibility error without installation');

        await page.getByLabel('System / emulator', { exact: true }).selectOption('fceumm');
        await page.getByLabel('Title', { exact: true }).fill('Manual review');
        await page.getByLabel('Title', { exact: true }).press('Tab');
        await page.getByLabel('ROM file (required)', { exact: true }).setInputFiles({ name: 'manual.nes', mimeType: 'application/octet-stream', buffer: Buffer.from('NES\x1a') });
        assert.equal(await page.getByRole('link', { name: 'Play Manual review', exact: true }).count(), 0);
        assert.equal(await page.getByLabel('Title', { exact: true }).inputValue(), 'Manual review');
        console.log('PASS: manual emulator selection preserves title and waits for Save');
    } finally {
        if (gameId) {
            await page.goto(`${base}/emulated-games`);
            await page.waitForFunction(() => !document.querySelector('fieldset').disabled);
            await page.locator(`article[data-game-id="${gameId}"]`).getByRole('button', { name: /^Delete / }).click();
            await page.locator(`article[data-game-id="${gameId}"]`).waitFor({ state: 'detached' });
        }
        await browser.close();
    }
})().catch(error => { console.error(error); process.exitCode = 1; });
