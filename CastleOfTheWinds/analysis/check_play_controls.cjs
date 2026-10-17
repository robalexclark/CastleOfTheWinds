// Client control-flow regression with a small DOM test double; this does not verify browser rendering.
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict'),path=require('node:path');
const root=path.resolve(__dirname,'../wwwroot'),html=fs.readFileSync(path.join(root,'play.html'),'utf8');
const paint=[];
class Element{
 constructor(id=''){this.id=id;this.children=[];this.listeners={};this.hidden=false;this.disabled=false;this.value='45';this.textContent='';this.dataset={};this.clientHeight=256;this.clientWidth=256;}
 addEventListener(name,fn){this.listeners[name]=fn;}
 append(...children){this.children.push(...children);}
 replaceChildren(...children){this.children=children;}
 setAttribute(name,value){this[name]=value;}
 focus(){if(!this.disabled)this.focused=true;}
 getContext(){return{drawImage(...args){paint.push(['image',...args.slice(1)]);},save(){paint.push(['save']);},restore(){paint.push(['restore']);},translate(...args){paint.push(['translate',...args]);},scale(...args){paint.push(['scale',...args]);},fillRect(){},createPattern(){return{};}};}
}
const elements=new Map([...html.matchAll(/id="([^"]+)"/g)].map(match=>[match[1],new Element(match[1])]));
const fields=Array.from({length:4},()=>new Element()),directions=Array.from({length:8},(_,i)=>{const e=new Element();e.dataset.action=String(i+1);return e;});
elements.get('creation').querySelectorAll=()=>fields;elements.get('game').hidden=true;
const calls=[],responses=[];
const context=vm.createContext({document:{getElementById(id){assert(elements.has(id),`Missing actual HTML element ${id}`);return elements.get(id);},querySelectorAll:()=>directions,createElement:()=>new Element()},sessionStorage:{getItem:()=>null,setItem(){},removeItem(){}},Image:class{async decode(){}},fetch:async(url,options)=>{if(url==='/api/1/starting-spells')return{ok:true,status:200,json:async()=>[{index:0,name:'Heal Minor Wounds'}]};calls.push({url,options});assert(responses.length,'Unexpected fetch');const result=responses.shift();if(result instanceof Error)throw result;return{ok:true,status:200,json:async()=>result};}});
vm.runInContext(fs.readFileSync(path.join(root,'play.js'),'utf8'),context);
const base={x:11,y:18,health:20,maximumHealth:20,mana:10,maximumMana:10,level:1,calendar:[0,0,0,0,0,0,0],wallet:1500,bank:0,merchant:null,bag:[],ground:[],message:''};
const entered={...base,x:10,merchant:{name:'Merchant',stock:[{handle:1,name:'Normal Armor',price:1000},{handle:2,name:'Normal Sword',price:2000}]}};
(async()=>{
 vm.runInContext(`id='test';state=${JSON.stringify(base)};background={};backgroundArea=0;avatar={};game.hidden=false;form.hidden=true;draw();`,context);
 responses.push(entered);await vm.runInContext('move(7)',context);
 const buyButtons=()=>elements.get('stock').children.map(row=>row.children[2].children[0]);
 assert.equal(buyButtons()[0].disabled,false,'Affordable buy stayed disabled after entering');assert.equal(buyButtons()[1].disabled,true);
 assert(directions.every(button=>button.disabled));assert(elements.get('viewport').hidden);assert(elements.get('close-merchant').focused);
 const purchased={...entered,wallet:500,bag:[{...entered.merchant.stock[0],canEquip:true,canSell:true}],equipment:[{slot:0,label:'Armor',handle:0,name:'Empty',canRemove:false}],merchant:{...entered.merchant,stock:[entered.merchant.stock[1]]}};
 responses.push(purchased);await vm.runInContext("trade('buy',{handle:1})",context);
 assert.equal(JSON.parse(calls.at(-1).options.body).handle,1);assert(buyButtons().every(button=>button.disabled));assert.equal(elements.get('bag-list').children.length,1);
 const equipped={...purchased,bag:[],equipment:[{slot:0,label:'Armor',handle:1,name:'Normal Armor',canRemove:true}]};
 responses.push(equipped);await elements.get('bag-list').children[0].children[0].listeners.click();
 assert.equal(calls.at(-1).url,'/api/games/test/equipment/equip');assert.equal(JSON.parse(calls.at(-1).options.body).handle,1);
 assert.equal(elements.get('equipment-list').children[0].children[0].disabled,false);
 responses.push(purchased);await elements.get('equipment-list').children[0].children[0].listeners.click();
 assert.equal(calls.at(-1).url,'/api/games/test/equipment/unequip');assert.equal(JSON.parse(calls.at(-1).options.body).slot,0);
 const sold={...purchased,wallet:1100,bag:[{handle:3,name:'6 pieces of Gold',price:0,canEquip:false,canSell:false}]};
 responses.push(sold);await elements.get('bag-list').children[0].children[1].listeners.click();
 assert.equal(calls.at(-1).url,'/api/games/test/merchant/sell');assert.equal(elements.get('bag-list').children[0].children.length,0,'Loose coins gained equipment/sale controls');
 responses.push({...sold,merchant:null,x:11});await vm.runInContext("trade('close')",context);
 assert(directions.every(button=>!button.disabled));assert.equal(elements.get('viewport').hidden,false);assert(elements.get('scene').focused);
 responses.push({...base,area:1,x:10,y:39},{scene:{width:48,height:40},assets:[{kind:2,resourceId:314,resourceIndex:1}],brushes:[],operations:[{kind:2,resourceId:314,x:32,y:64,width:32,height:32,mirrored:true},{kind:2,resourceId:314,x:64,y:64,width:32,height:32}]});
 await vm.runInContext('move(1)',context);assert.equal(calls.at(-1).url,'/api/1/first-area-scene');
 const mirrorStart=paint.findIndex(call=>call[0]==='save');assert(mirrorStart>=0);assert.deepEqual(paint.slice(mirrorStart,mirrorStart+6),[['save'],['translate',64,64],['scale',-1,1],['image',0,0,32,32],['restore'],['image',64,64,32,32]]);
 assert.equal(elements.get('scene').width,1536);assert.equal(elements.get('scene').height,1280);assert(elements.get('viewport').scrollTop>1000);
 const liveFrame={scene:{width:48,height:40},assets:[],brushes:[],operations:[]};
 responses.push({...base,area:2,x:24,y:39},liveFrame);await vm.runInContext('move(1)',context);assert.equal(calls.at(-1).url,'/api/games/test/scene');
 responses.push({...base,area:2,x:24,y:38},liveFrame);await vm.runInContext('move(1)',context);assert.equal(calls.at(-1).url,'/api/games/test/scene','Same-area movement kept a stale scene');
 responses.push({...base,area:2,x:24,y:38},liveFrame);await vm.runInContext("trade('unequip',{slot:0},'equipment')",context);assert.equal(calls.at(-2).url,'/api/games/test/equipment/unequip');assert.equal(calls.at(-1).url,'/api/games/test/scene');
 const floorItem={handle:91,name:'Leather Armor',price:0},floorState={...base,area:2,x:18,y:19,ground:[floorItem],clock:100};
 vm.runInContext(`state=${JSON.stringify(floorState)};draw();`,context);assert.equal(elements.get('ground-list').children[0].textContent,'Leather Armor');assert.equal(elements.get('get-items').hidden,false);
 responses.push(new Error('Pickup unavailable'));await elements.get('get-items').listeners.click();assert.equal(calls.at(-1).url,'/api/games/test/items/get');assert.equal(elements.get('ground-list').children.length,1);assert.equal(elements.get('get-items').disabled,false);
 responses.push({...floorState,ground:[],bag:[{...floorItem,canEquip:true,canSell:false}]},liveFrame);await elements.get('get-items').listeners.click();assert.equal(calls.at(-2).url,'/api/games/test/items/get');assert.equal(calls.at(-1).url,'/api/games/test/scene');assert.equal(elements.get('ground').hidden,true);assert.equal(elements.get('bag-list').children.length,1);assert.equal(vm.runInContext('state.clock',context),100);
 responses.push({...floorState,ground:[],message:'Floor is Empty!'},liveFrame);let getKeyBlocked=false;await elements.get('scene').listeners.keydown({key:'G',preventDefault(){getKeyBlocked=true;}});assert(getKeyBlocked);assert.equal(calls.at(-2).url,'/api/games/test/items/get');
 vm.runInContext('delete state.ground;draw();',context);assert.equal(elements.get('get-items').hidden,true);const legacyCalls=calls.length;await vm.runInContext('getItems()',context);assert.equal(calls.length,legacyCalls);
 responses.push(liveFrame);await vm.runInContext(`attach(${JSON.stringify({id:'saved-game',state:{...base,area:2,x:24,y:38},avatarResourceIndex:1})})`,context);assert.equal(calls.at(-1).url,'/api/games/saved-game/scene');vm.runInContext("id='test'",context);
 const dead={...base,area:2,x:24,y:38,health:-1,deathReason:'Killed by a Goblin'};
 responses.push(dead,liveFrame);await vm.runInContext('move(1)',context);assert(directions.every(button=>button.disabled));assert.equal(elements.get('new-character').disabled,false);assert(elements.get('new-character').focused);assert.equal(elements.get('message').textContent,'Killed by a Goblin');
 const deathCalls=calls.length;await vm.runInContext("move(1);trade('unequip',{slot:0},'equipment');getItems()",context);assert.equal(calls.length,deathCalls,'Dead character sent an action');
 vm.runInContext(`state=${JSON.stringify({...base,area:2})}`,context);
 responses.push({...base,area:0,x:13,y:0},{scene:{width:27,height:28},assets:[],brushes:[],operations:[]});
 await vm.runInContext('move(5)',context);assert.equal(calls.at(-1).url,'/api/1/opening-scene');assert.equal(elements.get('scene').width,864);
 const history={...base,story:{id:1,text:'Original farm story\r\nSecond paragraph'}};
 responses.push(history);await vm.runInContext('move(1)',context);
 assert.equal(elements.get('story').hidden,false);assert.equal(elements.get('story-text').textContent,history.story.text);assert(elements.get('game').inert);assert(directions.every(button=>button.disabled));assert(elements.get('new-character').disabled);assert(elements.get('close-story').focused);
 const requestCount=calls.length;await vm.runInContext('move(1)',context);assert.equal(calls.length,requestCount,'Pending history allowed a movement request');
 await vm.runInContext(`attach(${JSON.stringify({id:'test',state:history,avatarResourceIndex:1})})`,context);assert(elements.get('game').inert);assert(elements.get('close-story').focused);
 responses.push({...base,story:null});await elements.get('close-story').listeners.click();assert.equal(calls.at(-1).url,'/api/games/test/story/close');assert.equal(elements.get('story').hidden,true);assert.equal(elements.get('game').inert,false);assert(directions.every(button=>!button.disabled));
 const pendingSpell={...base,level:2,spellChoice:{level:2,choices:[{index:1,name:'Detect Objects'},{index:3,name:'Magic Arrow'}]}};
 vm.runInContext(`state=${JSON.stringify(pendingSpell)};draw();focusGame();`,context);
 const spellSelect=elements.get('level-spell'),learnButton=elements.get('learn-spell');
 assert.equal(elements.get('spell-choice').hidden,false);assert(elements.get('game').inert);assert(directions.every(button=>button.disabled));assert(elements.get('new-character').disabled);assert(spellSelect.focused);assert.equal(spellSelect.value,'1');assert.equal(spellSelect.children[1].textContent,'Magic Arrow');
 const blockedCalls=calls.length;await vm.runInContext('move(1)',context);await vm.runInContext("trade('equip',{handle:1},'equipment')",context);assert.equal(calls.length,blockedCalls,'Pending spell choice allowed another game action');
 spellSelect.value='3';vm.runInContext('draw()',context);assert.equal(spellSelect.value,'3');
 let tabBlocked=false;elements.get('spell-choice').listeners.keydown({key:'Tab',target:learnButton,shiftKey:false,preventDefault(){tabBlocked=true;}});assert(tabBlocked&&spellSelect.focused);
 responses.push(new Error('Choice temporarily unavailable'));await learnButton.listeners.click();assert.equal(calls.at(-1).url,'/api/games/test/spells/learn');assert.deepEqual(JSON.parse(calls.at(-1).options.body),{index:3});assert(elements.get('game').inert);assert.equal(spellSelect.value,'3');assert(!learnButton.disabled);assert(elements.get('message').textContent.includes('temporarily unavailable'));
 await vm.runInContext(`attach(${JSON.stringify({id:'test',state:pendingSpell,avatarResourceIndex:1})})`,context);assert(elements.get('game').inert);assert(spellSelect.focused);assert.equal(elements.get('spell-choice').hidden,false);
 responses.push({...base,level:2,spellChoice:null,spells:[{index:3,name:'Magic Arrow',manaCost:1}]});await elements.get('spell-choice').listeners.keydown({key:'Enter',target:spellSelect,preventDefault(){}});assert.equal(elements.get('spell-choice').hidden,true);assert.equal(elements.get('game').inert,false);assert(directions.every(button=>!button.disabled));assert(elements.get('scene').focused);
 responses.push({...base,area:1,x:10,y:39},new Error('Scene unavailable'));
 await vm.runInContext('move(1)',context);assert(elements.get('viewport').hidden);assert(directions.every(button=>button.disabled));assert(elements.get('message').textContent.includes('Reload to retry'));
 vm.runInContext(`state=${JSON.stringify({...base,area:2})};background={};backgroundArea=2;`,context);
 responses.push({...base,area:2,x:24,y:37},new Error('Live scene unavailable'));await vm.runInContext('move(1)',context);assert(elements.get('viewport').hidden);assert(directions.every(button=>button.disabled));assert(elements.get('message').textContent.includes('Reload to retry'));
 responses.push(liveFrame);await vm.runInContext(`attach(${JSON.stringify({id:'test',state:{...base,area:2,x:24,y:37},avatarResourceIndex:1})})`,context);assert.equal(elements.get('viewport').hidden,false);assert(directions.every(button=>!button.disabled));
 console.log('PASS play controls: shop entry enables affordable purchases, blocks movement, updates bag/funds, routes sale/equip/remove buttons, excludes loose-coin actions, close restores movement/focus, and area changes reload the correct scene/size and scroll to the player; story text/resume/Done preserve modal input rules; failed scene loading hides the stale map and keeps the session recoverable. Level-up choices preserve selection and pending state on failure/resume, block gameplay, trap keyboard focus and route OK/Enter to the spell API. Mirrored original icons use a saved canvas transform and restore it before the next draw. Live scenes refresh after movement/equipment and on resume; death blocks actions while allowing a new character; failed same-area refreshes hide stale maps and recover on reload. Get/G routes pile pickup, updates floor/bag without changing time, preserves failed pickups and remains hidden for older sessions. Browser appearance remains unverified.');
})().catch(error=>{console.error(error);process.exitCode=1;});
