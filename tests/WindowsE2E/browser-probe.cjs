const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const https = require('node:https');
const assert = require('node:assert/strict');
const puppeteer = require(process.env.FOCUSLOCK_PUPPETEER || 'puppeteer-core');
const candidates = [
  ['Edge', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'],
  ['Brave', 'C:/Program Files/BraveSoftware/Brave-Browser/Application/brave.exe'],
  ['AVG', 'C:/Program Files/AVG/Browser/Application/AVGBrowser.exe']
];
async function testBrowser(name, executablePath, port) {
  const profile = fs.mkdtempSync(path.join(os.tmpdir(),'FocusLock-browser-'));
  const extension = path.join(profile,'fixture-extension');
  fs.cpSync(path.resolve(__dirname,'../../browser-extension/edge'),extension,{recursive:true});
  const workerFile=path.join(extension,'worker.js');
  const base='https://www.youtube.com:'+port;
  const lesson=base+'/lecture?id=1';
  const transport=`function fixturePort(){let emit;return {onMessage:{addListener(f){emit=f}},onDisconnect:{addListener(){}},postMessage(request){if(request.action==='browser')emit({domains:['youtube.com'],lessons:[${JSON.stringify(lesson)}]})}}}`;
  fs.writeFileSync(workerFile,transport+'\n'+fs.readFileSync(workerFile,'utf8').replace("chrome.runtime.connectNative('org.focuslock.ultimate')","fixturePort()"));
  let browser;
  try {
    browser = await puppeteer.launch({executablePath,userDataDir:profile,headless:true,pipe:true,
      enableExtensions:true,timeout:18000,protocolTimeout:12000,acceptInsecureCerts:true,
      args:['--no-first-run','--disable-background-networking','--no-default-browser-check',
        '--disable-sync','--enable-unsafe-extension-debugging','--no-proxy-server',
        '--host-resolver-rules=MAP *.youtube.com 127.0.0.1,MAP youtube.com 127.0.0.1','--load-extension='+extension]});

    const target = await browser.waitForTarget(t=>t.type()==='service_worker' && t.url().startsWith('chrome-extension://') && t.url().endsWith('/worker.js'),{timeout:12000});
    const worker = await target.worker();
    await worker.evaluate(async()=>{
      for(let i=0;i<60;i++){
        if((await chrome.declarativeNetRequest.getSessionRules()).length===3)return;
        await new Promise(r=>setTimeout(r,100));
      }
      throw Error("Fixture policy did not synchronize");
    });
    const page = await browser.newPage();
    await page.goto(base+'/watch?v=blocked',{timeout:8000});
    assert.match(page.url(),/^chrome-extension:.*blocked\.html$/);
    await page.goto(lesson,{timeout:8000});
    assert.equal(await page.title(),'FocusLock lecture fixture');
    console.log('PASS',name,'HTTPS subdomain redirected; exact lecture allowed.');
    await worker.evaluate(async()=>{const rules=await chrome.declarativeNetRequest.getSessionRules();await chrome.declarativeNetRequest.updateSessionRules({removeRuleIds:rules.map(r=>r.id)});});
    await page.goto(base+'/watch?v=blocked',{timeout:8000});
    assert.equal(await page.title(),'FocusLock lecture fixture');
    console.log('PASS',name,'access restored after removing rules.');
    const source=fs.readFileSync(path.join(extension,'rules.js'),'utf8').replace('export function','function');
    await worker.evaluate('(async()=>{'+source+';await chrome.declarativeNetRequest.updateSessionRules({addRules:rulesFor(["youtube.com"],['+JSON.stringify(lesson)+'])})})()');
    const settings=await browser.newPage();
    console.log(name,'opening extension details for private mode');
    await settings.goto('chrome://extensions',{waitUntil:'domcontentloaded',timeout:8000});
    const id=new URL(target.url()).host;
    await settings.evaluate(async id=>{
      await chrome.developerPrivate.updateProfileConfiguration({inDeveloperMode:true});
      await chrome.developerPrivate.updateExtensionConfiguration({extensionId:id,incognitoAccess:true});
    },id).catch(e=>console.log('Private configuration:',e.message));
    await new Promise(r=>setTimeout(r,1000));
    console.log(name,'requested private permission');
    const incognito=await settings.evaluate(async id=>(await chrome.developerPrivate.getExtensionInfo(id)).incognitoAccess.isActive,id);
    console.log(name,'private browsing permission:',incognito);
    if(incognito){
      const control=await browser.newPage();
      for(let i=0;i<8;i++){
        await control.goto(base+'/control',{timeout:4000});
        if(control.url().startsWith('chrome-extension://')) break;
        await new Promise(r=>setTimeout(r,400));
      }
      assert.ok(control.url().startsWith('chrome-extension://'),'normal policy missing after permission reload');
      await control.evaluate(()=>chrome.windows.create({incognito:true,focused:false,url:'about:blank#focuslock-probe'}));
      const privateTarget=await browser.waitForTarget(t=>t.url()==='about:blank#focuslock-probe',{timeout:5000});
      const privateTab=await privateTarget.page();
      await new Promise(r=>setTimeout(r,1200));
      await privateTab.goto(base+'/private',{timeout:8000});
      assert.match(privateTab.url(),/^chrome-extension:.*blocked\.html$/);
      console.log('PASS',name,'private browsing redirect.');
      await privateTab.close();
    }
  } finally {
    if(browser) await browser.close();
    if(path.dirname(profile)===os.tmpdir() && path.basename(profile).startsWith('FocusLock-browser-'))
      try {fs.rmSync(profile,{recursive:true,force:true,maxRetries:4,retryDelay:250});}catch(e){console.error(e.message);}
  }
}
(async()=>{
  const server=https.createServer({pfx:fs.readFileSync(process.argv[2]),passphrase:'fixture'},(_,res)=>{
    res.writeHead(200,{'Content-Type':'text/html'});res.end('<title>FocusLock lecture fixture</title>');});
  await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
  try {
    for(const [name,exe] of candidates) if(fs.existsSync(exe)) {
      try { await testBrowser(name,exe,server.address().port); }
      catch(e){ console.error('FAILED',name,e.message);process.exitCode=1; }
    }
  }finally{server.closeAllConnections();server.close();}
})();









