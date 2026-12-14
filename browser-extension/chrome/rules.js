export function rulesFor(domains, lessons) {
  let id = 0;
  const rules = [];
  if (domains.length) {
    rules.push({ id: ++id, priority: 1, action: { type: 'block' }, condition: { requestDomains: domains } });
    rules.push({ id: ++id, priority: 2, action: { type: 'redirect', redirect: { extensionPath: '/blocked.html' } },
      condition: { requestDomains: domains, resourceTypes: ['main_frame'] } });
  }
  for (const url of new Set(lessons)) {
    rules.push({ id: ++id, priority: 3, action: { type: 'allowAllRequests' },
      condition: { urlFilter: '|' + new URL(url).href + '|', isUrlFilterCaseSensitive: true, resourceTypes: ['main_frame'] } });
  }
  return rules;
}
