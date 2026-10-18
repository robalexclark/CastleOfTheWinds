'use strict';
const form=document.getElementById('creation'),game=document.getElementById('game'),canvas=document.getElementById('scene'),message=document.getElementById('message');
const directions=[...document.querySelectorAll('[data-action]')],fields=[...form.querySelectorAll('input[type=number]')];
let id=null,state=null,avatar=null,background=null,backgroundArea=null,moving=false,spellsReady=false,targetCell=null,phasePixels=null;
const projectileImages=new Map();
function budget(){const values=fields.map(field=>Number(field.value)),remaining=230-values.reduce((a,b)=>a+b,0),valid=values.every(value=>Number.isInteger(value)&&value>=20&&value<=72)&&remaining>=0&&remaining<=100;document.getElementById('remaining').textContent=`${remaining} points remaining${valid?'':' — check your allocation'}`;document.getElementById('begin').disabled=!valid||!spellsReady;return valid&&spellsReady;}
fields.forEach(field=>field.addEventListener('input',budget));budget();
async function request(url,options){const response=await fetch(url,options);let data;try{data=await response.json();}catch{throw Error(`Request failed (HTTP ${response.status}).`);}if(!response.ok){const error=Error(data.message||`Request failed (HTTP ${response.status}).`);error.status=response.status;throw error;}return data;}
async function imageAt(url){const image=new Image();image.src=url;await image.decode();return image;}
async function loadScene(area=0,session=id){
 if(background&&backgroundArea===area&&area!==2)return;
 if(area===2){background=null;backgroundArea=null;}
 const scene=await request(`/api/games/${session}/scene`),images=new Map();
 await Promise.all(scene.assets.map(async asset=>images.set(`${asset.kind}:${asset.resourceId}`,await imageAt(`/api/1/resource/${asset.resourceIndex}`))));
 const layer=document.createElement('canvas');layer.width=scene.scene.width*32;layer.height=scene.scene.height*32;
 const context=layer.getContext('2d');if(!context)throw Error('Canvas rendering is unavailable.');context.imageSmoothingEnabled=false;context.fillStyle='white';context.fillRect(0,0,layer.width,layer.height);
 const brushes=new Map(scene.brushes.map(brush=>[brush.id,brush.color||context.createPattern(images.get(`1:${brush.id}`),'repeat')]));
 for(const draw of scene.operations){if(draw.kind===1){const brush=brushes.get(draw.resourceId);if(!brush)throw Error(`Missing brush ${draw.resourceId}.`);context.fillStyle=brush;context.fillRect(draw.x,draw.y,draw.width,draw.height);}else{const image=images.get(`${draw.kind}:${draw.resourceId}`);if(!image)throw Error(`Missing original image ${draw.resourceId}.`);if(draw.mirrored){context.save();context.translate(draw.x+draw.width,draw.y);context.scale(-1,1);context.drawImage(image,0,0,draw.width,draw.height);context.restore();}else context.drawImage(image,draw.x,draw.y,draw.width,draw.height);}}
 background=layer;backgroundArea=area;canvas.width=layer.width;canvas.height=layer.height;
}
function draw(){if(!avatar||!state)return;if(state.casting?.phase==='target'&&targetCell?.id!==state.casting.id)targetCell={id:state.casting.id,x:state.casting.x,y:state.casting.y};if(!background||backgroundArea!==(state.area||0)){controls(false);document.getElementById('viewport').hidden=true;return;}const context=canvas.getContext('2d');context.imageSmoothingEnabled=false;context.drawImage(background,0,0);context.drawImage(avatar,state.x*32,state.y*32,32,32);if(state.casting?.phase==='animation'&&(state.casting.spellIndex===4||state.casting.spellIndex===3&&projectileImages.has(state.casting.projectile.resourceIndex)))paintSpellFrame(state.casting);if(state.casting?.phase==='target'&&targetCell){context.save();context.strokeStyle='black';context.lineWidth=1;context.strokeRect(targetCell.x*32+1,targetCell.y*32+1,30,30);context.restore();}document.getElementById('health').textContent=`Health ${state.health}/${state.maximumHealth}`;document.getElementById('mana').textContent=`Mana ${state.mana}/${state.maximumMana}`;document.getElementById('level').textContent=`Level ${state.level}`;const time=state.calendar;const pad=value=>String(value).padStart(2,'0');document.getElementById('time').textContent=`Time ${pad(time[1])}:${pad(time[2]*10+time[3])}:${pad(time[4]*5+time[5])}`;document.getElementById('position').textContent=`Column ${state.x}, row ${state.y}`;renderInventory();}
function controls(enabled){directions.forEach(button=>button.disabled=!enabled||!!state?.deathReason||!!state?.merchant||(!!state?.story||!!state?.spellChoice||!!state?.casting));document.getElementById('get-items').disabled=!enabled||!!state?.merchant||!!state?.deathReason||!!state?.story||!!state?.spellChoice||!!state?.casting;document.getElementById('get-items').hidden=state?.ground===undefined;document.getElementById('close-merchant').disabled=!enabled;document.getElementById('new-character').disabled=!enabled||(!!state?.story||!!state?.spellChoice||!!state?.casting);document.getElementById('close-story').disabled=!enabled;}
function focusGame(){if(state?.casting?.phase==='confirmation')document.getElementById('cast-yes').focus();else if(state?.casting?.phase==='animation')document.getElementById('resume-cast').focus();else if(state?.casting?.phase==='target')canvas.focus();else if(state?.deathReason)document.getElementById('new-character').focus();else if(state?.spellChoice)document.getElementById('level-spell').focus();else if(state?.story)document.getElementById('close-story').focus();else if(state?.merchant)document.getElementById('close-merchant').focus();else canvas.focus();}
function renderInventory(){
 const targeting=state.casting?.phase==='target';canvas.style.cursor=targeting?'crosshair':'';document.getElementById('target-controls').hidden=!targeting;document.getElementById('cancel-target').disabled=moving;
 if(targeting&&targetCell?.id!==state.casting.id)targetCell={id:state.casting.id,x:state.casting.x,y:state.casting.y};
 if(!targeting)targetCell=null;
 const ground=document.getElementById('ground-list');ground.replaceChildren();document.getElementById('ground').hidden=!state.ground?.length;for(const item of state.ground||[]){const entry=document.createElement('li');entry.textContent=item.name;ground.append(entry);}
 document.getElementById('funds').textContent=`Carried ${state.wallet.toLocaleString()} · Reserve ${state.bank.toLocaleString()}`;
 game.inert=(!!state.story||!!state.spellChoice||state.casting?.phase==='confirmation');
 const confirmation=state.casting?.phase==='confirmation';document.getElementById('cast-confirmation').hidden=!confirmation;if(confirmation){document.getElementById('cast-confirmation-title').textContent=state.casting.title;document.getElementById('cast-confirmation-text').textContent=state.casting.text;}document.getElementById('cast-yes').disabled=moving;document.getElementById('cast-no').disabled=moving;document.getElementById('resume-cast').hidden=state.casting?.phase!=='animation';document.getElementById('resume-cast').disabled=moving;document.getElementById('story').hidden=!state.story;if(state.story)document.getElementById('story-text').textContent=state.story.text;
 const spellDialog=document.getElementById('spell-choice'),spellSelect=document.getElementById('level-spell'),previous=spellSelect.value;
 spellDialog.hidden=!state.spellChoice;spellDialog.setAttribute('aria-busy',String(moving));spellSelect.replaceChildren();
 if(state.spellChoice){for(const choice of state.spellChoice.choices){const option=document.createElement('option');option.value=String(choice.index);option.textContent=choice.name;spellSelect.append(option);}spellSelect.value=state.spellChoice.choices.some(choice=>String(choice.index)===previous)?previous:String(state.spellChoice.choices[0]?.index??'');}
 spellSelect.disabled=moving;document.getElementById('learn-spell').disabled=moving||!state.spellChoice?.choices.length;
 const merchant=document.getElementById('merchant');merchant.hidden=!state.merchant;
 document.getElementById('viewport').hidden=!!state.merchant||(!!state.story||!!state.spellChoice);document.getElementById('movement-controls').hidden=!!state.merchant||(!!state.story||!!state.spellChoice);
 const stock=document.getElementById('stock');stock.replaceChildren();
 if(state.merchant){
  document.getElementById('merchant-name').textContent=state.merchant.name;
  for(const item of state.merchant.stock){const row=document.createElement('tr'),name=document.createElement('td'),price=document.createElement('td'),action=document.createElement('td'),button=document.createElement('button');
   name.textContent=item.name;price.textContent=item.price.toLocaleString();button.type='button';button.textContent='Buy';button.setAttribute('aria-label',`Buy ${item.name} for ${item.price}`);button.disabled=moving||!!state.deathReason||state.wallet+state.bank<item.price;button.addEventListener('click',()=>trade('buy',{handle:item.handle}));action.append(button);row.append(name,price,action);stock.append(row);}
 }
 const spells=document.getElementById('spells');spells.replaceChildren();
 for(const spell of state.spells||[]){const entry=document.createElement('p');entry.textContent=`${spell.name} (${spell.manaCost} mana) `;if(spell.canCast){const button=document.createElement('button');button.type='button';button.textContent='Cast';button.setAttribute('aria-label',`Cast ${spell.name}`);button.disabled=moving||!!state.casting||!!state.deathReason||!!state.merchant||!!state.story||!!state.spellChoice;button.addEventListener('click',()=>castSpell(spell.index));entry.append(button);}spells.append(entry);}
 const bag=document.getElementById('bag-list');bag.replaceChildren();
 for(const item of state.bag){const entry=document.createElement('li');entry.textContent=item.name;if(item.canEquip){const equip=document.createElement('button');equip.type='button';equip.textContent='Equip';equip.disabled=moving||!!state.casting||!!state.deathReason||(!!state.story||!!state.spellChoice);equip.addEventListener('click',()=>trade('equip',{handle:item.handle},'equipment'));entry.append(equip);}if(state.merchant&&item.canSell){const button=document.createElement('button');button.type='button';button.textContent=`Sell for ${item.price.toLocaleString()}`;button.setAttribute('aria-label',`Sell ${item.name} for ${item.price}`);button.disabled=moving||!!state.casting||!!state.deathReason||(!!state.story||!!state.spellChoice);button.addEventListener('click',()=>trade('sell',{handle:item.handle}));entry.append(button);}bag.append(entry);}
 const equipment=document.getElementById('equipment-list');equipment.replaceChildren();for(const slot of state.equipment||[]){const entry=document.createElement('li');entry.textContent=`${slot.label}: ${slot.name}`;if(slot.handle){const button=document.createElement('button');button.type='button';button.textContent='Remove';button.setAttribute('aria-label',`Remove ${slot.name}`);button.disabled=moving||!!state.casting||!!state.deathReason||(!!state.story||!!state.spellChoice)||!slot.canRemove;button.addEventListener('click',()=>trade('unequip',{slot:slot.slot},'equipment'));entry.append(button);}equipment.append(entry);}
 if(!state.bag.length){const entry=document.createElement('li');entry.textContent='Your bag is empty.';bag.append(entry);}
 controls(!moving);
}
async function trade(action,body,area='merchant'){
 if(moving||!id||state?.casting||state?.deathReason||(state?.spellChoice&&area!=='spells')||(state?.story&&area!=='story'))return;moving=true;draw();
 try{state=await request(`/api/games/${id}/${area}/${action}`,{method:'POST',headers:{'Content-Type':'application/json'},...(body?{body:JSON.stringify(body)}:{})});if(state.area===2)await loadScene(2);message.textContent=state.deathReason||state.message||' ';}
 catch(error){message.textContent=backgroundArea!==(state.area||0)?`${error.message} Reload to retry loading this area.`:error.message;}
 finally{moving=false;draw();focusGame();}
}

function paintSpellFrame(frame){
 const context=canvas.getContext('2d');if(!context)throw Error('Canvas rendering is unavailable.');
 if(frame.spellIndex===3){const sprite=frame.projectile,image=projectileImages.get(sprite.resourceIndex);if(!image)throw Error('Projectile image is unavailable.');context.drawImage(background,0,0);context.drawImage(avatar,state.x*32,state.y*32,32,32);context.drawImage(image,sprite.x,sprite.y,32,32);return;}
 if(frame.spellIndex===4){
  const key=`${frame.id}:${frame.appearing}`;
  if(phasePixels?.key!==key||phasePixels.sequence!==frame.sequence-1){
   const layer=document.createElement('canvas');layer.width=layer.height=32;const source=layer.getContext('2d');if(!source)throw Error('Canvas rendering is unavailable.');source.imageSmoothingEnabled=false;source.drawImage(background,frame.x*32,frame.y*32,32,32,0,0,32,32);if(frame.appearing)source.drawImage(avatar,0,0,32,32);
   context.drawImage(background,0,0);if(!frame.appearing)context.drawImage(avatar,frame.x*32,frame.y*32,32,32);
   phasePixels={key,sequence:frame.sequence-1,layer};
   let pixel=0;for(let i=0;i<(frame.sequence%16)*64;i++,pixel=(pixel+229)&1023){const x=pixel%32,y=Math.floor(pixel/32);context.drawImage(layer,x,y,1,1,frame.x*32+x,frame.y*32+y,1,1);}
  }
  for(const point of frame.points)context.drawImage(phasePixels.layer,point.x-frame.x*32,point.y-frame.y*32,1,1,point.x,point.y,1,1);
  phasePixels.sequence=frame.sequence;return;
 }
 context.save();try{if(frame.spellIndex===1){context.globalCompositeOperation='difference';context.strokeStyle='white';context.lineWidth=1;for(const arc of frame.arcs||[]){context.beginPath();context.arc(arc.x,arc.y,arc.radius,0,Math.PI*2);context.stroke();}}else{context.beginPath();context.ellipse(frame.x*32+16,frame.y*32+16,16,16,0,0,Math.PI*2);context.clip();if(frame.spellIndex===5)context.globalCompositeOperation='difference';for(const point of frame.points){context.fillStyle=point.color;context.fillRect(point.x,point.y,1,1);}}}finally{context.restore();}
}
async function resumeCasting(){
 if(!id||moving||state?.casting?.phase!=='animation')return;moving=true;renderInventory();
 try{if(!background&&!(state.casting.spellIndex===4&&state.casting.appearing))await loadScene(state.area||0);while(state.casting?.phase==='animation'){const frame=state.casting;if(frame.spellIndex===3&&!projectileImages.has(frame.projectile.resourceIndex))projectileImages.set(frame.projectile.resourceIndex,await imageAt(`/api/1/resource/${frame.projectile.resourceIndex}`));if(frame.spellIndex===4&&frame.appearing&&phasePixels?.key!==`${frame.id}:true`){background=null;backgroundArea=null;await loadScene(state.area||0);const viewport=document.getElementById('viewport');viewport.scrollTop=Math.max(0,frame.y*32-viewport.clientHeight/2);viewport.scrollLeft=Math.max(0,frame.x*32-viewport.clientWidth/2);}paintSpellFrame(frame);await new Promise(resolve=>requestAnimationFrame(resolve));state=await request(`/api/games/${id}/spells/frame`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({castId:frame.id,sequence:frame.sequence})});}await loadScene(state.area||0);message.textContent=state.deathReason||state.message||' ';}
 catch(error){message.textContent=`${error.message} Resume casting or reload to recover the pending cast.`;}
 finally{moving=false;phasePixels=null;draw();focusGame();}
}
async function castSpell(index){
 if(!id||moving||state?.casting||state?.deathReason||state?.merchant||state?.story||state?.spellChoice)return;const previousClock=state.clock;moving=true;draw();
 try{state=await request(`/api/games/${id}/spells/cast`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({index})});if(state.area===2&&state.clock!==previousClock)await loadScene(2);message.textContent=state.deathReason||state.message||' ';}
 catch(error){message.textContent=`${error.message} Reload to recover a pending cast.`;}
 finally{moving=false;draw();focusGame();}
 if(state?.casting?.phase==='animation')return resumeCasting();
}
async function confirmCast(proceed){
 if(!id||moving||state?.casting?.phase!=='confirmation')return;const previousClock=state.clock;moving=true;renderInventory();
 try{state=await request(`/api/games/${id}/spells/confirm`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({castId:state.casting.id,proceed})});if(state.area===2&&state.clock!==previousClock)await loadScene(2);message.textContent=state.deathReason||state.message||' ';}
 catch(error){message.textContent=`${error.message} Reload to recover the pending cast.`;}
 finally{moving=false;draw();focusGame();}
 if(state?.casting?.phase==='animation')return resumeCasting();
}
document.getElementById('resume-cast').addEventListener('click',resumeCasting);
document.getElementById('cast-yes').addEventListener('click',()=>confirmCast(true));
document.getElementById('cast-no').addEventListener('click',()=>confirmCast(false));
document.getElementById('cast-confirmation').addEventListener('keydown',event=>{if(event.key==='Escape')event.preventDefault();if(event.key==='Tab'){const yes=document.getElementById('cast-yes'),no=document.getElementById('cast-no');if(event.shiftKey&&event.target===yes){event.preventDefault();no.focus();}else if(!event.shiftKey&&event.target===no){event.preventDefault();yes.focus();}}});

async function targetSpell(x,y){
 if(!id||moving||state?.casting?.phase!=='target')return;moving=true;renderInventory();
 try{state=await request(`/api/games/${id}/spells/target`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({castId:state.casting.id,x,y})});background=null;backgroundArea=null;await loadScene(state.area||0);message.textContent=state.deathReason||state.message||' ';}
 catch(error){message.textContent=`${error.message} Choose a target again or reload to recover.`;}
 finally{moving=false;draw();focusGame();}
 if(state?.casting?.phase==='animation')return resumeCasting();
}
async function cancelTarget(){
 if(!id||moving||state?.casting?.phase!=='target')return;moving=true;renderInventory();
 try{state=await request(`/api/games/${id}/spells/cancel`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({castId:state.casting.id})});message.textContent=state.deathReason||state.message||' ';}
 catch(error){message.textContent=`${error.message} Reload to recover the pending target.`;}
 finally{moving=false;draw();focusGame();}
}
document.getElementById('cancel-target').addEventListener('click',cancelTarget);
canvas.addEventListener('click',event=>{if(state?.casting?.phase!=='target'||moving)return;const bounds=canvas.getBoundingClientRect();const x=Math.floor((event.clientX-bounds.left)*canvas.width/bounds.width/32),y=Math.floor((event.clientY-bounds.top)*canvas.height/bounds.height/32);return targetSpell(x,y);});
function getItems(){if(!state?.ground||state.merchant)return;return trade('get',undefined,'items');}
document.getElementById('get-items').addEventListener('click',getItems);
function learnSpell(){const index=Number(document.getElementById('level-spell').value);if(!state?.spellChoice?.choices.some(choice=>choice.index===index))return;return trade('learn',{index},'spells');}
document.getElementById('learn-spell').addEventListener('click',learnSpell);
document.getElementById('spell-choice').addEventListener('keydown',event=>{if(event.key==='Enter'&&event.target===document.getElementById('level-spell')){event.preventDefault();return learnSpell();}if(event.key==='Escape')event.preventDefault();if(event.key==='Tab'){const select=document.getElementById('level-spell'),button=document.getElementById('learn-spell');if(event.shiftKey&&event.target===select){event.preventDefault();button.focus();}else if(!event.shiftKey&&event.target===button){event.preventDefault();select.focus();}}});
document.getElementById('close-story').addEventListener('click',()=>trade('close',undefined,'story'));
document.getElementById('close-merchant').addEventListener('click',()=>trade('close'));
async function attach(data){await loadScene(data.state.area||0,data.id);avatar=await imageAt(`/api/1/resource/${data.avatarResourceIndex}`);id=data.id;state=data.state;sessionStorage.setItem('castle-opening-session',id);form.hidden=true;game.hidden=false;draw();controls(true);const viewport=document.getElementById('viewport');viewport.scrollTop=Math.max(0,state.y*32-viewport.clientHeight/2);viewport.scrollLeft=Math.max(0,state.x*32-viewport.clientWidth/2);message.textContent=state.deathReason|| (state.spellChoice?'Choose a spell to learn.':state.merchant?'Choose an item or leave the shop.':'Explore with the arrow keys or movement buttons.');focusGame();if(state.casting?.phase==='animation')await resumeCasting();}
form.addEventListener('submit',async event=>{event.preventDefault();if(!budget())return;document.getElementById('begin').disabled=true;message.textContent='Creating your character…';try{const data=await request('/api/games',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({attributes:fields.map(field=>Number(field.value)),female:document.getElementById('appearance').value==='female',startingSpell:Number(document.getElementById('starting-spell').value)})});await attach(data);}catch(error){message.textContent=error.message;}finally{budget();}});
async function move(action){if(!id||moving||game.hidden||state?.deathReason||state?.merchant||state?.story||state?.spellChoice||state?.casting)return;moving=true;controls(false);try{state=await request(`/api/games/${id}/move`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({action})});await loadScene(state.area||0);draw();const viewport=document.getElementById('viewport');viewport.scrollTop=Math.max(0,state.y*32-viewport.clientHeight/2);viewport.scrollLeft=Math.max(0,state.x*32-viewport.clientWidth/2);message.textContent=state.deathReason||state.message||' ';focusGame();}catch(error){message.textContent=backgroundArea!==(state.area||0)?`${error.message} Reload to retry loading this area.`:error.message;}finally{moving=false;draw();focusGame();}}
directions.forEach(button=>button.addEventListener('click',()=>{move(Number(button.dataset.action));canvas.focus();}));
canvas.addEventListener('keydown',event=>{if(event.ctrlKey||event.altKey||event.metaKey)return;if(state?.casting?.phase==='target'){event.preventDefault();if(moving)return;if(event.key==='Escape')return cancelTarget();if(event.key==='Enter')return targetSpell(targetCell.x,targetCell.y);const offsets={ArrowUp:[0,-1],ArrowDown:[0,1],ArrowLeft:[-1,0],ArrowRight:[1,0],PageUp:[1,-1],PageDown:[1,1],Home:[-1,-1],End:[-1,1],k:[0,-1],u:[1,-1],l:[1,0],n:[1,1],j:[0,1],b:[-1,1],h:[-1,0],y:[-1,-1]};if(event.key==='.'){targetCell.x=state.x;targetCell.y=state.y;draw();return;}const offset=offsets[event.key];if(offset){targetCell.x=Math.max(0,Math.min(canvas.width/32-1,targetCell.x+offset[0]));targetCell.y=Math.max(0,Math.min(canvas.height/32-1,targetCell.y+offset[1]));draw();}return;}if(event.key.toLowerCase()==='g'){event.preventDefault();return getItems();}const actions={ArrowUp:1,PageUp:2,ArrowRight:3,PageDown:4,ArrowDown:5,End:6,ArrowLeft:7,Home:8,k:1,u:2,l:3,n:4,j:5,b:6,h:7,y:8,'<':9,'>':10};const action=actions[event.key]||actions[event.key.toLowerCase()];if(!action)return;event.preventDefault();if(event.shiftKey){message.textContent='Running is not available in this build.';return;}move(action);});
document.getElementById('new-character').addEventListener('click',()=>{if(state?.story||state?.spellChoice||state?.casting)return;game.hidden=true;form.hidden=false;fields[0].focus();message.textContent='Adjust your character, then choose Begin.';});
(async()=>{const saved=sessionStorage.getItem('castle-opening-session');if(!saved)return;message.textContent='Restoring your opening-area session…';try{await attach(await request(`/api/games/${saved}`));}catch(error){if(error.status===404){sessionStorage.removeItem('castle-opening-session');message.textContent='Create a character to explore the opening area.';}else message.textContent=`${error.message} Reload to retry restoring your session.`;}})();

(async()=>{try{const choices=await request('/api/1/starting-spells'),select=document.getElementById('starting-spell');select.replaceChildren();for(const choice of choices){const option=document.createElement('option');option.value=String(choice.index);option.textContent=choice.name;select.append(option);}select.value='0';spellsReady=true;budget();}catch(error){message.textContent=error.message;}})();
