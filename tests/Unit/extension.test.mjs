import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
for (const browser of ['chrome', 'edge']) {
  const source = fs.readFileSync(new URL('../../browser-extension/' + browser + '/rules.js', import.meta.url),'utf8');
  const {rulesFor} = await import('data:text/javascript;base64,' + Buffer.from(source).toString('base64'));
  test(browser + ' domains, redirects and exact lesson exception', () => {
    const rules = rulesFor(['youtube.com'], ['https://www.youtube.com/watch?v=study']);
    assert.deepEqual(rules[0].condition.requestDomains,['youtube.com']);
    assert.equal(rules[1].action.type,'redirect');
    assert.equal(rules[2].condition.urlFilter,'|https://www.youtube.com/watch?v=study|');
    assert.ok(rules[2].priority > rules[1].priority);
    assert.deepEqual(rulesFor([],[]),[]);
  });
}
