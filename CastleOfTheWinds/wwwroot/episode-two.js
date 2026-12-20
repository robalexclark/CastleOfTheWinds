'use strict';
const api='/api/2/games',form=document.getElementById('creation'),game=document.getElementById('game');
const canvas=document.getElementById('scene'),viewport=document.getElementById('viewport'),message=document.getElementById('message');
const cancelTargetButton=document.getElementById('cancel-target');
const overdrawDialog=document.getElementById('overdraw-confirmation');
const fields=[...form.querySelectorAll('input[type=number]')],importFile=document.getElementById('import-save'),importButton=document.getElementById('import-character'),loadFile=document.getElementById('load-save'),loadButton=document.getElementById('load-character'),saveButton=document.getElementById('save-character'),getItemsButton=document.getElementById('get-items'),takeFreeHandButton=document.getElementById('take-free-hand'),buttons=[...document.querySelectorAll('[data-action]')],images=new Map();
const targetCursor=document.getElementById('target-cursor');
let id=null,state=null,busy=false,targetTile=null;

async function request(url,options){
 const response=await fetch(url,options);let data;
 try{data=await response.json();}catch{throw Error(`Request failed (HTTP ${response.status}).`);}
 if(!response.ok){const error=Error(data.message||`Request failed (HTTP ${response.status}).`);error.status=response.status;throw error;}
 return data;
}

async function imageAt(index){
 if(images.has(index))return images.get(index);
 const image=new Image();image.src=`/api/2/resource/${index}`;await image.decode();images.set(index,image);return image;
}

async function renderScene(){
 const graphics=await request(`${api}/${id}/scene`),loaded=new Map();
 await Promise.all(graphics.assets.map(async asset=>loaded.set(`${asset.kind}:${asset.resourceId}`,await imageAt(asset.resourceIndex))));
 const layer=document.createElement('canvas');layer.width=graphics.scene.width*32;layer.height=graphics.scene.height*32;
 const context=layer.getContext('2d');if(!context)throw Error('Canvas rendering is unavailable.');
 context.imageSmoothingEnabled=false;context.fillStyle='white';context.fillRect(0,0,layer.width,layer.height);
 const brushes=new Map(graphics.brushes.map(brush=>{
  if(brush.color)return[brush.id,brush.color];
  const pattern=loaded.get(`1:${brush.id}`);if(!pattern)throw Error(`Missing original brush ${brush.id}.`);
  return[brush.id,context.createPattern(pattern,'repeat')];
 }));
 for(const draw of graphics.operations){
  if(draw.kind===1){
   const brush=brushes.get(draw.resourceId);if(!brush)throw Error(`Missing original brush ${draw.resourceId}.`);
   context.fillStyle=brush;const ox=draw.patternOriginX||0,oy=draw.patternOriginY||0;
   // shortcut: mirrored bitmap brushes only support captured zero origins; add native origin semantics before widening.
   if(draw.mirrored){if(ox||oy)throw Error('Unsupported mirrored bitmap brush origin.');context.save();context.translate(draw.x+draw.width,draw.y);context.scale(-1,1);context.fillRect(0,0,draw.width,draw.height);context.restore();}
   else if(ox||oy){context.save();context.translate(ox,oy);context.fillRect(draw.x-ox,draw.y-oy,draw.width,draw.height);context.restore();}
   else context.fillRect(draw.x,draw.y,draw.width,draw.height);
  }else if(draw.kind===4){
   if(draw.resourceId!==0x8007)throw Error(`Unsupported original pen ${draw.resourceId}.`);
   context.save();context.strokeStyle='black';context.lineWidth=1;context.beginPath();context.moveTo(draw.x,draw.y);context.lineTo(draw.x+draw.width,draw.y+draw.height);context.stroke();context.restore();
  }else{
   const image=loaded.get(`${draw.kind}:${draw.resourceId}`);if(!image)throw Error(`Missing original image ${draw.resourceId}.`);
   if(draw.mirrored){context.save();context.translate(draw.x+draw.width,draw.y);context.scale(-1,1);context.drawImage(image,0,0,draw.width,draw.height);context.restore();}
   else context.drawImage(image,draw.x,draw.y,draw.width,draw.height);
  }
 }
 mapLayer=layer;
 mapSymbols=graphics.mapSymbols;
 mapCells=graphics.scene.cells;
 canvas.width=layer.width;canvas.height=layer.height;
 viewport.hidden=false;
 paintMap();
 centerMap();
}

let mapLayer,mapSymbols,mapCells;
const fastMap=document.getElementById('fast-map');
fastMap.onchange=paintMap;
function paintMap(){
 if(!mapLayer)return;
 const output=canvas.getContext('2d');
 if(!output)throw Error('Canvas rendering is unavailable.');output.imageSmoothingEnabled=false;output.drawImage(mapLayer,0,0);
 if(!fastMap.checked||!viewport.classList.contains('overview'))return;
 output.font='bold 30px sans-serif';output.textAlign='center';output.textBaseline='middle';
 const columns=canvas.width/32;
 for(const [index,symbol] of Object.entries(mapSymbols||{})){
  const x=index%columns*32,y=Math.floor(index/columns)*32;
  output.fillStyle=symbol==='@'?'#ffdf55':'white';
  output.fillRect(x,y,32,32);
  output.fillStyle=symbol==='☹'?'#a00000':'#111';
  output.fillText(symbol,x+16,y+17,32);
 }
}

const mapButton=document.getElementById('map-mode');
function setOverview(enabled){
 viewport.classList.toggle('overview',enabled);
 mapButton.setAttribute('aria-pressed',String(enabled));
 paintMap();
 centerMap();
}
mapButton.onclick=()=>{
 setOverview(!viewport.classList.contains('overview'));
 canvas.focus({preventScroll:true});
};

function centerMap(){
 viewport.scrollTop=Math.max(0,state.y*32-viewport.clientHeight/2);
 viewport.scrollLeft=Math.max(0,state.x*32-viewport.clientWidth/2);
}

function targetPrompt(target){
 const name=target==='clairvoyance-spell'?'Clairvoyance':target.split('-').map(word=>word[0].toUpperCase()+word.slice(1)).join(' ');
 return name+' is ready. Click a tile or aim with the arrow keys and press Enter. Escape cancels.';
}

const attributeMeters=fields.map(field=>{
 const row=document.getElementById('attribute-values').insertRow();
 const name=document.createElement('th');
 name.scope='row';name.textContent=field.parentElement.textContent.trim();row.append(name);
 return ['Current','Base'].map(label=>{
  const meter=document.createElement('meter');
  meter.max=100;meter.setAttribute('aria-label',label+' '+name.textContent);
  const value=document.createElement('span');
  row.insertCell().append(meter,' ',value);
  return number=>{meter.value=number;value.textContent=number;};
 });
});

function showState(){
 const stats=state.stats;
 document.getElementById('character-name').textContent=stats.name||'Unnamed';
 document.getElementById("difficulty").textContent=["Easy","Intermediate","Difficult","Experts Only"][stats.difficulty]??"Unknown";
 document.getElementById("difficulty-symbol").textContent=["🟢","🟦","◆","⚠️"][stats.difficulty]??"";
 document.getElementById('next-level').textContent=stats.nextLevelAt==null?'Maximum level':stats.nextLevelAt.toLocaleString()+' XP';
 document.getElementById('armor-value').textContent=stats.armor;
 document.getElementById('weight').textContent=stats.weight.toLocaleString()+' ('+stats.ratedWeight.toLocaleString()+') g';
 document.getElementById('bulk').textContent=stats.bulk.toLocaleString()+' ('+stats.maximumBulk.toLocaleString()+') cm³';
 document.getElementById('speed').textContent=stats.speed==null?'—':stats.speed+'%';
 document.getElementById('movement-speed').textContent=stats.movementSpeed==null?'—':stats.movementSpeed+'%';
 const attributes=atob(state.attributes);
 attributeMeters.forEach(([current,base],i)=>{
  current(attributes.charCodeAt(i+4));base(attributes.charCodeAt(i));
 });
 document.getElementById('health').textContent=`Health ${state.health}/${state.maximumHealth}`;
 document.getElementById('mana').textContent=`Mana ${state.mana}/${state.maximumMana}`;
 document.getElementById('level').textContent=`Level ${state.level}`;
 document.getElementById('progress').textContent=`Character level ${state.characterLevel} · ${state.experience} XP`;
 document.getElementById('funds').textContent=`Purse ${state.wallet.toLocaleString()} · Bank ${state.bank.toLocaleString()} copper`;
 document.getElementById('clock').textContent=`Clock ${state.clock}`;
 document.getElementById('position').textContent=`Column ${state.x}, row ${state.y}`;
 document.getElementById('town-sign').textContent=state.sign||'';
 document.getElementById('market').hidden=!state.merchant;
 document.getElementById('market-title').textContent=state.merchant?.name||'';
 document.getElementById('market-funds').textContent=state.merchant?
  `Carrying ${state.merchant.carried.toLocaleString()} with ${state.merchant.bank.toLocaleString()} in the bank.`:'';
 const sage=state.merchant?.type===5,action=sage?'Identify':'Buy';
 document.getElementById('market-service').textContent=sage?
  (state.merchant.appraisals.length?'Identification fees in copper.':'You have no unidentified items.') :
  state.merchant?.type===11?'Sell unwanted items for up to 25 copper each.':'Prices in copper.';
 document.getElementById('market-stock').replaceChildren(...(sage?state.merchant.appraisals:state.merchant?.stock||[]).map(item=>{
  const row=document.createElement('li'),price=document.createElement('strong');
  const buy=document.createElement('button');buy.type='button';buy.className='market-buy';buy.textContent=action;
  buy.setAttribute('aria-label',`${action} ${item.name} for ${item.price} copper`);
  buy.addEventListener('click',()=>tradeItem(item,action));
  enableInspection(row,item);
  price.textContent=item.price.toLocaleString();row.append(item.name+' ',price,buy);return row;
 }));
 canvas.style.cursor=state.targeting?'crosshair':'';
 canvas.setAttribute('aria-label',state.targeting?targetPrompt(state.targeting):'Episode II map. Arrow keys or keypad move, Shift with a direction runs, M toggles map overview, V scrolls the map, I opens inventory, X inspects a tile, D disarms a trap, G gets items, F takes to free hand, S searches, less than climbs up and greater than climbs down.');
 cancelTargetButton.hidden=!state.targeting;
 targetTile=state.targeting?{x:state.x,y:state.y}:null;
 targetCursor.hidden=!targetTile;
 if(targetTile){setOverview(false);aim(0);}
 for(const [id,items] of [['bag',state.bag],['ground',state.ground],['free-hand',state.freeHand?[state.freeHand]:[]]]){
  const list=document.getElementById(id);list.replaceChildren();
  if(!items.length){const empty=document.createElement('li');empty.textContent='Empty';list.append(empty);continue;}
  for(const item of items){const entry=document.createElement('li');entry.append(document.createTextNode(item.name));enableInspection(entry,item);
   if(item.canSell)appendSale(entry,item);
   if(id==='bag'&&item.canUse){
    let target=null;
    if(state.identifyStaffHandles?.includes(item.handle)){
     target=document.createElement('select');target.setAttribute('aria-label','Staff target');
     for(const choice of state.identifyTargets)target.add(new Option(choice.name,choice.handle));
     target.add(new Option('No target (spends a charge and a turn)',0));
     entry.append(' ',target);
    }
    const use=document.createElement('button');use.type='button';use.className='use-item';use.textContent='Use';use.setAttribute('aria-label',`Use ${item.name}`);use.addEventListener('click',()=>useItem(item.handle,target?Number(target.value):null));entry.append(' ',use);}
   if((id==='bag'||id==='free-hand')&&item.canEquip){for(const slot of item.equipmentSlots||[]){const equip=document.createElement('button');equip.type='button';equip.className='equipment-action';equip.textContent=(item.equipmentSlots.length>1)?`Equip ${state.equipment.find(gear=>gear.slot===slot)?.label||''}`:'Equip';equip.setAttribute('aria-label',`Equip ${item.name}${item.equipmentSlots.length>1?` in ${state.equipment.find(gear=>gear.slot===slot)?.label||'selected slot'}`:''}`);equip.addEventListener('click',()=>changeEquipment('equip',item.handle,slot));entry.append(' ',equip);}}
   if(state.canTransferHand&&(id==='free-hand'||id==='bag'&&!state.freeHand)){
    const transfer=document.createElement('button'),holding=id==='free-hand';
    transfer.type='button';transfer.className='hand-transfer';
    transfer.textContent=holding?'Move to bag':'Hold in free hand';
    transfer.onclick=()=>holding?changeEquipment('unequip',7):changeEquipment('equip',item.handle,7);
    entry.append(' ',transfer);
   }
   list.append(entry);}
 }
 const equipment=document.getElementById('equipment');equipment.replaceChildren();
 for(const gear of state.equipment||[]){const entry=document.createElement('li');entry.append(document.createTextNode(`${gear.label}: ${gear.name}`));
  if(gear.canSell)appendSale(entry,gear);
  if(gear.canRemove||gear.removalBlockedByCurse){const remove=document.createElement('button');remove.type='button';remove.className='equipment-action';remove.textContent='Unequip';remove.setAttribute('aria-label',`Unequip ${gear.name}`);remove.addEventListener('click',()=>changeEquipment('unequip',gear.slot));entry.append(' ',remove);}
  if(gear.handle)enableInspection(entry,gear);
  equipment.append(entry);}
 const spells=document.getElementById('spells');spells.replaceChildren();
 for(const spell of state.spells||[]){const entry=document.createElement('li');const mana=spell.manaCost<0?`${-spell.manaCost} mana gained`:`${spell.manaCost} mana`;entry.append(document.createTextNode(`${spell.name} (${mana})`));
  if(spell.canCast){let target=null;if(spell.index===10||spell.index===17){target=document.createElement('select');target.setAttribute('aria-label',spell.index===10?'Item to identify':'Cursed item to uncurse');const items=spell.index===10?state.identifyTargets:state.removeCurseTargets;for(const item of items||[]){const option=document.createElement('option');option.value=item.handle;option.textContent=`${item.name} (${item.handle})`;target.append(option);}entry.append(' ',target);}const cast=document.createElement('button');cast.type='button';cast.className='cast-spell';cast.textContent='Cast';cast.setAttribute('aria-label',`Cast ${spell.name}`);cast.addEventListener('click',()=>castSpell(spell.index,target?Number(target.value):null));entry.append(' ',cast);}
  spells.append(entry);}
 const levelUpChoices=document.getElementById('level-up-choices'),levelUp=document.getElementById('level-up');levelUpChoices.replaceChildren();
 for(const choice of state.levelUpChoices||[]){const entry=document.createElement('li'),button=document.createElement('button');button.type='button';button.className='level-up-choice';button.textContent=choice.name;button.setAttribute('aria-label',`Learn ${choice.name}`);button.addEventListener('click',()=>chooseLevelUpSpell(choice.index));entry.append(button);levelUpChoices.append(entry);}
 levelUp.hidden=!state.levelUpChoices?.length;
 const story=document.getElementById('story');story.hidden=!state.story;
 if(state.story){document.getElementById('story-title').textContent=state.story.title||'Story';document.getElementById('story-text').textContent=state.story.text;document.getElementById('continue-story').textContent=state.story.title?'OK':state.story.hasNext?'Next page':'Done';}
}

const rename=document.getElementById('rename'),nameDialog=document.getElementById('name-dialog'),nameInput=document.getElementById('name-input');
rename.onclick=()=>{
 nameInput.value=state.stats.name;
 nameDialog.returnValue='';
 nameDialog.showModal();
 nameInput.select();
};
nameDialog.onclose=async()=>{
 if(nameDialog.returnValue!=='apply'||rename.disabled)return;
 setBusy(true);
 try{
  state=await request(`${api}/${id}/character/name`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(nameInput.value)});
  showState();message.textContent='Name updated.';
 }catch(error){message.textContent=error.message;}
 finally{finishTurn();}
};

function setBusy(value){
 busy=value;const choosingLevelUp=!!state?.levelUpChoices?.length;fields.forEach(field=>field.disabled=value||choosingLevelUp);document.getElementById('begin').disabled=value||choosingLevelUp;
 importFile.disabled=value||choosingLevelUp;importButton.disabled=value||choosingLevelUp;loadFile.disabled=value||choosingLevelUp;loadButton.disabled=value||choosingLevelUp;
 saveButton.disabled=value||choosingLevelUp||!id||!!state?.story||!!state?.deathReason||!!state?.targeting;
 rename.disabled=saveButton.disabled;
 disarmButton.disabled=openDoor.disabled=closeDoor.disabled=lookButton.disabled=inventoryButton.disabled=viewButton.disabled=mapButton.disabled=fastMap.disabled=saveButton.disabled;
 cancelTargetButton.disabled=value||choosingLevelUp||!state?.targeting;
 getItemsButton.disabled=value||choosingLevelUp||!id||!!state?.story||!!state?.deathReason||!!state?.targeting;
 takeFreeHandButton.disabled=value||choosingLevelUp||!id||!!state?.story||!!state?.deathReason||!!state?.targeting;
 document.querySelectorAll('.use-item,.market-buy,.market-sell').forEach(button=>button.disabled=value||choosingLevelUp||!!state?.story||!!state?.deathReason||!!state?.targeting);
 document.querySelectorAll('.equipment-action,.hand-transfer').forEach(button=>button.disabled=value||choosingLevelUp||!!state?.story||!!state?.deathReason||!!state?.targeting);
 document.querySelectorAll('.cast-spell').forEach(button=>button.disabled=value||choosingLevelUp||!!state?.story||!!state?.deathReason||!!state?.targeting);
 document.querySelectorAll('.level-up-choice').forEach(button=>button.disabled=value);
 buttons.forEach(button=>button.disabled=value||choosingLevelUp||!!state?.story||!!state?.deathReason||!!state?.targeting);document.getElementById('new-character').disabled=value||choosingLevelUp||!!state?.story||!!state?.targeting;
 document.getElementById('continue-story').disabled=value||choosingLevelUp;
}

async function attach(data){
 id=data.id;state=data.state;setOverview(false);sessionStorage.setItem('castle-episode-two-session',id);
 form.hidden=true;game.hidden=false;showState();await renderScene();
 canvas.focus();
 message.textContent=state.deathReason||(state.levelUpChoices?.length?'Choose a spell to continue the level-up.':state.targeting?targetPrompt(state.targeting):'Explore with the arrow keys or movement buttons.');
 if(state.deathReason)document.getElementById('new-character').focus();
}

async function begin(event){
 event.preventDefault();if(busy)return;
 const attributes=fields.map(field=>Number(field.value)),total=attributes.reduce((sum,value)=>sum+value,0);
 if(attributes.some(value=>!Number.isInteger(value)||value<20||value>72)||total<130||total>230){message.textContent='Choose four integer attributes from 20 to 72 with a combined total from 130 to 230.';return;}
 setBusy(true);message.textContent='Creating your Episode II character…';
 try{await attach(await request(api,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({attributes})}));}
 catch(error){message.textContent=error.message;}
 finally{setBusy(false);}
}

async function importCharacter(){
 if(busy)return;const file=importFile.files?.[0];
 if(!file){message.textContent='Choose a completed Episode I application-save file.';importFile.focus();return;}
 setBusy(true);message.textContent='Importing your Episode I character…';
 try{await attach(await request(api+'/import',{method:'POST',headers:{'Content-Type':'application/octet-stream'},body:file}));message.textContent='Imported '+file.name+'.';}
 catch(error){message.textContent=error.message;}
 finally{setBusy(false);}
}

async function loadCharacter(){
 if(busy)return;const file=loadFile.files?.[0];
 if(!file){message.textContent='Choose an Episode Two application-save file.';loadFile.focus();return;}
 setBusy(true);message.textContent='Loading your Episode Two save…';
 try{await attach(await request(api+'/load',{method:'POST',headers:{'Content-Type':'application/octet-stream'},body:file}));message.textContent='Loaded '+file.name+'.';}
 catch(error){message.textContent=error.message;}
 finally{setBusy(false);}
}

async function saveCharacter(){
 if(!id||busy)return;setBusy(true);message.textContent='Preparing your Episode II save…';
 try{
  const response=await fetch(`${api}/${id}/save`);
  if(!response.ok){let data={};try{data=await response.json();}catch{}throw Error(data.message||`Save failed (HTTP ${response.status}).`);}
  const url=URL.createObjectURL(await response.blob()),link=document.createElement('a');link.href=url;link.download='castle2.sav';link.click();setTimeout(()=>URL.revokeObjectURL(url),1000);
  message.textContent='Downloaded castle2.sav.';
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);canvas.focus();}
}

async function move(action,run=false){
 if(!id||busy||game.hidden||state?.story||state?.deathReason||state?.targeting||state?.levelUpChoices?.length)return;setBusy(true);
 const resting=action===59||action===80;
 let stop=false;
 function interrupt(event){
  if(event.repeat)return;
  stop=true;
  event.preventDefault();
  event.stopPropagation();
 }
 if(resting){
  document.addEventListener('keydown',interrupt,true);
  document.addEventListener('pointerdown',interrupt,true);
  message.textContent='Resting. Press a key or click to stop.';
 }
 try{
  const messages=[];
  let runPending=false;
  while(true){
   const result=await request(`${api}/${id}/move`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({action,run,stopOnSpecial:document.getElementById('stop-special').checked})});
   state=result.state;
   runPending=result.runPending;
   if(result.message)messages.push(result.message);
   if(!result.restPending||stop){
    if(result.restPending)messages.push('Rest stopped.');
    if(!result.moved&&!messages.length)messages.push(resting?'Already at full capacity.':'Movement blocked.');
    break;
   }
   message.textContent=`Resting. Health ${state.health}/${state.maximumHealth}, mana ${state.mana}/${state.maximumMana}. Press a key or click to stop.`;
  }
  showState();await renderScene();
  message.textContent=messages.join('\n')||' ';
  return messages.length===0&&(!run||runPending);
 }catch(error){
  if(resting)showState();
  message.textContent=error.message;
 }
 finally{
  document.removeEventListener('keydown',interrupt,true);
  document.removeEventListener('pointerdown',interrupt,true);
  finishTurn();
 }
}

function finishTurn(){
 setBusy(false);
 if(state?.story)document.getElementById('continue-story').focus();
 else if(state?.deathReason){
  message.textContent=[message.textContent.trimEnd(),state.deathReason].filter(Boolean).join('\n');
  document.getElementById('new-character').focus();
 }
 else canvas.focus();
}

async function getItems(){
 if(!id||busy||game.hidden||state?.deathReason||state?.targeting)return;setBusy(true);
 try{
  const result=await request(`${api}/${id}/items/get`,{method:'POST'});state=result.state;showState();await renderScene();
  message.textContent=result.messages.join('\n')||' ';
 }catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

async function takeToFreeHand(){
 if(!id||busy||game.hidden||state?.deathReason||state?.targeting)return;setBusy(true);
 try{const result=await request(`${api}/${id}/items/take-to-free-hand`,{method:'POST'});state=result.state;showState();await renderScene();message.textContent=result.messages.join('\n')||' ';}
 catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

function appendSale(entry,item){
 const sell=document.createElement('button');sell.type='button';sell.className='market-sell';
 sell.textContent=`Sell for ${item.price.toLocaleString()} copper`;
 sell.setAttribute('aria-label',`Sell ${item.name} for ${item.price} copper`);
 sell.addEventListener('click',()=>tradeItem(item,'Sell'));entry.append(sell);
}

async function tradeItem(item,action){
 if(!id||busy||!state?.merchant)return;
 document.getElementById('purchase-title').textContent=action+' item';
 document.querySelector('#purchase-confirmation [value=yes]').textContent=action;
 document.getElementById('purchase-text').textContent=`${action} ${item.name} for ${item.price.toLocaleString()} copper?`;
 if(!await confirmDialog(document.getElementById('purchase-confirmation')))return;
 setBusy(true);
 try{
  const result=await request(`${api}/${id}/merchant/${action.toLowerCase()}`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({handle:item.handle})});
  state=result.state;showState();message.textContent=result.messages.join('\n');
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);canvas.focus();}
}

async function useItem(handle,targetHandle){
 if(!id||busy||game.hidden||state?.deathReason||state?.targeting)return;setBusy(true);
 try{
  const result=await request(`${api}/${id}/items/use`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({handle,targetHandle})});
  state=result.state;showState();await renderScene();message.textContent=result.messages?.join('\n')||result.message||' ';
 }catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

async function playRingAnimation(animation){
 const context=canvas.getContext('2d');if(!context)return;const start=performance.now();
 for(let frame=0;frame<animation.frames.length;frame++){
  context.save();context.globalCompositeOperation='difference';context.strokeStyle='white';context.lineWidth=1;
  for(const radius of animation.frames[frame]){context.beginPath();context.arc(animation.x,animation.y,radius,0,Math.PI*2);context.stroke();}
  context.restore();const deadline=start+(frame+1)*animation.frameCentiseconds*10;
  await new Promise(resolve=>setTimeout(resolve,Math.max(0,deadline-performance.now())));
 }
}

async function changeEquipment(action,value,targetSlot){
 if(!id||busy||game.hidden||state?.deathReason||state?.targeting)return;setBusy(true);
 try{const body=action==='equip'?{handle:value,slot:targetSlot}:{slot:value};const result=await request(`${api}/${id}/items/${action}`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)});if(result.animation)await playRingAnimation(result.animation);state=result.state;showState();await renderScene();message.textContent=result.messages?.join('\n')||result.message||' ';}
 catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

function confirmDialog(dialog){
 return new Promise(resolve=>{
  dialog.returnValue='';
  dialog.addEventListener('close',()=>resolve(dialog.returnValue==='yes'),{once:true});
  dialog.showModal();
 });
}

async function castSpell(index,handle=null){
 if(!id||busy||game.hidden||state?.deathReason||state?.targeting)return;
 const spell=state.spells.find(item=>item.index===index),overdraw=spell&&state.mana<spell.manaCost;
 if(overdraw&&!await confirmDialog(overdrawDialog))return;
 setBusy(true);
 try{
  const choice={index,continueOverdraw:!!overdraw};if(handle!==null)choice.handle=handle;
  const result=await request(`${api}/${id}/spells/cast`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(choice)});
  state=result.state;showState();if(!state.targeting)await renderScene();message.textContent=result.messages?.join('\n')||result.message||' ';
 }catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

async function chooseLevelUpSpell(index){
 if(!id||busy||!state?.levelUpChoices?.length)return;setBusy(true);
 try{
  const result=await request(`${api}/${id}/spells/learn`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({index})});
  state=result.state;showState();await renderScene();message.textContent=result.messages?.join('\n')||' ';
 }catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

const directions=[[0,0],[0,-1],[1,-1],[1,0],[1,1],[0,1],[-1,1],[-1,0],[-1,-1]];
function aim(action){
 const [dx,dy]=directions[action];
 targetTile.x=Math.max(0,Math.min(state.width-1,targetTile.x+dx));
 targetTile.y=Math.max(0,Math.min(state.height-1,targetTile.y+dy));
 targetCursor.style.left=targetTile.x*32+'px';
 targetCursor.style.top=targetTile.y*32+'px';
 targetCursor.textContent=`Column ${targetTile.x}, row ${targetTile.y}`;
 targetCursor.scrollIntoView({block:'nearest',inline:'nearest'});
}

async function resolveTarget(tile){
 if(!id||busy||!state?.targeting)return;setBusy(true);
 try{
  const group=state.targeting==='clairvoyance'?'items':'spells';
  const options={method:'POST'};
  if(tile){options.headers={'Content-Type':'application/json'};options.body=JSON.stringify(tile);}
  const result=await request(`${api}/${id}/${group}/${tile?'target':'cancel'}`,options);
  state=result.state;showState();await renderScene();message.textContent=result.messages?.join('\n')||result.message||' ';
 }catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

async function advanceStory(){
 if(!id||busy||!state?.story)return;setBusy(true);
 try{state=await request(`${api}/${id}/story/advance`,{method:'POST'});showState();if(!state.deathReason)message.textContent=' ';}
 catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

form.addEventListener('submit',begin);
importButton.addEventListener('click',importCharacter);
loadButton.addEventListener('click',loadCharacter);
saveButton.addEventListener('click',saveCharacter);
getItemsButton.addEventListener('click',getItems);
takeFreeHandButton.addEventListener('click',takeToFreeHand);
cancelTargetButton.addEventListener('click',()=>resolveTarget());
const movementKeys={8:1,9:2,6:3,3:4,2:5,1:6,4:7,7:8,ArrowUp:1,PageUp:2,ArrowRight:3,PageDown:4,ArrowDown:5,End:6,ArrowLeft:7,Home:8,k:1,u:2,l:3,n:4,j:5,b:6,h:7,y:8};
const inventoryButton=document.getElementById('inventory');
const inventoryLists=['free-hand','bag','equipment','ground'].map(id=>document.getElementById(id));
function enableInspection(row,item){
 const details=state.itemDetails[item.handle];
 function inspect(event){
  event.preventDefault();
  if(inventoryButton.disabled||site.open)return;
  document.getElementById('site-title').textContent=item.name;
  site.querySelector('p').textContent=details.join('\n');
  site.showModal();
 }
 row.oncontextmenu=inspect;
 row.onkeydown=event=>{
  if(event.shiftKey&&event.key==='Enter'&&!event.repeat)inspect(event);
 };
}
function focusItem(row){
 row.tabIndex=-1;
 row.focus();
}
inventoryButton.onclick=()=>focusItem(inventoryLists[0].firstElementChild);
inventoryLists.forEach((list,index)=>list.addEventListener('keydown',event=>{
 if(event.altKey||event.ctrlKey||event.metaKey||inventoryButton.disabled)return;
 const row=event.target,key=event.key.toLowerCase();
 if(key==='escape'||key==='i'){
  if(row.tagName==='SELECT')return;
  event.preventDefault();
  canvas.focus();
  return;
 }
 if(row.parentElement!==list)return;
 const direction=movementKeys[event.key]||movementKeys[key];
 if(key==='tab'){
  const next=inventoryLists[index+(event.shiftKey?-1:1)];
  if(!next)return;
  event.preventDefault();
  focusItem(next.firstElementChild);
 }else if(direction){
  event.preventDefault();
  const next=[1,2,7,8].includes(direction)?row.previousElementSibling:row.nextElementSibling;
  if(next)focusItem(next);
 }else if(key==='enter'&&!event.shiftKey){
  event.preventDefault();
  if(!event.repeat)row.querySelector('button:enabled,select:enabled')?.focus();
 }
}));
const viewButton=document.getElementById('view');
const lookButton=document.getElementById('look'),site=document.getElementById('site');
const disarmButton=document.getElementById('disarm'),openDoor=document.getElementById('open-door'),closeDoor=document.getElementById('close-door');
let siteCommand=null;
function stopSiteCommand(){
 if(!siteCommand)return;
 if(siteCommand==='View')centerMap();
 siteCommand=null;targetTile=null;targetCursor.hidden=true;message.textContent=' ';
}
viewButton.onclick=()=>{
 setOverview(false);
 siteCommand='View';
 message.textContent='View. Scroll with movement keys. Press V, Enter or Escape to return.';
 canvas.focus({preventScroll:true});
};
lookButton.onclick=()=>chooseSite('Look');
disarmButton.onclick=()=>chooseSite('Disarm');
openDoor.onclick=()=>chooseSite('Open');
closeDoor.onclick=()=>chooseSite('Close');
function nearbyTrap(){
 // CASTLE2 0c79..0cd4 searches each terrain family clockwise from north.
 for(const terrain of [34,61,161]){
  for(let action=1;action<=8;action++){
   const [dx,dy]=directions[action],x=state.x+dx,y=state.y+dy;
   if(x<0||x>=state.width||y<0||y>=state.height)continue;
   const cell=mapCells[y*state.width+x];
   if(cell.terrain===terrain&&(cell.flags&0x12)===2)return action;
  }
 }
 return 0;
}
function chooseSite(command){
 setOverview(false);
 siteCommand=command;targetCursor.hidden=false;targetTile={x:state.x,y:state.y};
 message.textContent=command+'. Choose a tile or aim with arrows. Enter confirms and Escape cancels.';
 canvas.focus();aim(command==='Disarm'?nearbyTrap():0);
};
canvas.addEventListener('blur',stopSiteCommand);
async function useSite({x,y}){
 if(lookButton.disabled)return;
 if(siteCommand==='View')return stopSiteCommand();
 if(siteCommand==='Look')return inspectSite({x,y},false);
 const action={Open:11,Close:22,Disarm:53}[siteCommand]??24;
 stopSiteCommand();setBusy(true);
 try{
  const result=await request(`${api}/${id}/site?action=${action}&x=${x}&y=${y}`,{method:'POST'});
  state=result.state;showState();
  if(result.moved)await renderScene();
  message.textContent=result.message||' ';
 }catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}
function tileAt(event){
 const bounds=canvas.getBoundingClientRect();
 return {x:Math.floor((event.clientX-bounds.left)*canvas.width/bounds.width/32),
         y:Math.floor((event.clientY-bounds.top)*canvas.height/bounds.height/32)};
}
async function inspectSite({x,y},popup){
 if(lookButton.disabled)return;
 stopSiteCommand();setBusy(true);
 try{
  const lines=await request(`${api}/${id}/look?x=${x}&y=${y}`);
  const title=`Column ${x}, row ${y}`;
  if(popup){
   document.getElementById('site-title').textContent=title;
   site.querySelector('p').textContent=lines.length>10?lines.slice(0,10).join('\n')+' more ...':lines.join('\n');
   site.showModal();
  }else message.textContent=[title,...lines].join('\n');
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);}
}
canvas.addEventListener('contextmenu',event=>{
 if(lookButton.disabled)return;
 event.preventDefault();inspectSite(tileAt(event),true);
});
function directionTo({x,y}){
 return directions.findIndex(([dx,dy])=>dx===Math.sign(x-state.x)&&dy===Math.sign(y-state.y));
}
let drag=null;
canvas.addEventListener('pointerdown',event=>{
 if(event.button!==0||!event.isPrimary||lookButton.disabled||siteCommand)return;
 const tile=tileAt(event);
 if(directionTo(tile)!==0)return;
 drag=event.pointerId;
 canvas.setPointerCapture(drag);
});
canvas.addEventListener('lostpointercapture',()=>{drag=null;});
canvas.addEventListener('pointerup',event=>{
 if(event.pointerId!==drag)return;
 drag=null;
 const tile=tileAt(event);
 if(tile.x<0||tile.y<0||tile.x>=state.width||tile.y>=state.height)return;
 travel(tile);
});
async function travel(tile,runAction=0){
 const session=id,level=state.level;
 let stopped=false;
 const stop=event=>{if(!event.repeat)stopped=true;};
 document.addEventListener('keydown',stop,true);
 document.addEventListener('pointerdown',stop,true);
 try{
  while(!stopped&&!lookButton.disabled&&session===id&&state.level===level){
   const action=runAction||directionTo(tile);
   if(!action)break;
   const {x,y,health}=state;
   const [dx,dy]=directions[action];
   if(!await move(action,!!runAction)||state.health<health||state.x!==x+dx||state.y!==y+dy)break;
  }
 }finally{
  document.removeEventListener('keydown',stop,true);
  document.removeEventListener('pointerdown',stop,true);
 }
}
canvas.addEventListener('dblclick',event=>{
 if(lookButton.disabled||siteCommand||directionTo(tileAt(event))!==0)return;
 const terrain=mapCells[state.y*state.width+state.x].terrain;
 if(terrain===18||terrain===19)move(terrain===18?9:10);
});
canvas.addEventListener('click',event=>{
 const tile=tileAt(event);
 if(state?.targeting)resolveTarget(tile);
 else if(siteCommand)useSite(tile);
 else if(!lookButton.disabled&&Math.max(Math.abs(tile.x-state.x),Math.abs(tile.y-state.y))===1){
  const at=tile.y*state.width+tile.x;
  if(mapSymbols?.[at]==='☹')move(directionTo(tile));
  else if([16,17].includes(mapCells[at]?.terrain))useSite(tile);
 }
});
buttons.forEach(button=>button.addEventListener('click',()=>move(Number(button.dataset.action))));
document.getElementById('continue-story').addEventListener('click',advanceStory);
canvas.addEventListener('keydown',event=>{
 if(event.altKey||event.ctrlKey||event.metaKey)return;
 if(siteCommand&&(event.key==='Escape'||event.key==='Enter')){
  event.preventDefault();
  if(event.key==='Escape'||siteCommand==='View')stopSiteCommand();
  else if(!event.repeat)useSite(targetTile);
  return;
 }
 if(state?.targeting&&(event.key==='Escape'||event.key==='Enter')){
  event.preventDefault();
  if(!event.repeat)resolveTarget(event.key==='Enter'?targetTile:null);
  return;
 }
 const key=event.key.toLowerCase();
 if(key==='v'&&!state?.targeting){
  event.preventDefault();
  if(!event.repeat){
   if(siteCommand==='View')stopSiteCommand();
   else if(!siteCommand)viewButton.click();
  }
  return;
 }
 if(['x','o','c','d'].includes(key)){
  event.preventDefault();
  if(!event.repeat)({x:lookButton,o:openDoor,c:closeDoor,d:disarmButton})[key].click();
  return;
 }
 if(siteCommand&&['m','g','f'].includes(key))return;
 if(key==='m'){
  event.preventDefault();
  if(!event.repeat)mapButton.click();
  return;
 }
 if(key==='g'||key==='f'){
  event.preventDefault();
  if(!event.repeat)(key==='g'?getItemsButton:takeFreeHandButton).click();
  return;
 }
 if(key==='i'&&!siteCommand){
  event.preventDefault();
  if(!event.repeat)inventoryButton.click();
  return;
 }
 const actions={...movementKeys,r:event.shiftKey?80:59,s:42,'<':9,'>':10};
 const action=actions[event.key]||actions[key];if(!action)return;event.preventDefault();
 if(siteCommand||state?.targeting){
  if(!busy&&action<=8){
   if(siteCommand==='View'){
    const [dx,dy]=directions[action];
    viewport.scrollBy(dx*32,dy*32);
   }else aim(action);
  }
  return;
 }
 if(event.shiftKey&&action<=8){
  if(!event.repeat)travel(null,action);
  return;
 }
 if(event.repeat&&action>=9)return;
 move(action);
});
document.getElementById('new-character').addEventListener('click',()=>{
 if(busy)return;sessionStorage.removeItem('castle-episode-two-session');id=null;state=null;game.hidden=true;form.hidden=false;fields[0].focus();
 message.textContent='Enter four attributes to begin a fresh Episode II session.';
});

(async()=>{
 const saved=sessionStorage.getItem('castle-episode-two-session');if(!saved)return;
 message.textContent='Restoring your Episode II session…';setBusy(true);
 try{await attach(await request(`${api}/${saved}`));}
 catch(error){if(error.status===404){sessionStorage.removeItem('castle-episode-two-session');message.textContent='Create a character to explore the recovered Episode II areas.';}
  else message.textContent=error.message;}
 finally{setBusy(false);}
})();
