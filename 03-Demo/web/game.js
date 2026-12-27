
'use strict';
const $=id=>document.getElementById(id);
const game=$('game'), scene=$('scene'), dlg=$('dialog'), tip=$('prompt');
const motion=matchMedia('(prefers-reduced-motion: reduce)');
const portrait=()=>innerHeight>=innerWidth;
const asset=file=>window.MINO_ASSETS?.[file]||'assets/'+file+'.webp';
const sprite=(file,cls='')=>`<img class="${cls}" src="${asset(file)}" alt="" draggable="false">`;
const shapes={
 sound:`<path fill="#137eab" d="M3 12h6l9-8v24l-9-8H3z"/><path d="M22 11q5 5 0 10M26 6q9 10 0 20" stroke="#137eab" stroke-width="3.2" fill="none"/>`,
 mute:`<path fill="#137eab" d="M3 12h6l9-8v24l-9-8H3z"/><path d="m22 12 7 8m0-8-7 8" stroke-width="3.5" stroke="#d96132"/>`,
 gear:`<g fill="#147fab"><path d="M13 1h6l1 4 3 1 4-2 4 5-3 3 1 3 3 1-1 6-4 0-2 3 1 4-5 3-3-4h-4l-3 4-5-3 1-4-2-3H1l-1-6 3-1 1-3-3-3 4-5 4 2 3-1z"/><circle cx="16" cy="16.5" r="6" fill="#fff3d2"/></g>`,
 album:`<g transform="rotate(-9 16 16)"><rect x="5" y="3" width="24" height="27" rx="4" fill="#b95c37"/><rect x="6" y="4" width="22" height="24" rx="3" fill="#fff4ce"/><rect x="5" y="1" width="24" height="25" rx="4" fill="#f37a41"/><rect x="8" y="3" width="19" height="20" rx="3" fill="#fc9554"/><path d="M3 7h5M3 14h5M3 21h5" stroke="#127aa5" stroke-width="3.2"/><path fill="#fff6cf" d="m18 5 2.3 5 5.4.5-4 3.7 1 5.3-4.7-2.7-4.8 2.7 1-5.3-4-3.7 5.5-.5z"/></g>`,
 help:`<path d="M9 10C9 0 24 1 23 10c0 6-7 5-7 10" stroke="white" fill="none" stroke-width="5.3"/><circle fill="white" cx="16" cy="27" r="3.2"/>`,
 close:`<path d="m7 7 18 18m0-18L7 25" stroke="white" stroke-width="5"/>`,
 check:`<path d="m4 16 8 8L28 7" fill="none" stroke="white" stroke-width="5.5"/>`,
 lock:`<path d="M9 16v-5a7 7 0 0114 0v5" stroke="white" fill="none" stroke-width="4"/><rect fill="white" x="5" y="13" width="22" height="16" rx="4"/>`,
 arrow:`<path d="M4 16h23M17 6l10 10-10 10" stroke="white" stroke-width="5" fill="none"/>`,
 reset:`<path d="M6 11a11 11 0 111 12M5 4v9h9" stroke="currentColor" stroke-width="4" fill="none"/>`,
 plus:`<circle cx="16" cy="16" r="15" fill="#21bdb7" stroke="#fff" stroke-width="2"/><path d="M16 9v14m-7-7h14" stroke="white" stroke-width="3.8"/>`,
 heart:`<path fill="#ff5961" stroke="white" stroke-width="2" d="M16 29C-14 12 8-5 16 7c8-12 30 5 0 22Z"/>`,
 star:`<path fill="#ffcc28" stroke="white" stroke-width="2" d="m16 2 4 9 10 1-7 7 2 10-9-5-9 5 2-10-7-7 10-1z"/>`,
 hand:`<path fill="#fff7db" stroke="#6c493f" stroke-width="1.45" d="M7 18 4 8C3 4 8 3 9 7l3 7V4c0-4 5-4 5 0v8c1-4 5-3 5 1 2-3 5-1 5 2 4-1 4 5 2 9-1 3-3 5-6 6H13c-4-2-6-6-10-9-3-3 0-7 4-3Z"/>`
};
const icon=n=>`<svg viewBox="0 0 32 32" aria-hidden="true" fill="none" stroke-linejoin="round" stroke-linecap="round">${shapes[n]}</svg>`;
const key='mino.island.v1', stages=['merge','raft','roof','site','home','fetch','repair','done'];
const fresh=()=>({stage:'merge',pieces:[1,1,1,1],roof:'red',lot:1,seen:0,mute:false});
let canSave=true;
function read(){
 try{
  const a=JSON.parse(localStorage.getItem(key));
  if(a && stages.includes(a.stage) && ['red','green'].includes(a.roof) && [0,1,2].includes(a.lot) && Array.isArray(a.pieces) && a.pieces.length===4 && a.pieces.every(x=>[0,1,2].includes(x)) && (a.stage!=='merge'||a.pieces.reduce((m,n)=>m+n,0)===4))return a;
 }catch{canSave=false}
 return fresh();
}
let s=read(), selected='', drag=null, busy=false, hintTimer;
const progress=()=>stages.indexOf(s.stage);
const count=()=>Number(progress()>=4)+Number(progress()===7||!!s.garden);
const save=()=>{try{localStorage.setItem(key,JSON.stringify(s))}catch{canSave=false}};
const sound=n=>Sfx.play(n);
function audioUI(){
 Sfx.setMuted(s.mute);
 $('sound').innerHTML=icon(s.mute?'mute':'sound');
 $('sound').setAttribute('aria-label',s.mute?'Sesi aç':'Sesi kapat');
 $('sound').setAttribute('aria-pressed',String(!s.mute));
}
function hud(){
 const done=(progress()===7||s.garden)?3:progress()>=4?2:progress()>=2?1:0;
 $('trail').innerHTML=['raft',s.roof,'garden'].map((obj,i)=>{
  const type=i<done?'done':i===done?'current':'wait';
  return `<div class="badge ${type}">${sprite(obj)}${type==='current'?'':`<i>${icon(i<done?'check':'lock')}</i>`}</div>`;
 }).join('');
 $('trail').setAttribute('aria-label',`3 adımdan ${done} tanesi tamamlandı`);
 $('album').classList.toggle('has',s.seen<count());
 audioUI();
}
function place(id,file,x,y,w,h,label='',cls=''){
 const n=document.createElement(label?'button':'div');
 n.className='at '+cls;n.id=id;
 n.style.cssText=`--x:${x}%;--y:${y}%;--w:${w}em;--h:${h}em;`;
 if(label){n.type='button';n.setAttribute('aria-label',label)}
 if(file)n.innerHTML=sprite(file,'art');
 scene.appendChild(n);return n;
}
function center(el){
 const r=el.getBoundingClientRect();
 return [r.left+r.width/2,r.top+r.height/2];
}
function burst(el,kind='star',number=12){
 if(!el||motion.matches)return;
 const [x,y]=center(el), u=parseFloat(getComputedStyle(game).fontSize);
 for(let i=0;i<number;i++){
  const n=document.createElement('div'),a=6.283*i/number,d=(72+Math.random()*95)*u;
  n.className='spark';n.innerHTML=icon(kind);
  n.style.cssText=`left:${x}px;top:${y}px;width:${24+Math.random()*22}em`;
  $('effects').append(n);
  const move=`translate(${Math.cos(a)*d}px,${Math.sin(a)*d-(kind==='heart'?100*u:15*u)}px)`;
  n.animate([{transform:'scale(0.3)'},{transform:move+' scale(1.2)',offset:.7,opacity:1},{transform:move+' translateY(15px) scale(.3)',opacity:0}],{duration:710+Math.random()*340,easing:'ease-out',fill:'forwards'}).onfinish=()=>n.remove();
 }
}
function pop(el){
 if(el&&!motion.matches)el.animate([{scale:'.6',opacity:.4},{scale:'1.09',offset:.7},{scale:'1',opacity:1}],{duration:360,easing:'ease-out'});
}
function instruction(file,words){
 tip.className='';
 tip.innerHTML=sprite(file)+`<b>${words}</b><button class="help" id="help" aria-label="İpucu">${icon('help')}</button>`;
}
const action=(id,label,name='arrow',css='cta')=>`<button id="${id}" class="${css}"><b>${label}</b>${name?icon(name):''}</button>`;
function actions(markup){tip.className='action';tip.innerHTML=markup}
function mascot(x,y,h=208,joy=false){
 return place('mino',joy?'happy':'mino',x,y,h*.82,h,'Mino','entity');
}
function water(){
 const river=progress()>=5;
 game.classList.toggle('river',river);
 $('glints').replaceChildren();
 for(let i=0;i<23;i++){
  const a=document.createElement('i');
  a.style.cssText=`left:${(19*i+12)%83+8}%;top:${(river?34:37)+(i*7.3)%(river?11:17)}%;animation-delay:-${(i*.61)%4}s;animation-duration:${2.6+(i*7%10)*.24}s`;
  $('glints').append(a);
 }
}
function render(){
 clearTimeout(hintTimer);drag=null;selected='';
 scene.replaceChildren();game.dataset.stage=s.stage;
 hud();water();
 const p=portrait(), level=progress();
 if(level<=1){
  place('rock','rock',50,p?49:45.3,p?315:253,p?174:143);
  mascot(50,p?41:32.4,p?318:220);
  place('bubble','raft',p?77:62.4,p?35.2:26.5,p?147:141,p?132:121,'Mino küçük bir sal istiyor');
  if(level===0){
   const total=s.pieces.filter(Boolean).length;
   let idx=0;
   s.pieces.forEach((v,i)=>{
    if(!v)return;
    let x=total===4?[23,41,59,77][i]:total===3?[29,50,71][idx]:[37,63][idx];
    if(p&&total===4)x=[17,39,61,83][i];
    const y=p?(idx%2?72:65):([70,72,72,70][i]);
    const size=v===1?(p?144:152):(p?160:181);
    const n=place('p'+i,v===1?'branch':'board',x,y,size,size,v===1?`Dal ${i+1}`:`Tahta ${i+1}`,'piece'+(idx===0?' start':''));
    n.style.setProperty('--tilt',v===1?[10,-7,17,3][i]+'deg':'-2deg');idx++;
   });
   const branches=s.pieces.includes(1);
   instruction(branches?'branch':'board',branches?'İki dalı birleştir!':'İki tahtayı birleştir!');
  }else{
   place('raft','raft',50,p?69:70.5,218,202,'Salı Mino’ya gönder','piece start');
   instruction('raft','Salı Mino’ya gönder!');
  }
 }else if(level<=3){
  place('docked','raft',50,p?50:49,p?248:191,p?212:165);
  mascot(50,p?41:38,p?265:209,true);
  if(level===2){
   place('red','red',p?29:36,69,221,212,'Mercan çatılı yuva','piece');
   place('green','green',p?71:64,69,221,212,'Yaprak çatılı yuva','piece');
   instruction('happy','Mino’ya bir yuva seç!');
  }else{
   [25,50,75].forEach((x,i)=>{
    const n=place('lot'+i,'',p?[19,50,81][i]:x,70,172,134,['Sol','Orta','Sağ'][i]+' konuma yerleştir','slot');n.innerHTML=icon('plus');
   });
   instruction(s.roof,'Yuvayı nereye kuralım?');
  }
 }else if(level===4){
  const x=[26,50,74][s.lot], dir=x>60?-1:1;
  place('hut',s.roof,x,64,p?246:277,p?265:295,'Yuvayı değiştir','entity');
  mascot(x+dir*(p?30:17),70,p?193:181,true);
  actions(action('next','Köprüye git','arrow'));
 }else{
  const ready=level===7;
  place('hut',s.roof,p?17:16,p?54:56,p?190:214,p?210:230,'Yuvayı değiştir','entity');
  if(ready){
   place('fixed','bridge',50,66,p?223:316,p?132:186,'Mino’yu gezdir','entity');
   place('flowers','garden',p?81:80,61,p?207:291,p?157:210,'Bahçeyi sula','entity');
   mascot(p?73:71,71,p?149:162,true);
   actions(action('backHome','Koya dön','','secondary')+action('memories','Anı albümü','album'));
  }else{
   const br=place('broken','bridge',50,66,p?223:316,p?132:186,'Kırık köprü');
   br.innerHTML+=sprite('bridge','art')+icon('plus');
   mascot(p?22:29,p?68:65,p?155:163);
   if(level===5){
    place('twig','branch',p?61:62,40,p?142:126,p?149:134,'Mino’ya dalı getir','piece start');
    instruction('branch','Sudaki dala dokun!');
   }else{
    place('twig','branch',p?23:29,77,p?119:109,p?116:111,'Dalı köprüye yerleştir','piece');
    instruction('bridge','Köprüyü tamamla!');
   }
  }
 }
 scheduleHint();
}

function hintPair(){
 switch(s.stage){
  case 'merge':{
   const type=s.pieces.includes(1)?1:2;
   return s.pieces.map((v,i)=>v===type?'p'+i:'').filter(Boolean);
  }
  case 'raft':return ['raft','mino'];
  case 'roof':return ['red'];
  case 'site':return ['lot1'];
  case 'fetch':return ['twig'];
  case 'repair':return ['twig','broken'];
  default:return [];
 }
}
function stopHint(){clearTimeout(hintTimer);$('hand')?.remove()}
function scheduleHint(delay=4800){
 stopHint();
 if(!hintPair().length || motion.matches)return;
 hintTimer=setTimeout(()=>{
  if(selected||drag||busy||dlg.open||document.hidden){scheduleHint(1500);return}
  const [a,b]=hintPair();
  if(!$(a))return;
  const [x,y]=center($(a)),[x2,y2]=b?center($(b)):[x,y-10];
  const hand=document.createElement('div');
  hand.id='hand';hand.innerHTML=icon('hand');
  hand.style.left=x+'px';hand.style.top=y+'px';$('effects').append(hand);
  const end=`translate(${x2-x}px,${y2-y}px)`;
  hand.animate([{opacity:0,transform:'translateY(8px)'},{offset:.15,opacity:1,transform:'translateY(0)'},{offset:.25,opacity:1,transform:'scale(.92)'},{offset:.76,opacity:1,transform:end},{offset:.86,opacity:1,transform:end+' scale(.92)'},{opacity:0,transform:end}],{duration:1900,easing:'ease-in-out'}).onfinish=()=>{if(hand.isConnected){hand.remove();scheduleHint(6200)}};
 },delay);
}
function focusPair(id=''){
 selected=id;
 document.querySelectorAll('.piece').forEach(n=>{
  n.classList.toggle('selected',n.id===id);
  n.classList.toggle('match',!!id&&id!==n.id&&s.pieces[Number(id.slice(1))]===s.pieces[Number(n.id.slice(1))]);
 });
 if(!id)scheduleHint();
}
function merge(a,b){
 const i=Number(a.slice(1)),j=Number(b.slice(1));
 if(i===j){focusPair();return}
 if(!s.pieces[i]||s.pieces[i]!==s.pieces[j]){
  focusPair();sound('back');
  if($(b)&&!motion.matches)$(b).animate([{translate:'-4% 0'},{translate:'4% 0'},{translate:'0 0'}],{duration:240});
  return;
 }
 s.pieces[i]=0;
 if(s.pieces[j]===2){s.stage='raft';s.pieces[j]=0}
 else s.pieces[j]=2;
 const isRaft=s.stage==='raft', target=isRaft?'raft':b;
 save();render();
 sound(isRaft?'raft':'merge');pop($(target));burst($(target),'star',isRaft?13:7);
}
function animatePath(el,frames,duration){
 if(motion.matches||!el.animate)return Promise.resolve();
 return el.animate(frames,{duration,fill:'forwards',easing:'ease-in-out'}).finished.catch(()=>{});
}
function toward(el,other,dx=0,dy=0){
 const [x,y]=center(el),[u,v]=center(other);
 return `translate(${u-x+dx}px,${v-y+dy}px)`;
}
async function sequence(next,task){
 busy=true;stopHint();s.stage=next;if(next==="done")s.garden=true;save();tip.style.visibility='hidden';scene.style.pointerEvents='none';
 try{await task()}finally{
  busy=false;tip.style.visibility='';scene.style.pointerEvents='';render();
 }
}
async function rescue(){
 const m=$('mino'),r=$('raft'),k=$('rock'),[mx,my]=center(m),[rx,ry]=center(r);
 const toY=innerHeight*.555,unit=innerHeight/810;
 await sequence('roof',async()=>{
  $('bubble').remove();r.style.zIndex=3;
  sound('water');
  await animatePath(r,[{translate:'0 0'},{translate:`${-64*unit}px ${(toY-ry)*.6}px`,rotate:'-6deg'},{translate:`0px ${toY-ry}px`}],800);
  m.firstElementChild.src=asset('happy');sound('cheer');burst(m,'heart',6);
  const a=innerHeight*.655-toY;
  await animatePath(m,[{translate:'0 0'},{translate:`0 ${-58*unit}px`},{translate:`0 ${toY-my-m.offsetHeight*.48}px`}],460);
  const b=toY-my-m.offsetHeight*.48;
  await Promise.all([
   animatePath(m,[{translate:`0 ${b}px`},{translate:`0 ${b+a}px`}],640),
   animatePath(r,[{translate:`0 ${toY-ry}px`},{translate:`0 ${toY+a-ry}px`}],640),
   animatePath(k,[{opacity:1},{opacity:0}],540)
  ]);
 });
 sound('build');pop($('red'));pop($('green'));
}
async function fetchStick(){
 const m=$('mino'),t=$('twig'),[x,y]=center(m),[tx,ty]=center(t),toX=tx-x-m.offsetWidth*.58,toY=ty-y;
 const bearMove=`${toX}px ${toY}px`, stickMove=`${-toX}px ${-toY}px`;
 await sequence('repair',async()=>{
  t.style.animation='none';sound('water');
  await animatePath(m,[{translate:'0 0'},{translate:`${toX*.4}px ${toY*.8}px`,rotate:'7deg'},{translate:bearMove}],780);
  sound('cheer');burst(t,'star',7);
  await Promise.all([
   animatePath(m,[{translate:bearMove},{translate:'0 0'}],770),
   animatePath(t,[{translate:'0 0'},{translate:stickMove}],770)
  ]);
 });pop($('twig'));
}
async function finish(){
 const t=$('twig'),b=$('broken');
 await sequence('done',async()=>{
  sound('build');
  await animatePath(t,[{translate:'0 0'},{transform:`translate(-50%,-50%) ${toward(t,b)}`,rotate:'35deg'}],510);
 });
 sound('win');burst($('flowers'),'star',18);burst($('mino'),'heart',7);pop($('flowers'));
}
async function build(id){
 s.lot=Number(id.slice(-1));sound('build');
 const m=$('mino'),spot=$(id);
 await sequence('home',async()=>{
  spot.innerHTML=sprite(s.roof,'art');
  await animatePath(m,[{translate:'0 0'},{transform:`translate(-50%,-50%) ${toward(m,spot)}`}],570);
 });
 burst($('hut'));pop($('hut'));sound('win');
}
function pet(){
 const m=$('mino');
 if(!m)return;
 sound('heart');burst(m,'heart',5);
 if(!motion.matches)m.animate([{translate:'0 0'},{translate:'0 -14%'},{translate:'0 0'}],{duration:440,easing:'ease-in-out'});
 const image=m.querySelector('img'),old=image.src;
 if(!old.endsWith('happy.webp')&&old!==asset('happy')){image.src=asset('happy');setTimeout(()=>{image.src=old},1200)}
}
function modal(title,body){
 stopHint();
 dlg.innerHTML=`<button class="close" aria-label="Kapat" id="close">${icon('close')}</button><h1 id="heading">${title}</h1>`+body;
 if(!dlg.open)dlg.showModal();
}
function close(){dlg.close();scheduleHint()}
function album(){
 s.seen=count();save();hud();
 const tile=(obj,label,index)=>`<div class="pic ${count()<index?'locked':''}">${sprite(obj)}<span>${count()>=index?label:'Henüz açılmadı'}</span></div>`;
 modal('Anı albümü',`<div class="row">${tile(s.roof,'Mino’nun evi',1)}${tile('garden','Çiçek bahçesi',2)}</div><p>${['Mino’ya yuva kurunca ilk anın burada görünecek.','İlk anın hazır! Şimdi köprüyü onarabilirsin.','Mino’yla iki anı biriktirdin!'][count()]}</p>`+action('ok','Adaya dön','check'));
}
function settings(){
 modal('Samur Koyu',`<div class="options">${action('toggle',s.mute?'Sesi aç':'Sesi kapat',s.mute?'mute':'sound','secondary')}${action('guide','Nasıl oynanır?','help','secondary')}${action('ok','Oyuna dön','check')}</div><p class="text">${canSave?'İlerlemen bu tarayıcıda saklanır.':'Kayıt kapalı. Sayfayı kapatırsan ilerlemen silinir.'}</p>`+action('reset','Baştan başla','reset','plain'));
}
function help(){
 const [left,right,note]={
  merge:s.pieces.includes(1)?['branch','board','İki dala sırayla dokun veya birini diğerinin üzerine sürükle. Dört daldan iki tahta yap.']:['board','raft','İki tahtayı birleştir. Böylece Mino’ya gidecek sal hazır olur.'],
  raft:['raft','mino','Salı Mino’ya sürükle ya da kayadaki Mino’ya dokun.'],
  roof:['red','green','Sevdiğin yuvaya dokun. Daha sonra yuvaya dokunarak çatıyı değiştirebilirsin.'],
  site:[s.roof,'happy','Yuvanın durmasını istediğin yerdeki artı işaretine dokun.'],
  home:[s.roof,'bridge','Köprüye git. Yeni bir macera seni bekliyor.'],
  fetch:['mino','branch','Suda yüzen dala dokun. Mino yüzüp dalı kıyıya getirecek.'],
  repair:['branch','bridge','Dalı köprünün ortasına taşı veya köprüdeki artı işaretine dokun.'],
  done:['bridge','garden','Çiçeklere dokunup bahçeni sula. Koya dönüp yuvanın çatısını da değiştirebilirsin.']
 }[s.stage];
 modal('Nasıl oynanır?',`<div class="row">${sprite(left)}${icon('arrow').replace('stroke="white"','stroke="#1b9dbb"')}${sprite(right)}</div><p>${note}</p>`+action('ok','Anladım','check'));
}
function confirmReset(){
 modal('Baştan başla',`<p>Yuvan ve albümündeki anılar silinecek. Yeni bir oyun başlasın mı?</p>`+action('ok','Oyunuma dön','check')+action('confirm','Evet, baştan başla','reset','plain'));
}
function toggle(){s.mute=!s.mute;save();audioUI();if(!s.mute)sound('select')}
function go(stage){s.stage=stage;save();render()}
function activate(id){
 if(busy||!id)return;
 stopHint();Sfx.unlock();
 if(id==='close'||id==='ok'){sound('tap');close();return}
 if(id==='sound'||id==='toggle'){toggle();if(dlg.open)settings();return}
 if(id==='settings'){sound('tap');settings();return}
 if(id==='album'||id==='memories'){sound('tap');album();return}
 if(id==='reset'){sound('tap');confirmReset();return}
 if(id==='confirm'){const mute=s.mute;s=fresh();s.mute=mute;close();go('merge');sound('select');return}
 if(id==='guide'||id==='help'){sound('tap');help();return}
 if(s.stage==='merge'&&/^p[0-3]$/.test(id)){
  if(selected)merge(selected,id);else{focusPair(id);sound('select')}
  return;
 }
 if(s.stage==='raft'&&['mino','bubble','raft','rock'].includes(id)){rescue();return}
 if(id==='mino'){pet();scheduleHint();return}
 if(id==='bubble'){help();return}
 if(s.stage==='roof'&&['red','green'].includes(id)){s.roof=id;go('site');sound('select');return}
 if(s.stage==='site'&&id.startsWith('lot')){build(id);return}
 if(id==='hut'){s.roof=s.roof==='green'?'red':'green';save();hud();$('hut').innerHTML=sprite(s.roof,'art');pop($('hut'));sound('build');scheduleHint();return}
 if(id==='next'){sound('bird');go(s.garden?'done':'fetch');return}
 if(id==='backHome'){sound('water');go('home');return}
 if(s.stage==='fetch'&&id==='twig'){fetchStick();return}
 if(s.stage==='fetch'&&id==='broken'){help();return}
 if(s.stage==='repair'&&['twig','broken'].includes(id)){finish();return}
 if(id==='flowers'){burst($('flowers'),'heart',8);pop($('flowers'));sound('water');return}
 if(id==='fixed'){
  const m=$('mino'), goingLeft=!m.dataset.left;
  const end=goingLeft?(portrait()?26:29):(portrait()?73:71);
  const start=parseFloat(m.style.getPropertyValue('--x'));
  const points=[start,50,end].map((x,i)=>({left:x+'%',top:(i===1?57:71)+'%'}));
  if(goingLeft)m.dataset.left='1';else delete m.dataset.left;
  m.style.left=end+'%';m.getAnimations().forEach(a=>a.cancel());
  sound('cheer');if(!motion.matches)m.animate(points,{duration:1150,easing:'ease-in-out'});
  return;
 }
 scheduleHint();
}
function clearDrag(){
 if(!drag)return;
 const n=drag.n;
 n.style.removeProperty('left');n.style.removeProperty('top');
 n.classList.remove('dragging');
 scene.querySelectorAll('.over').forEach(el=>el.classList.remove('over'));
 drag=null;
}
function dropTarget(x,y){
 const list=s.stage==='merge'?[...scene.querySelectorAll('.piece')]:
   s.stage==='raft'?[$('mino'),$('rock'),$('bubble')]:[$('broken')];
 let best=null,dist=Infinity;
 for(const el of list){
  if(!el||el===drag.n)continue;
  const [a,b]=center(el),d=Math.hypot(x-a,y-b);
  if(d<dist&&d<Math.max(35,Math.max(el.offsetWidth,el.offsetHeight)*.75)){best=el;dist=d}
 }
 return best;
}
document.addEventListener('pointerdown',()=>Sfx.unlock(),{capture:true});
scene.addEventListener('pointerdown',e=>{
 if(busy||drag||!e.isPrimary||e.button!==0)return;
 const n=e.target.closest('button.piece');
 if(!n||!['merge','raft','repair'].includes(s.stage))return;
 stopHint();
 drag={n,id:e.pointerId,x:e.clientX,y:e.clientY,moved:false};
 n.setPointerCapture(e.pointerId);
});
scene.addEventListener('pointermove',e=>{
 if(!drag||drag.id!==e.pointerId)return;
 const x=e.clientX,y=e.clientY;
 if(!drag.moved&&Math.hypot(x-drag.x,y-drag.y)<8)return;
 if(!drag.moved){drag.moved=true;focusPair();stopHint();sound('select')}
 const el=drag.n;
 el.classList.add('dragging');el.style.left=x+'px';el.style.top=y+'px';
 const target=dropTarget(x,y);
 scene.querySelectorAll('.over').forEach(n=>n.classList.remove('over'));
 target?.classList.add('over');
});
let ignoreClick=0;
scene.addEventListener('pointerup',e=>{
 if(!drag||drag.id!==e.pointerId)return;
 const id=drag.n.id;
 if(!drag.moved){clearDrag();return}
 ignoreClick=performance.now()+30;
 const dest=dropTarget(e.clientX,e.clientY);
 clearDrag();
 if(!dest){sound('back');scheduleHint();return}
 if(s.stage==='merge')merge(id,dest.id);
 else activate(dest.id);
});
scene.addEventListener('pointercancel',()=>{clearDrag();scheduleHint()});
document.addEventListener('click',e=>{
 if(e.detail&&performance.now()<ignoreClick&&scene.contains(e.target))return;
 const b=e.target.closest('button');
 if(b){activate(b.id);return}
 if(!busy&&!dlg.open&&scene.contains(e.target)){
  focusPair();if(e.clientY>innerHeight*.34&&e.clientY<innerHeight*.55)sound('water');
 }
});
dlg.addEventListener('cancel',()=>scheduleHint());
window.addEventListener('resize',()=>{
 if(!busy){clearDrag();render()}
});
$('album').innerHTML=icon('album');$('settings').innerHTML=icon('gear');
render();

