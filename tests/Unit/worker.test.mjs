import test from 'node:test';
import assert from 'node:assert/strict';

function fakeChrome() {
  const state = { dynamic: [], session: [{ id: 9 }], storage: {}, alarms: {}, ports: [], onAlarm: [] };
  globalThis.chrome = {
    declarativeNetRequest: {
      getDynamicRules: async () => state.dynamic,
      getSessionRules: async () => state.session,
      updateDynamicRules: async ({ removeRuleIds, addRules }) => {
        state.dynamic = state.dynamic.filter(rule => !removeRuleIds.includes(rule.id)).concat(addRules);
      },
      updateSessionRules: async ({ removeRuleIds }) => {
        state.session = state.session.filter(rule => !removeRuleIds.includes(rule.id));
      }
    },
    storage: { local: { get: async key => ({ [key]: state.storage[key] }), set: async values => { Object.assign(state.storage, values); } } },
    alarms: { create: (name, options) => { state.alarms[name] = options; }, onAlarm: { addListener: f => state.onAlarm.push(f) } },
    runtime: {
      lastError: undefined,
      onStartup: { addListener() {} },
      onInstalled: { addListener() {} },
      connectNative: () => {
        const port = { sent: [], message: [], disconnect: [] };
        port.postMessage = m => port.sent.push(m);
        port.onMessage = { addListener: f => port.message.push(f) };
        port.onDisconnect = { addListener: f => port.disconnect.push(f) };
        state.ports.push(port);
        return port;
      }
    }
  };
  return state;
}
const settle = () => new Promise(resolve => setTimeout(resolve, 20));
const policy = { seconds: 600, domains: ['youtube.com'], lessons: ['https://www.youtube.com/watch?v=study'] };
let run = 0;

for (const browser of ['chrome', 'edge']) {
  const load = async () => {
    const state = fakeChrome();
    await import(new URL(`../../browser-extension/${browser}/worker.js?run=${run++}`, import.meta.url));
    return state;
  };

  test(browser + ' applies persistent rules and announces itself', async () => {
    const state = await load();
    const port = state.ports[0];
    assert.deepEqual(port.sent[0], { action: 'browser', name: browser });
    port.message[0](policy); await settle();
    assert.equal(state.dynamic.length, 3);
    assert.deepEqual(state.session, [], 'old session rules are migrated away');
    assert.deepEqual(port.sent.at(-1), { action: 'applied' });
    assert.ok(state.storage.until > Date.now());
  });

  test(browser + ' keeps blocking when the service link drops mid-session', async () => {
    const state = await load();
    const port = state.ports[0];
    port.message[0](policy); await settle();
    port.disconnect[0](); await settle();
    assert.equal(state.dynamic.length, 3, 'rules must not be cleared on disconnect');
    assert.equal(state.alarms.expire.when, state.storage.until);

    const realNow = Date.now;
    Date.now = () => state.storage.until + 1;
    try { for (const f of state.onAlarm) f({ name: 'expire' }); await settle(); }
    finally { Date.now = realNow; }
    assert.deepEqual(state.dynamic, [], 'rules clear once the stored end time passes');
  });

  test(browser + ' clears rules when the service ends the session', async () => {
    const state = await load();
    const port = state.ports[0];
    port.message[0](policy); await settle();
    port.message[0]({ seconds: 0, domains: [], lessons: [] }); await settle();
    assert.deepEqual(state.dynamic, []);
    assert.equal(state.storage.until, 0);
  });
}
