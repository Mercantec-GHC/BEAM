const { defineConfig } = require('@playwright/test');
module.exports = defineConfig({
    testDir: './tests/e2e',
    timeout: 60000,
    expect: { timeout: 15000 },
    workers: 1,
    forbidOnly: !!process.env.CI,
    retries: process.env.CI ? 1 : 0,
    reporter: [['list'], ['html', { open: 'never' }], ['junit', { outputFile: 'test-results/e2e.xml' }]],
    use: {
        baseURL: process.env.BEAM_TEST_URL || 'http://localhost:18080',
        browserName: 'chromium',
        launchOptions: { executablePath: process.env.BEAM_CHROMIUM_PATH },
        trace: 'retain-on-failure',
        screenshot: 'only-on-failure'
    }
});
