// Creates its own category and database game; leaves existing games in place.
const { chromium } = require('playwright');
const assert = require('node:assert/strict');
const base = process.env.BEAM_TEST_URL || 'http://localhost:18080';
(async () => {
    const browser = await chromium.launch({ headless: true });
    const page = await browser.newPage();
    const name = `Category deletion QA ${Date.now()}`;
    const gameName = `Category game QA ${Date.now()}`;
    const button = name => page.getByRole('button', { name, exact: true });
    const gameRow = name => page.locator('li.list-group-item').filter({ has: button(`Edit ${name}`) });
    async function open() {
        await page.goto(`${base}/games`);
        await page.waitForFunction(() => !document.querySelector('#new-category').disabled);
    }
    async function assign(title) {
        await gameRow(title).getByRole('button', {name: `Edit ${title}`, exact:true}).click();
        await page.getByLabel(name, {exact:true}).check();
        await button('Save changes').click();
        await button('Save changes').waitFor({state:'detached'});
    }
    async function removeCategory() {
        await button(`Delete category ${name}`).click();
        await button('Confirm category deletion').click();
        await button(`Delete category ${name}`).waitFor({state:'detached'});
    }
    try {
        await open();
        await page.getByLabel('New category name', {exact:true}).fill(name);
        await button('Add category').click();
        await button(`Delete category ${name}`).waitFor();
        await page.getByLabel('Game name', {exact:true}).fill(gameName);
        await button('Add game').click();
        await gameRow(gameName).waitFor();
        await assign(gameName);
        await assign('Shadow Jump (Unity)');
        let selector = await (await fetch(`${base}/GameSlider`)).text();
        assert.ok(selector.includes(`data-name="${name}"`));
        await button(`Delete category ${name}`).click();
        await button('Cancel category deletion').click();
        assert.equal(await button(`Delete category ${name}`).count(), 1);
        // Delete while the editor holds a selected category, then save the stale draft.
        await gameRow(gameName).getByRole('button', {name:`Edit ${gameName}`,exact:true}).click();
        await removeCategory();
        assert.equal(await page.getByLabel(name,{exact:true}).count(),0);
        await button('Save changes').click();
        await button('Save changes').waitFor({state:'detached'});
        await open();
        assert.equal(await button(`Delete category ${name}`).count(),0);
        for (const title of [gameName, 'Shadow Jump (Unity)']) {
            assert.equal(await gameRow(title).count(),1);
            await gameRow(title).getByRole('button',{name:`Edit ${title}`,exact:true}).click();
            assert.equal(await page.getByLabel(name,{exact:true}).count(),0);
            await button('Cancel').click();
        }
        selector = await (await fetch(`${base}/GameSlider`)).text();
        assert.ok(!selector.includes(`data-name="${name}"`));
        assert.ok(selector.includes('Shadow Jump (Unity)'));
        await page.goto(`${base}/emulated-games`);
        await page.waitForFunction(()=>!document.querySelector('fieldset').disabled);
        assert.equal(await page.getByLabel(name,{exact:true}).count(),0);
        console.log('PASS: category delete cancellation, local/database assignments removed, games retained, stale editor save, reload persistence, selector and upload choices');
    } finally {
        await open();
        if (await button(`Delete category ${name}`).count()) await removeCategory();
        if (await gameRow(gameName).count()) {
            await gameRow(gameName).getByRole('button',{name:`Delete ${gameName}`,exact:true}).click();
            await button('Confirm delete').click();
            await gameRow(gameName).waitFor({state:'detached'});
        }
        await browser.close();
    }
})().catch(error=>{console.error(error);process.exitCode=1;});
