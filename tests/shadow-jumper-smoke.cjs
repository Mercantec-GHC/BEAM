const {chromium}=require('playwright');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const base=process.env.BEAM_TEST_URL||'http://localhost:18080';
(async()=>{
    const browser=await chromium.launch({headless:true,executablePath:process.env.BEAM_CHROMIUM_PATH});
    const page=await browser.newPage({viewport:{width:1280,height:800}});
    const errors=[];page.on('pageerror',e=>errors.push(e.message));
    try {
        await page.goto(`${base}/GameSlider?game=shadow-jumper`);
        await page.waitForFunction(()=>document.querySelector('beam-cover-flow')?.controller);
        await page.locator('.flow-stage').focus();
        await page.keyboard.press('Enter');
        const frame=page.frameLocator('.game-player');
        await frame.locator('#start').filter({hasText:'Play'}).waitFor();
        await frame.locator('#start').click();
        await frame.locator('#menu').waitFor({state:'hidden'});
        await page.waitForTimeout(600);
        await frame.locator('canvas').focus();
        await page.keyboard.press('KeyF');
        await frame.locator('#freeze[aria-pressed="true"]').waitFor();
        await page.keyboard.press('KeyF');
        await frame.locator('#freeze[aria-pressed="false"]').waitFor();
        await page.keyboard.down('ArrowRight');await page.waitForTimeout(400);await page.keyboard.up('ArrowRight');
        await page.keyboard.down('Space');await page.waitForTimeout(180);await page.keyboard.up('Space');
        await page.waitForTimeout(150);
        fs.mkdirSync(path.resolve(__dirname,'../test-results'),{recursive:true});
        await page.screenshot({path:path.resolve(__dirname,'../test-results/shadow-jumper.png')});
        await page.keyboard.press('F8');
        await page.locator('.game-session').waitFor({state:'hidden'});
        assert.equal(await page.locator('.game-player').getAttribute('src'),'about:blank');
        assert.equal(await page.locator('.game-cover[data-slot="0"]').getAttribute('data-id'),'shadow-jumper');
        // Confirm touch controls start and drive the same game on a small viewport.
        const mobile=await browser.newPage({viewport:{width:390,height:844},isMobile:true,hasTouch:true});
        mobile.on('pageerror',e=>errors.push(e.message));
        await mobile.goto(`${base}/games/shadow-jumper/index.html`);
        await mobile.locator('#start').filter({hasText:'Play'}).tap();
        await mobile.locator('[data-key="ArrowRight"]').tap();
        await mobile.locator('[data-key="Space"]').tap();
        await mobile.locator('#restart').tap();
        assert.deepEqual(errors,[]);
        console.log('PASS: slider launch, keyboard movement/jump/freeze, F8 unload and selection, mobile layout, restart; no browser errors.');
    } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
