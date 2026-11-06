const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
async function test(file){
 const elements=new Map();function element(){return{value:'',hidden:false,dataset:{},style:{},handlers:{},classList:{add(){}},setAttribute(){},append(){},replaceChildren(){},querySelector(){return null;},querySelectorAll(){return[];},addEventListener(name,fn){this.handlers[name]=fn;},showModal(){this.open=true;},close(){this.open=false;},getBoundingClientRect(){return{left:0,top:0,width:500,height:500};}};}
 const c={console,now:10000,location:{pathname:'/playtest/progression/'},document:{getElementById(id){if(!elements.has(id))elements.set(id,element());return elements.get(id);},createElement:element,createElementNS:element,querySelectorAll:()=>[],addEventListener(){},hidden:false,hasFocus:()=>true},window:{addEventListener(){}},setInterval(fn){(c.intervals??=[]).push(fn);return c.intervals.length;},clearInterval(){},setTimeout(){},localStorage:{data:new Map(),setItem(k,v){this.data.set(k,v);},getItem(k){return this.data.get(k)||null;}},crypto:{randomUUID:()=> 'test',getRandomValues:a=>{a[0]=0;return a;}},performance:{now:()=>c.now},fetch:()=>new Promise(()=>{}),Option:function(){}};
 vm.createContext(c);vm.runInContext(fs.readFileSync(file,'utf8'),c);
 vm.runInContext(`size=5;const original=Array(25).fill(0);original[0]=original[1]=original[2]=1;const bad=[...original];bad[0]=bad[1]=0;session={trials:[]};trial={id:'test',boardId:'test',cells:original,activeMilliseconds:50000,history:[{cells:original},{cells:bad,move:{start:0,end:1}}],cursor:1,events:[],memberships:[]};session.trials=[trial];refs={test:[{start:0,end:2}]};lastTick=performance.now();clockActive=true;`,c);
 c.now+=5000;vm.runInContext("$('undo').handlers.click()",c);assert.equal(vm.runInContext('trial.activeMilliseconds',c),55000);
 c.now+=1000;vm.runInContext("$('reset').handlers.click()",c);assert.equal(vm.runInContext('trial.activeMilliseconds',c),56000);
 vm.runInContext('trial.history=[{cells:original},{cells:bad,move:{start:0,end:1}}];trial.cursor=1;',c);
 c.fetch=async()=>({ok:true,json:async()=>({result:{status:'Unsolvable',solution:[]}})});
 c.now+=2000;await vm.runInContext("assist('superUndo')",c);assert.equal(vm.runInContext('trial.activeMilliseconds',c),58000);assert.equal(vm.runInContext('trial.cursor',c),0);
 vm.runInContext("$('pause').handlers.click()",c);c.now+=60000;vm.runInContext('tick()',c);assert.equal(vm.runInContext('trial.activeMilliseconds',c),58000);
 vm.runInContext("$('pause').handlers.click()",c);c.now+=1000;vm.runInContext('tick()',c);assert.equal(vm.runInContext('trial.activeMilliseconds',c),59000);

 if(file.includes('/progression/')){
  c.fakeWallNow=1000000;vm.runInContext('Date.now=()=>fakeWallNow;trial.finishedAt=new Date().toISOString();maybeInterstitial();',c);
  assert.equal(vm.runInContext('adActive',c),true);assert.equal(vm.runInContext('activeAd.durationMilliseconds',c),10000);
  assert.equal(vm.runInContext('trial.activeMilliseconds',c),59000);
  let blocked=false;elements.get('interstitial').handlers.cancel({preventDefault(){blocked=true;}});assert(blocked);
  c.fakeWallNow+=10001;c.intervals.at(-1)();assert.equal(vm.runInContext('adActive',c),false);
  vm.runInContext('maybeInterstitial()',c);assert.equal(vm.runInContext('adActive',c),false);
  assert.equal(vm.runInContext('session.adEvents.at(-1).type',c),'interstitialCooldownSkipped');
  c.fakeWallNow+=180000;c.crypto.getRandomValues=a=>{a[0]=4294967295;return a;};vm.runInContext('maybeInterstitial()',c);
  assert.equal(vm.runInContext('activeAd.durationMilliseconds',c),20000);
  assert.equal(vm.runInContext('trial.activeMilliseconds',c),59000);
  console.log('Interstitial 10–20s bounds, Escape blocking, cooldown, and solve-time exclusion passed.');
 }
 console.log(file+': undo/reset/Super Undo preserve cumulative time; pause/resume excludes 60 seconds.');
}
(async()=>{for(const file of ['wwwroot/playtest/iteration-1/app.js','wwwroot/playtest/progression/app.js'])await test(file);})().catch(e=>{console.error(e);process.exitCode=1;});

