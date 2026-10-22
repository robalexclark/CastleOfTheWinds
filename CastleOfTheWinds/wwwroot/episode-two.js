'use strict';
const api='/api/2/games',form=document.getElementById('creation'),game=document.getElementById('game');
const canvas=document.getElementById('scene'),viewport=document.getElementById('viewport'),message=document.getElementById('message');
const fields=[...form.querySelectorAll('input[type=number]')],importFile=document.getElementById('import-save'),importButton=document.getElementById('import-character'),buttons=[...document.querySelectorAll('[data-action]')],images=new Map();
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
 document.getElementById('clock').textContent=`Clock ${state.clock}`;
 document.getElementById('position').textContent=`Column ${state.x}, row ${state.y}`;
 const story=document.getElementById('story');story.hidden=!state.story;
 if(state.story){document.getElementById('story-title').textContent='Story';document.getElementById('story-text').textContent=state.story.text;document.getElementById('continue-story').textContent=state.story.hasNext?'Next page':'Done';}
}

function setBusy(value){
 busy=value;fields.forEach(field=>field.disabled=value);document.getElementById('begin').disabled=value;
 importFile.disabled=value;importButton.disabled=value;
 buttons.forEach(button=>button.disabled=value||!!state?.story||!!state?.deathReason);document.getElementById('new-character').disabled=value||!!state?.story;
 document.getElementById('continue-story').disabled=value;
}

async function attach(data){
 id=data.id;state=data.state;sessionStorage.setItem('castle-episode-two-session',id);
 form.hidden=true;game.hidden=false;showState();await renderScene();
 viewport.scrollTop=Math.max(0,state.y*32-viewport.clientHeight/2);
 viewport.scrollLeft=Math.max(0,state.x*32-viewport.clientWidth/2);canvas.focus();
 message.textContent=state.deathReason||'Explore the recovered Episode II areas with the arrow keys or movement buttons.';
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

async function move(action){
 if(!id||busy||game.hidden||state?.deathReason)return;setBusy(true);
 try{
  const result=await request(`${api}/${id}/move`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({action})});
  state=result.state;showState();await renderScene();
  viewport.scrollTop=Math.max(0,state.y*32-viewport.clientHeight/2);
  viewport.scrollLeft=Math.max(0,state.x*32-viewport.clientWidth/2);
  message.textContent=[result.message,state.deathReason].filter(Boolean).join('\n')|| (result.moved?' ':'Movement blocked.');
 }catch(error){message.textContent=error.message;}
 finally{setBusy(false);if(state?.deathReason)document.getElementById('new-character').focus();else if(state?.story)document.getElementById('continue-story').focus();else canvas.focus();}
}

async function advanceStory(){
 if(!id||busy||!state?.story)return;setBusy(true);
 try{state=await request(`${api}/${id}/story/advance`,{method:'POST'});showState();message.textContent=' ';}
 catch(error){message.textContent=error.message;}
 finally{setBusy(false);if(state?.story)document.getElementById('continue-story').focus();else canvas.focus();}
}

form.addEventListener('submit',begin);
importButton.addEventListener('click',importCharacter);
buttons.forEach(button=>button.addEventListener('click',()=>move(Number(button.dataset.action))));
document.getElementById('continue-story').addEventListener('click',advanceStory);
canvas.addEventListener('keydown',event=>{
 const actions={ArrowUp:1,PageUp:2,ArrowRight:3,PageDown:4,ArrowDown:5,End:6,ArrowLeft:7,Home:8,k:1,u:2,l:3,n:4,j:5,b:6,h:7,y:8};
 const action=actions[event.key]||actions[event.key.toLowerCase()];if(!action)return;event.preventDefault();move(action);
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
