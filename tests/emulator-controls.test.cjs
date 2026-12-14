const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync(require('node:path').join(__dirname, '../src/BEAM.Web/wwwroot/emulator/runtime.js'), 'utf8');

async function configure(query = '', notifications = [], handlers = {}) {
    const context = vm.createContext({
        URLSearchParams,
        location: { origin: 'http://localhost', search: '?rom=/roms/tektagt.zip' + query },
        parent: { postMessage(message) { notifications.push(message); } },
        document: { createElement: () => ({}), body: { append() {} } },
        window: { addEventListener(type, listener) { handlers[type] = listener; } }
    });
    await vm.runInContext(source, context);
    return context.window;
}

test('four independent controller mappings preserve player-one keyboard controls', async () => {
    const config = await configure();
    const controls = config.EJS_defaultControls;
    assert.equal(Object.keys(controls).length, 4);
    for (let player = 0; player < 4; player++) {
        assert.equal(controls[player][2].value2, 'SELECT');
        assert.equal(controls[player][3].value2, 'START');
        assert.equal(controls[player][4].value2, 'DPAD_UP');
        assert.equal(controls[player][8].value2, 'BUTTON_1');
        assert.equal(controls[player][16].value2, 'LEFT_STICK_X:+1');
        assert.equal(controls[player][12].value2, 'LEFT_BOTTOM_SHOULDER');
        assert.equal(controls[player][3].value, player === 0 ? 'enter' : '');
        assert.equal(controls[player][24], undefined, 'gamepad buttons must not trigger save shortcuts');
    }
    controls[0][8].value2 = 'changed';
    assert.equal(controls[1][8].value2, 'BUTTON_1');
    assert.equal(config.EJS_startOnLoaded, true);
});

test('standalone exposes remapping while arcade keeps its toolbar hidden', async () => {
    assert.equal((await configure()).EJS_Buttons.gamepad, true);
    const arcade = await configure('&arcade=1');
    assert.ok(Object.values(arcade.EJS_Buttons).every(value => value === false));
});


test('optional browser permission failures do not abort the emulator, while other failures still report errors', async () => {
    const notifications = [], handlers = {};
    await configure('&arcade=1', notifications, handlers);
    handlers.unhandledrejection({ reason: { name: 'NotAllowedError', message: 'Wake Lock permission request denied' } });
    handlers.unhandledrejection({ reason: new Error('Wake Lock permission request denied') });
    assert.equal(notifications.length, 0);
    handlers.unhandledrejection({ reason: new Error('Core initialization failed') });
    assert.equal(notifications.at(-1).state, 'error');
});
