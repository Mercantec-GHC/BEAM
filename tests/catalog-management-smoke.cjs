// Integration check against a running BEAM instance. Creates and removes its own database game.
const { chromium } = require('playwright');
const assert = require('node:assert/strict');
const base = process.env.BEAM_TEST_URL || 'http://localhost:18080';
(async () => {
    const browser = await chromium.launch({ headless: true });
    const page = await browser.newPage();
    const title = `Catalog management ${Date.now()}`;
    const row = name => page.locator('li.list-group-item').filter({ has: page.getByRole('button', { name: `Edit ${name}`, exact: true }) });
    async function open() {
        await page.goto(`${base}/games`);
        await page.getByRole('button', { name: 'Add game', exact: true }).waitFor();
        await page.waitForFunction(() => !document.querySelector('#game-name').disabled);
    }
    try {
        await open();
        for (const name of ['Shadow Jump (Unity)']) {
            assert.equal(await row(name).count(), 1, name);
            await row(name).getByRole('link', { name: 'Play online' }).waitFor();
        }
        // Save an unchanged bundled entry to exercise persistent overrides without altering the library.
        await row('Shadow Jump (Unity)').getByRole('button', { name: 'Edit Shadow Jump (Unity)', exact: true }).click();
        assert.equal(await page.getByLabel('Launch URL', { exact: true }).inputValue(), '/games/shadow-jump-unity/index.html');
        await page.getByRole('button', { name: 'Save changes', exact: true }).click();
        await page.getByRole('button', { name: 'Save changes', exact: true }).waitFor({ state: 'detached' });
        await page.getByLabel('Game name', { exact: true }).fill(title);
        await page.getByRole('button', { name: 'Add game', exact: true }).click();
        await row(title).waitFor();
        await row(title).getByRole('button', { name: `Edit ${title}`, exact: true }).click();
        await page.getByLabel('Title', { exact: true }).fill(title + ' edited');
        await page.getByLabel('Launch URL', { exact: true }).fill('/games/beam-dodge/index.html');
        await page.getByLabel('Homemade', { exact: true }).check();
        await page.getByLabel('Arcade', { exact: true }).check();
        await page.getByRole('button', { name: 'Save changes', exact: true }).click();
        await row(title + ' edited').waitFor();
        await open();
        await row(title + ' edited').waitFor();
        const selector = await (await fetch(`${base}/GameSlider`)).text();
        assert.ok(selector.includes(title + ' edited'));
        await row(title + ' edited').getByRole('button', { name: `Delete ${title} edited`, exact: true }).click();
        await row(title + ' edited').getByRole('button', { name: 'Cancel', exact: true }).click();
        assert.equal(await row(title + ' edited').count(), 1);
        await row(title + ' edited').getByRole('button', { name: `Delete ${title} edited`, exact: true }).click();
        await page.getByRole('button', { name: 'Confirm delete', exact: true }).click();
        await row(title + ' edited').waitFor({ state: 'detached' });
        await open();
        assert.equal(await row(title + ' edited').count(), 0);
        assert.ok(!(await (await fetch(`${base}/GameSlider`)).text()).includes(title + ' edited'));
        console.log('PASS: all local types, bundled save, database edit persistence, selector sync, delete cancellation and deletion');
    } finally {
        await open();
        for (const name of [title, title + ' edited']) {
            if (await row(name).count()) {
                await row(name).getByRole('button', { name: `Delete ${name}`, exact: true }).click();
                await page.getByRole('button', { name: 'Confirm delete', exact: true }).click();
                await row(name).waitFor({ state: 'detached' });
            }
        }
        await browser.close();
    }
})().catch(error => { console.error(error); process.exitCode = 1; });
