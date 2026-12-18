'use strict';
const api='/api/2/games',form=document.getElementById('creation'),game=document.getElementById('game');
const canvas=document.getElementById('scene'),viewport=document.getElementById('viewport'),message=document.getElementById('message');
const cancelTargetButton=document.getElementById('cancel-target');
const overdrawDialog=document.getElementById('overdraw-confirmation');
const fields=[...form.querySelectorAll('input[type=number]')],importFile=document.getElementById('import-save'),importButton=document.getElementById('import-character'),loadFile=document.getElementById('load-save'),loadButton=document.getElementById('load-character'),saveButton=document.getElementById('save-character'),getItemsButton=document.getElementById('get-items'),takeFreeHandButton=document.getElementById('take-free-hand'),buttons=[...document.querySelectorAll('[data-action]')],images=new Map();
let id=null,state=null,busy=false;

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
 canvas.width=layer.width;canvas.height=layer.height;const output=canvas.getContext('2d');
 if(!output)throw Error('Canvas rendering is unavailable.');output.imageSmoothingEnabled=false;output.drawImage(layer,0,0);
 viewport.hidden=false;
}

function showState(){
 document.getElementById('health').textContent=`Health ${state.health}/${state.maximumHealth}`;
 document.getElementById('mana').textContent=`Mana ${state.mana}/${state.maximumMana}`;
 document.getElementById('level').textContent=`Level ${state.level}`;
 document.getElementById('progress').textContent=`Character level ${state.characterLevel} · ${state.experience} XP`;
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
  price.textContent=item.price.toLocaleString();row.append(item.name+' ',price,buy);return row;
 }));
 canvas.style.cursor=state.targeting?'crosshair':'';
 canvas.setAttribute('aria-label',state.targeting==='light'?'Choose a map tile for the Light spell.':state.targeting==='magic-arrow'?'Choose a Magic Arrow target.':state.targeting==='cold-ball'?'Choose the captured Huge Ogre target for Cold Ball.':state.targeting==='sleep-monster'?'Choose the captured Huge Ogre target for Sleep Monster.':state.targeting==='slow-monster'?'Choose the captured Huge Ogre target for Slow Monster.':state.targeting==='haste-monster'?'Choose the captured Huge Ogre target for Haste Monster.':state.targeting==='teleport-away'?'Choose the captured Huge Ogre target for Teleport Away.':state.targeting==='clone-monster'?'Choose the captured Huge Ogre target for Clone Monster.':state.targeting==='fireball'?'Choose the captured Huge Ogre target for Fireball.':state.targeting==='ball-lightning'?'Choose the captured Huge Ogre target for Ball Lightning.':state.targeting==='cold-bolt'?'Choose a Cold Bolt target; only the captured Huge Ogre route is connected.':state.targeting==='fire-bolt'?'Choose a Fire Bolt target; only the captured Huge Ogre route is connected.':state.targeting==='lightning-bolt'?'Choose a Lightning Bolt target; only the captured Huge Ogre route is connected.':state.targeting==='clairvoyance-spell'?'Choose a map tile for the Clairvoyance spell.':state.targeting?'Choose a map tile for the pending Clairvoyance effect.':'Episode II map. Arrow keys move, S searches, less than climbs up and greater than climbs down.');
 cancelTargetButton.hidden=!state.targeting;
 for(const [id,items] of [['bag',state.bag],['ground',state.ground],['free-hand',state.freeHand?[state.freeHand]:[]]]){
  const list=document.getElementById(id);list.replaceChildren();
  if(!items.length){const empty=document.createElement('li');empty.textContent='Empty';list.append(empty);continue;}
  for(const item of items){const entry=document.createElement('li');entry.append(document.createTextNode(item.name));
   if(item.canSell)appendSale(entry,item);
   if(id==='bag'&&item.canUse){const use=document.createElement('button');use.type='button';use.className='use-item';use.textContent='Use';use.setAttribute('aria-label',`Use ${item.name}`);use.addEventListener('click',()=>useItem(item.handle));entry.append(' ',use);}
   if((id==='bag'||id==='free-hand')&&item.canEquip){for(const slot of item.equipmentSlots||[]){const equip=document.createElement('button');equip.type='button';equip.className='equipment-action';equip.textContent=(item.equipmentSlots.length>1)?`Equip ${state.equipment.find(gear=>gear.slot===slot)?.label||''}`:'Equip';equip.setAttribute('aria-label',`Equip ${item.name}${item.equipmentSlots.length>1?` in ${state.equipment.find(gear=>gear.slot===slot)?.label||'selected slot'}`:''}`);equip.addEventListener('click',()=>changeEquipment('equip',item.handle,slot));entry.append(' ',equip);}}
   list.append(entry);}
 }
 const equipment=document.getElementById('equipment');equipment.replaceChildren();
 for(const gear of state.equipment||[]){const entry=document.createElement('li');entry.append(document.createTextNode(`${gear.label}: ${gear.name}`));
  if(gear.canSell)appendSale(entry,gear);
  if(gear.canRemove){const remove=document.createElement('button');remove.type='button';remove.className='equipment-action';remove.textContent='Unequip';remove.setAttribute('aria-label',`Unequip ${gear.name}`);remove.addEventListener('click',()=>changeEquipment('unequip',gear.slot));entry.append(' ',remove);}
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

function setBusy(value){
 busy=value;const choosingLevelUp=!!state?.levelUpChoices?.length;fields.forEach(field=>field.disabled=value||choosingLevelUp);document.getElementById('begin').disabled=value||choosingLevelUp;
 importFile.disabled=value||choosingLevelUp;importButton.disabled=value||choosingLevelUp;loadFile.disabled=value||choosingLevelUp;loadButton.disabled=value||choosingLevelUp;
 saveButton.disabled=value||choosingLevelUp||!id||!!state?.story||!!state?.deathReason||!!state?.targeting;
 cancelTargetButton.disabled=value||choosingLevelUp||!state?.targeting;
 getItemsButton.disabled=value||choosingLevelUp||!id||!!state?.story||!!state?.deathReason||!!state?.targeting;
 takeFreeHandButton.disabled=value||choosingLevelUp||!id||!!state?.story||!!state?.deathReason||!!state?.targeting;
 document.querySelectorAll('.use-item,.market-buy,.market-sell').forEach(button=>button.disabled=value||choosingLevelUp||!!state?.story||!!state?.deathReason||!!state?.targeting);
 document.querySelectorAll('.equipment-action').forEach(button=>button.disabled=value||choosingLevelUp||!!state?.story||!!state?.deathReason||!!state?.targeting);
 document.querySelectorAll('.cast-spell').forEach(button=>button.disabled=value||choosingLevelUp||!!state?.story||!!state?.deathReason||!!state?.targeting);
 document.querySelectorAll('.level-up-choice').forEach(button=>button.disabled=value);
 buttons.forEach(button=>button.disabled=value||choosingLevelUp||!!state?.story||!!state?.deathReason||!!state?.targeting);document.getElementById('new-character').disabled=value||choosingLevelUp||!!state?.story||!!state?.targeting;
 document.getElementById('continue-story').disabled=value||choosingLevelUp;
}

async function attach(data){
 id=data.id;state=data.state;sessionStorage.setItem('castle-episode-two-session',id);
 form.hidden=true;game.hidden=false;showState();await renderScene();
 viewport.scrollTop=Math.max(0,state.y*32-viewport.clientHeight/2);
 viewport.scrollLeft=Math.max(0,state.x*32-viewport.clientWidth/2);canvas.focus();
 message.textContent=state.deathReason||(state.levelUpChoices?.length?'Choose a spell to continue the level-up.':state.targeting?state.targeting==='light'?'Light is ready. Click a map tile to illuminate it.':state.targeting==='magic-arrow'?'Magic Arrow is ready. Click a map tile to choose a target.':state.targeting==='cold-ball'?'Cold Ball is ready. Click a map tile to choose a target.':state.targeting==='sleep-monster'?'Sleep Monster is ready for the captured level-two Huge Ogre route.':state.targeting==='slow-monster'?'Slow Monster is ready for the captured level-two Huge Ogre route.':state.targeting==='haste-monster'?'Haste Monster is ready for the captured level-two Huge Ogre route.':state.targeting==='teleport-away'?'Teleport Away is ready for the captured level-two Huge Ogre route.':state.targeting==='clone-monster'?'Clone Monster is ready for the captured level-two Huge Ogre route.':state.targeting==='fireball'?'Fireball is ready for the captured level-two Huge Ogre route.':state.targeting==='ball-lightning'?'Ball Lightning is ready for the captured level-two Huge Ogre route.':state.targeting==='cold-bolt'?'Cold Bolt is ready for the captured adjacent Huge Ogre route.':state.targeting==='fire-bolt'?'Fire Bolt is ready for the captured adjacent Huge Ogre route.':state.targeting==='lightning-bolt'?'Lightning Bolt is ready for the captured adjacent Huge Ogre route.':state.targeting==='clairvoyance-spell'?'Clairvoyance is ready. Click a map tile to reveal it.':'Command Pending: Magic Spell... Click a map tile to complete the target.':'Explore the recovered Episode II areas with the arrow keys or movement buttons.');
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

async function move(action){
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
  while(true){
   const result=await request(`${api}/${id}/move`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({action})});
   state=result.state;
   if(result.message)messages.push(result.message);
   if(state.deathReason)messages.push(state.deathReason);
   if(!result.restPending||stop){
    if(result.restPending)messages.push('Rest stopped.');
    if(!result.moved&&!messages.length)messages.push(resting?'Already at full capacity.':'Movement blocked.');
    break;
   }
   message.textContent=`Resting. Health ${state.health}/${state.maximumHealth}, mana ${state.mana}/${state.maximumMana}. Press a key or click to stop.`;
  }
  showState();await renderScene();
  viewport.scrollTop=Math.max(0,state.y*32-viewport.clientHeight/2);
  viewport.scrollLeft=Math.max(0,state.x*32-viewport.clientWidth/2);
  message.textContent=messages.join('\n')||' ';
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
 else if(state?.deathReason)document.getElementById('new-character').focus();
 else canvas.focus();
}

async function getItems(){
 if(!id||busy||game.hidden||state?.deathReason||state?.targeting)return;setBusy(true);
 try{
  const result=await request(`${api}/${id}/items/get`,{method:'POST'});state=result.state;showState();await renderScene();
  message.textContent=result.messages.join('\n')||' ';
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);if(state?.story)document.getElementById('continue-story').focus();else canvas.focus();}
}

async function takeToFreeHand(){
 if(!id||busy||game.hidden||state?.deathReason||state?.targeting)return;setBusy(true);
 try{const result=await request(`${api}/${id}/items/take-to-free-hand`,{method:'POST'});state=result.state;showState();await renderScene();message.textContent=result.messages.join('\n')||' ';}
 catch(error){message.textContent=error.message;}
 finally{setBusy(false);if(state?.story)document.getElementById('continue-story').focus();else canvas.focus();}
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

async function useItem(handle){
 if(!id||busy||game.hidden||state?.deathReason||state?.targeting)return;setBusy(true);
 try{
  const result=await request(`${api}/${id}/items/use`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({handle})});
  state=result.state;showState();await renderScene();message.textContent=result.messages?.join('\n')||result.message||' ';
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);canvas.focus();}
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
 finally{setBusy(false);canvas.focus();}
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
  state=result.state;showState();message.textContent=result.messages?.join('\n')||result.message||' ';
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);canvas.focus();}
}

async function chooseLevelUpSpell(index){
 if(!id||busy||!state?.levelUpChoices?.length)return;setBusy(true);
 try{
  const result=await request(`${api}/${id}/spells/learn`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({index})});
  state=result.state;showState();await renderScene();message.textContent=result.messages?.join('\n')||' ';
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);if(state?.deathReason)document.getElementById('new-character').focus();else canvas.focus();}
}

async function targetItem(x,y){
 if(!id||busy||!state?.targeting)return;setBusy(true);
 try{
  const path=state.targeting==='light'||state.targeting==='magic-arrow'||state.targeting==='cold-bolt'||state.targeting==='cold-ball'||state.targeting==='sleep-monster'||state.targeting==='slow-monster'||state.targeting==='fireball'||state.targeting==='ball-lightning'||state.targeting==='fire-bolt'||state.targeting==='lightning-bolt'||state.targeting==='clairvoyance-spell'?'spells/target':'items/target';
  const result=await request(`${api}/${id}/${path}`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({x,y})});
  state=result.state;showState();await renderScene();message.textContent=result.messages?.join('\n')||result.message||' ';
  if(state.deathReason)message.textContent+="\n"+state.deathReason;
 }catch(error){message.textContent=error.message;}
 finally{finishTurn();}
}

async function cancelTarget(){
 if(!id||busy||!state?.targeting)return;setBusy(true);
 try{
  const path=state.targeting==='light'||state.targeting==='magic-arrow'||state.targeting==='cold-bolt'||state.targeting==='cold-ball'||state.targeting==='sleep-monster'||state.targeting==='slow-monster'||state.targeting==='fireball'||state.targeting==='ball-lightning'||state.targeting==='fire-bolt'||state.targeting==='lightning-bolt'||state.targeting==='clairvoyance-spell'?'spells/cancel':'items/cancel';
  const result=await request(`${api}/${id}/${path}`,{method:'POST'});
  state=result.state;showState();await renderScene();message.textContent=result.messages?.join('\n')||result.message||' ';
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);canvas.focus();}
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
cancelTargetButton.addEventListener('click',cancelTarget);
canvas.addEventListener('click',event=>{
 if(!state?.targeting)return;
 const bounds=canvas.getBoundingClientRect(),x=Math.floor((event.clientX-bounds.left)*canvas.width/bounds.width/32),y=Math.floor((event.clientY-bounds.top)*canvas.height/bounds.height/32);
 targetItem(x,y);
});
buttons.forEach(button=>button.addEventListener('click',()=>move(Number(button.dataset.action))));
document.getElementById('continue-story').addEventListener('click',advanceStory);
canvas.addEventListener('keydown',event=>{
 if(event.altKey||event.ctrlKey||event.metaKey)return;
 const actions={r:event.shiftKey?80:59,s:42,'<':9,'>':10,ArrowUp:1,PageUp:2,ArrowRight:3,PageDown:4,ArrowDown:5,End:6,ArrowLeft:7,Home:8,k:1,u:2,l:3,n:4,j:5,b:6,h:7,y:8};
 const action=actions[event.key]||actions[event.key.toLowerCase()];if(!action)return;event.preventDefault();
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
