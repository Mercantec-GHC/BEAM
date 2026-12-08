const { test, expect } = require('@playwright/test');
const { randomUUID } = require('node:crypto');

test('catalog create, edit, persistence, selector sync and confirmed deletion', async ({ page }) => {
    const title = `E2E ${randomUUID()}`;
    const edited = `${title} edited`;
    const row = name => page.locator('li.list-group-item').filter({ has: page.getByRole('button', { name: `Edit ${name}`, exact: true }) });
    const open = async () => {
        await page.goto('/games');
        await expect(page.getByLabel('Game name', { exact: true })).toBeEnabled();
    };
    try {
        await open();
        await page.getByLabel('Game name', { exact: true }).fill(title);
        await page.getByRole('button', { name: 'Add game', exact: true }).click();
        await expect(row(title)).toBeVisible();
        await row(title).getByRole('button', { name: `Edit ${title}`, exact: true }).click();
        await page.getByLabel('Title', { exact: true }).fill(edited);
        await page.getByLabel('Launch URL', { exact: true }).fill('/games/beam-dodge/index.html');
        await page.getByLabel('Homemade', { exact: true }).check();
        await page.getByRole('button', { name: 'Save changes', exact: true }).click();
        await expect(row(edited)).toBeVisible();
        await open();
        await expect(row(edited)).toBeVisible();
        await page.goto('/GameSlider');
        expect(await page.locator('.game-data [data-title]').evaluateAll(nodes => nodes.map(n => n.dataset.title))).toContain(edited);
        await open();
        await row(edited).getByRole('button', { name: `Delete ${edited}`, exact: true }).click();
        await row(edited).getByRole('button', { name: 'Cancel', exact: true }).click();
        await expect(row(edited)).toBeVisible();
        await row(edited).getByRole('button', { name: `Delete ${edited}`, exact: true }).click();
        await row(edited).getByRole('button', { name: 'Confirm delete', exact: true }).click();
        await expect(row(edited)).toHaveCount(0);
        await open();
        await expect(row(edited)).toHaveCount(0);
        await page.goto('/GameSlider');
        expect(await page.locator('.game-data [data-title]').evaluateAll(nodes => nodes.map(n => n.dataset.title))).not.toContain(edited);
    } finally {
        await open();
        for (const name of [title, edited]) {
            if (await row(name).count()) {
                await row(name).getByRole('button', { name: `Delete ${name}`, exact: true }).click();
                await row(name).getByRole('button', { name: 'Confirm delete', exact: true }).click();
                await expect(row(name)).toHaveCount(0);
            }
        }
    }
});

test('library is cached and server pages fall back safely offline', async ({ page, context }) => {
    await page.goto('/play/index.html');
    await expect(page.locator('#status')).toHaveText('Library ready');
    await page.waitForFunction(() => !!navigator.serviceWorker.controller);
    await expect(page.getByRole('link', { name: 'Open game selector' })).toHaveAttribute('href', '/GameSlider');
    try {
        await context.route('**/*', route => route.abort('internetdisconnected'));
        await context.setOffline(true);
        await page.reload();
        await expect(page.getByRole('heading', { name: 'Your game library' })).toBeVisible();
        await page.goto('/games');
        await expect(page.getByRole('heading', { name: "You're offline" })).toBeVisible();
        await page.getByRole('link', { name: 'Open offline library' }).click();
        await expect(page.getByRole('heading', { name: 'Your game library' })).toBeVisible();
    } finally { await context.setOffline(false); }
});
test('cabinet launches game and F8 from game focus unloads and restores selection', async ({ page }) => {
    await page.goto('/GameSlider?game=shadow-jumper');
    await page.waitForFunction(() => !!document.querySelector('beam-cover-flow')?.controller);
    await page.locator('.flow-stage').focus();
    await page.keyboard.press('Enter');
    const game = page.frameLocator('.game-player');
    await game.locator('#start').click();
    await expect(game.locator('#menu')).toBeHidden();
    await game.locator('canvas').focus();
    await page.keyboard.press('KeyF');
    await expect(game.locator('#freeze')).toHaveAttribute('aria-pressed', 'true');
    await page.keyboard.press('F8');
    await expect(page.locator('.game-session')).toBeHidden();
    await expect(page.locator('.game-player')).toHaveAttribute('src', 'about:blank');
    await expect(page.locator('.game-cover[data-slot="0"]')).toHaveAttribute('data-id', 'shadow-jumper');
});


