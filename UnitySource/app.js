const $=id=>document.getElementById(id);
let team=[],engine,players;
async function load(){
 const roster=(await (await fetch('characters.json?v=26')).json()).characters;
 for(let i=1;i<=3;i++){
   const label=document.createElement('label');
   label.innerHTML=i+'번 <select><option>공격력 높은 적</option><option>공격력 낮은 적</option><option>방어력 높은 적</option><option>방어력 낮은 적</option></select> ';
   $('tactics').append(label);
 }
 const order=()=>Array.from(document.querySelectorAll('#tactics select'),s=>s.selectedIndex).join('');
 const api=(await (await fetch('decks.json',{cache:'no-store'})).json());
 let decks=[],opponent=null,finished=false;
 bindScreen();
 const storeKey='rosaRegistered16';
 const valid=d=>d&&Array.isArray(d.ids)&&d.ids.length===3&&new Set(d.ids).size===3&&d.ids.every(id=>roster.some(c=>c.id===id))&&/^[0-3]{3}$/.test(d.order);
 const read=(key,alt)=>{try{return JSON.parse(localStorage.getItem(key))??alt}catch{return alt}};
 let saved=read(storeKey,null);
 const restore=d=>{
  if(!valid(d))return;
  team=d.ids.map(id=>roster.find(c=>c.id===id));
  $('nick').value=d.name;
  document.querySelectorAll('#tactics select').forEach((el,i)=>el.selectedIndex=Number(d.order[i]));
 };
 const score=d=>[d.wins||0,d.losses||0];
 async function submitResult(entry){
  const response=await fetch(api.write.replace(/\/$/,'')+'/result',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(entry),keepalive:true});
  if(!response.ok&&response.status!==409)throw Error('score');
  localStorage.removeItem('rosaPending:'+entry.match);
  return response.ok;
 }
 async function record(d,result){
  if(!d?.revision||![1,2].includes(result))return;
  const entry={revision:d.revision,match:crypto.randomUUID(),result};
  const note=$('scoreNote');note.dataset.match=entry.match;
  try{
   localStorage.setItem('rosaPending:'+entry.match,JSON.stringify(entry));
   note.textContent='등록 덱 전적 저장 중…';
   const ok=await submitResult(entry);if(note.dataset.match!==entry.match)return;note.textContent=ok?d.name+' 덱 · '+(result===1?'1패':'1승')+' 추가':'재등록된 덱이라 전적에서 제외했습니다.';
  }catch{if(note.dataset.match!==entry.match)return;note.textContent='전적 저장 대기 중 · 재접속 시 재시도합니다.'}
 }
 const pending=Object.keys(localStorage).filter(k=>k.startsWith('rosaPending:')).map(k=>read(k,null)).filter(Boolean);
 if(!api.write)$('save').textContent='대전 링크 복사';
 const hash=new URLSearchParams(location.hash.slice(1));
 const linkDeck={name:hash.get('name')?.slice(0,16),ids:(hash.get('ids')||'').split(',').map(Number),order:hash.get('order')};
 async function refresh(){
  const response=await fetch(api.read+'?t='+Date.now(),{cache:'no-store'});
  if(!response.ok)throw Error();
  const rows=await response.json();
  decks=[linkDeck,...rows].filter(d=>typeof d.name==='string'&&Array.isArray(d.ids)&&d.ids.length===3&&new Set(d.ids).size===3&&d.ids.every(id=>roster.some(x=>x.id===id))&&/^[0-3]{3}$/.test(d.order));
  $('enemy').replaceChildren();
  for(const d of decks){
   const row=document.createElement('article'), name=document.createElement('strong'),btn=document.createElement('button');
   name.textContent=d.name;row.append(name);
   for(const id of d.ids){
    const img=new Image();img.src='faces/'+id+'.png?v=26';img.alt=img.title=roster.find(c=>c.id===id).name; row.append(img);
   }
   btn.textContent='대전하기';btn.onclick=()=>fight(d);
   if(d.revision){
    const tally=document.createElement('span'),[win,loss]=score(d);
    tally.className='score';tally.title='등록 덱 기준 방어 전적';tally.textContent=win+'승 '+loss+'패';row.append(tally);
   }
   row.append(btn);$('enemy').append(row);
  }
  $('count').textContent='등록 덱 '+decks.length+'개';
 }
 initMenus(api);
 $('refresh').onclick=()=>refresh().catch(()=>$('notice').textContent='목록을 불러오지 못했습니다.');
 if(pending.length)Promise.allSettled(pending.map(submitResult)).then(()=>$('refresh').onclick());else $('refresh').onclick();
 $('nick').value=localStorage.rosaName||'';
 restore(saved);
 let edited=false;
 for(const event of ['input','click'])$('roster').addEventListener(event,()=>edited=true,true);
 $('save').onclick=async()=>{
  const name=$('nick').value.trim().normalize('NFC');
  if(!name){$('notice').textContent='덱 이름을 입력하세요';$('nick').focus();return;}
  if(!api.write){const params=new URLSearchParams({name,ids:team.map(c=>c.id).join(','),order:order()});
   const url=location.origin+location.pathname+'#'+params;
   try{await navigator.clipboard.writeText(url);$('notice').textContent='대전 링크 복사 완료';}catch{prompt('대전 링크',url)}return;}
  try{
   const snapshot={name,ids:team.map(c=>c.id),order:order()};
   $('save').disabled=true;
   const key=localStorage.rosaKey ||= crypto.randomUUID();
   const res=await fetch(api.write,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({...snapshot,key})});
   if(res.status===429){$('notice').textContent='5초 후 다시 등록하세요';return;} if(!res.ok)throw Error();
   const registration=await res.json();
   saved={...snapshot,revision:registration.revision};
   localStorage.rosaName=name;localStorage.setItem(storeKey,JSON.stringify(saved));
   showMine([saved,...mine.filter(x=>x.name!==saved.name)]);
   await refresh().catch(()=>{});
   $('notice').textContent=registration.replaced?'같은 이름의 덱을 교체하고 전적을 초기화했습니다.':'새 덱을 추가했습니다.';
  }catch{$('notice').textContent='등록 실패 · 잠시 후 다시 시도하세요';}finally{update()}
 };
 const update=()=>{
  document.querySelectorAll('#tactics label').forEach((l,i)=>l.firstChild.textContent=(team[i]?.name||((i+1)+'번'))+' ');
  $('save').disabled=team.length!==3;
  $('names').textContent=team.length+' / 3';
  $('clearTeam').disabled=!team.length;
  $('slots').replaceChildren();
  for(let i=0;i<3;i++){
   const c=team[i],b=document.createElement('button');
   b.disabled=!c;b.setAttribute('aria-label',c?c.name+' 제외':(i+1)+'번 빈자리');
   b.innerHTML='<i>'+(i+1)+'</i>'+(c?'<img src="faces/'+c.id+'.png?v=26" alt=""><span>'+c.name+'</span><b>×</b>':'<span>빈자리</span>');
   b.onclick=()=>{edited=true;team.splice(i,1);update()};$('slots').append(b);
  }
  document.querySelectorAll('#list button').forEach((b,i)=>{
   const n=team.indexOf(roster[i])+1;
   b.classList.toggle('on',!!n);b.dataset.slot=n||'';b.setAttribute('aria-pressed',String(!!n));
  });
  $('go').disabled=!engine||team.length!==3;
 };
 update();
 for(const c of roster){
  const b=document.createElement('button');
  b.title=c.skinName||c.name; b.innerHTML='<span style="display:block;overflow:hidden"><img alt="" src="portraits/'+c.id+'.png?v=26"></span>'+c.name;
  const [zoom,dx,dy]=c.portraitFit||[1,0,0];
  b.querySelector('img').style.transform='translate('+dx+'%,'+dy+'%) scale('+zoom+')';
  b.onclick=()=>{
   if(team.includes(c))team=team.filter(x=>x!==c);
   else if(team.length<3)team.push(c);
   else { $('names').textContent='한 명을 빼주세요';return; }
   b.classList.toggle('on',team.includes(c));update();
  };
  b.classList.toggle('on',team.includes(c));$('list').append(b);
 }
 update();
 $('config').onclick=()=>{const box=$('options');box.hidden=!box.hidden;$('config').classList.toggle('on',!box.hidden)};
 $('findUnit').oninput=e=>{
  const value=e.target.value.replace(/\s/g,'').toLowerCase();let count=0;
  document.querySelectorAll('#list button').forEach((b,i)=>{b.hidden=!roster[i].name.replace(/\s/g,'').toLowerCase().includes(value);if(!b.hidden)count++});
  $('emptySearch').hidden=!!count;
 };
 $('clearTeam').onclick=()=>{
  team=[];edited=true;$('notice').textContent='';$('nick').value='';
  document.querySelectorAll('#tactics select').forEach(s=>s.selectedIndex=0);
  $('findUnit').value='';$('findUnit').dispatchEvent(new Event('input'));
  document.querySelector('nav [data-view="roster"]').click();update();
 };
 let mine=[];
 function showMine(rows){
  mine=rows.filter(valid);
  const menu=$('myDecks');
  menu.replaceChildren(new Option('내 덱 불러오기',''));
  mine.forEach((d,i)=>menu.add(new Option(d.name,String(i))));
  menu.hidden=!mine.length;
 }
 function choose(d){
  saved=d;localStorage.setItem(storeKey,JSON.stringify(d));localStorage.rosaName=d.name;
  restore(d);update();
  document.querySelectorAll('#list button').forEach((b,i)=>b.classList.toggle('on',team.includes(roster[i])));
 }
 $('myDecks').onchange=e=>{
  if(e.target.value==='')return;
  choose(mine[Number(e.target.value)]);edited=true;e.target.value='';
  $('notice').textContent='선택한 덱과 공격 설정을 불러왔습니다.';
 };
 if(valid(saved))showMine([saved]);
 if(localStorage.rosaKey&&api.write){
  const initial=saved;
  fetch(api.write.replace(/\/$/,'')+'/mine',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({key:localStorage.rosaKey,all:true})})
   .then(r=>r.json()).then(rows=>{
    if(started||saved!==initial)return;
    showMine(Array.isArray(rows)?rows:[rows]);
    if(edited||!mine.length)return;
    const last=mine.find(d=>d.name===saved?.name);
    if(!valid(saved)||last&&last.revision!==saved.revision)choose(last||mine[0]);
   }).catch(()=>{});
 }
 $('go').onclick=()=>fight(null);
 let started=false;
 function resetMatch(){
  if($('result').open)$('result').close();
  document.querySelectorAll('.tag').forEach(el=>el.remove());
  window.markUnit=null;$('blue').replaceChildren();$('red').replaceChildren();
  $('hud').hidden=true;$('pick').hidden=false;started=finished=false;
  $('scoreNote').dataset.match='';$('scoreNote').textContent='';update();
 }
 function back(view){resetMatch();document.querySelector('nav [data-view="'+view+'"]').click()}
 $('editDeck').onclick=()=>back('roster');$('otherDeck').onclick=()=>back('opponents');
 $('result').oncancel=e=>{e.preventDefault();back('roster')};
 $('again').onclick=()=>{resetMatch();fight(opponent)};
 
 function fight(enemy){
  if(started)return;
  if(!engine||team.length!==3){$('count').textContent=team.length!==3?'팀 편성에서 세 명을 먼저 선택하세요.':'게임 로딩 중입니다.';return;}
  started=true;opponent=enemy;
  const maps=['round','guild','garden','gold'];
  const arena=maps[Math.floor(Math.random()*maps.length)];
  
  const pool=roster.filter(c=>!team.includes(c));

  labels();
  players=team.slice();
  if(enemy)players.push(...enemy.ids.map(id=>roster.find(c=>c.id===id)));
  while(players.length<6)players.push(pool.splice(Math.floor(Math.random()*pool.length),1)[0]);
  window.startDuelSound?.(players,arena==='guild'?'guild':'round');
  mountHUD(players,$('nick').value.trim()||'아군',enemy?.name||'상대팀');
  engine.SendMessage('DefenseGame','SetTeams',players.map(c=>c.id).join(',')+'|'+order()+(enemy?enemy.order:'301')+'|'+arena);
  $('go').disabled=true;
 };
 window.addEventListener('defense-event',({detail:d})=>{
  if(!started)return;
  $('pick').hidden=true;$('hud').hidden=false;
  paintHUD(d);
  if(d.result&&!finished){
   finished=true;window.endDuelSound?.();record(opponent,d.result);
   $('result').querySelector('h2').textContent=['','승리','패배','무승부'][d.result];
   $('versus').replaceChildren();
   for(let i=0;i<2;i++){
    const group=document.createElement('div'),title=document.createElement('strong');
    title.textContent=i?opponent?.name||'무작위 상대':$('nick').value.trim()||'내 팀';
    group.append(title);
    for(const c of players.slice(i*3,i*3+3)){const img=new Image();img.src='faces/'+c.id+'.png?v=26';img.alt=c.name;group.append(img)}
    $('versus').append(group);
   }
   $('again').textContent=opponent?'같은 덱과 재대전':'새 상대와 대전';
   $('result').showModal();
  }
 });
 engine=await createUnityInstance($('game'),{dataUrl:'Build/index.html.data?v=27',frameworkUrl:'Build/index.html.framework.js?v=27',codeUrl:'Build/index.html.wasm?v=27',companyName:'YeNa-929',productName:'TeamDuel46',productVersion:'3'},p=>$('go').textContent='준비 '+Math.round(100*p)+'%');
 $('go').textContent='무작위 대전';update();
}
load().catch(e=>{$('names').textContent='불러오기 실패 · '+e.message});
function labels(){
 const tags=Array.from({length:6},(_,i)=>{
  const el=document.createElement('div');
  el.className='tag '+(i<3?'ally':'foe');
  el.innerHTML='<i></i>';
  document.body.append(el);
  return el;
 });
 window.markUnit=(i,x,y,hp)=>{
  points[i]={x:x*innerWidth,y:y*innerHeight+innerHeight*.095};
  Object.assign(tags[i],{px:x*innerWidth,py:y*innerHeight,hidden:hp<=0});
  tags[i].firstChild.style.width=100*hp/150+'%';
  if(i!==5)return;
  const placed=[];
  for(const el of tags.filter(t=>!t.hidden).sort((a,b)=>b.py-a.py)){
   const w=el.offsetWidth;
   const left=Math.max(2,Math.min(innerWidth-w-2,el.px-w/2));
   let top=el.py-15;
   while(placed.some(r=>left<r.right+3&&left+w>r.left-3&&Math.abs(top-r.top)<10))top-=10;
   top=Math.max(4,top);
   el.style.transform='translate('+left+'px,'+top+'px)';
   placed.push({left,right:left+w,top});
  }
 };
}

