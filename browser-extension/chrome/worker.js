import { rulesFor } from './rules.js';
const BROWSER = 'chrome';
let port;
let signature;
let queue = Promise.resolve();
// Rules are dynamic (they survive a browser restart) and stay in place when the link to the service drops:
// they are cleared only by the service itself or when the session end time stored here has passed.
async function replace(domains, lessons) {
  const next = JSON.stringify([domains, lessons]);
  if (next === signature) return;
  const [dynamic, session] = await Promise.all([
    chrome.declarativeNetRequest.getDynamicRules(),
    chrome.declarativeNetRequest.getSessionRules()
  ]);
  await chrome.declarativeNetRequest.updateDynamicRules({
    removeRuleIds: dynamic.map(rule => rule.id),
    addRules: rulesFor(domains, lessons)
  });
  if (session.length) await chrome.declarativeNetRequest.updateSessionRules({ removeRuleIds: session.map(rule => rule.id) });
  signature = next;
}
function apply(policy, connection) {
  queue = queue.then(async () => {
    const active = policy.seconds > 0 && policy.domains.length > 0;
    await chrome.storage.local.set({ until: active ? Date.now() + policy.seconds * 1000 : 0 });
    await replace(active ? policy.domains : [], active ? policy.lessons : []);
    connection?.postMessage({ action: 'applied' });
  }).catch(error => { console.error(error.message); signature = undefined; if (connection === port) connection?.postMessage({ action: 'error' }); });
}
function expire() {
  queue = queue.then(async () => {
    const { until = 0 } = await chrome.storage.local.get('until');
    if (until > Date.now()) { chrome.alarms.create('expire', { when: until }); return; }
    await replace([], []);
  }).catch(error => console.error(error.message));
}
function connect() {
  if (port) return;
  port = chrome.runtime.connectNative('org.focuslock.ultimate');
  port.onMessage.addListener(policy => apply(policy, port));
  port.onDisconnect.addListener(() => {
    void chrome.runtime.lastError;
    port = undefined;
    expire();
  });
  port.postMessage({ action: 'browser', name: BROWSER });
}
chrome.alarms.create('reconnect', { periodInMinutes: 0.5 });
chrome.alarms.onAlarm.addListener(alarm => { if (alarm.name === 'expire') { if (!port) expire(); } else connect(); });
chrome.runtime.onStartup.addListener(connect);
chrome.runtime.onInstalled.addListener(connect);
connect();
