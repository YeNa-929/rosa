const $=id=>document.getElementById(id);
let team=[],engine,players;
async function load(){
 const roster=(await (await fetch('characters.json')).json()).characters;
 for(let i=1;i<=3;i++){
   const label=document.createElement('label');
   label.innerHTML=i+'번 <select><option>공격력 높은 적</option><option>공격력 낮은 적</option><option>방어력 높은 적</option><option>방어력 낮은 적</option></select> ';
   $('tactics').append(label);
 }
 const order=()=>Array.from(document.querySelectorAll('#tactics select'),s=>s.selectedIndex).join('');
 const api=(await (await fetch('decks.json',{cache:'no-store'})).json());
 let decks=[];
 if(!api.write)$('save').textContent='대전 링크 복사';
 const hash=new URLSearchParams(location.hash.slice(1));
 const linkDeck={name:hash.get('name')?.slice(0,16),ids:(hash.get('ids')||'').split(',').map(Number),order:hash.get('order')};
 async function refresh(){
  const response=await fetch(api.read+'?t='+Date.now(),{cache:'no-store'});
  if(!response.ok)throw Error();
  const rows=await response.json();
  decks=[linkDeck,...rows].filter(d=>typeof d.name==='string'&&Array.isArray(d.ids)&&d.ids.length===3&&new Set(d.ids).size===3&&d.ids.every(id=>roster.some(x=>x.id===id))&&/^[0-3]{3}$/.test(d.order));
  $('enemy').length=1;
  for(const d of decks)$('enemy').add(new Option(d.name+' · '+d.ids.map(id=>roster.find(x=>x.id===id).name).join(' / ')));
  if(decks.includes(linkDeck))$('enemy').selectedIndex=1; $('notice').textContent='등록 덱 '+decks.length+'개';
 }
 $('refresh').onclick=()=>refresh().catch(()=>$('notice').textContent='목록을 불러오지 못했습니다.');
 $('refresh').onclick();
 $('nick').value=localStorage.rosaName||'';
 $('save').onclick=async()=>{
  const name=$('nick').value.trim();
  if(!name){$('notice').textContent='닉네임을 입력하세요';$('nick').focus();return;}
  if(!api.write){const params=new URLSearchParams({name,ids:team.map(c=>c.id).join(','),order:order()});
   const url=location.origin+location.pathname+'#'+params;
   try{await navigator.clipboard.writeText(url);$('notice').textContent='대전 링크 복사 완료';}catch{prompt('대전 링크',url)}return;}
  try{
   localStorage.rosaName=name;
   const key=localStorage.rosaKey ||= crypto.randomUUID();
   const res=await fetch(api.write,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({name,key,ids:team.map(c=>c.id),order:order()})});
   if(res.status===429){$('notice').textContent='5초 후 다시 등록하세요';return;} if(!res.ok)throw Error();
   await refresh();$('notice').textContent='덱을 등록했습니다. 같은 브라우저에서 다시 등록하면 기존 덱이 교체됩니다.';
  }catch{$('notice').textContent='등록 실패 · 잠시 후 다시 시도하세요';}
 };
 const update=()=>{
  $('save').disabled=team.length!==3;
  $('names').textContent=team.map(c=>c.name).join(' · ')||'0 / 3';
  $('go').disabled=!engine||team.length!==3;
 };
 for(const c of roster){
  const b=document.createElement('button');
  b.innerHTML='<img alt="" src="portraits/'+c.id+'.png">'+c.name;
  b.onclick=()=>{
   if(team.includes(c))team=team.filter(x=>x!==c);
   else if(team.length<3)team.push(c);
   b.classList.toggle('on',team.includes(c));update();
  };
  $('list').append(b);
 }
 $('go').onclick=()=>{
  const pool=roster.filter(c=>!team.includes(c));
  const enemy=decks[$('enemy').selectedIndex-1];
  labels($('nick').value.trim()||'아군',enemy?.name||'상대팀');
  players=team.slice();
  if(enemy)players.push(...enemy.ids.map(id=>roster.find(c=>c.id===id)));
  while(players.length<6)players.push(pool.splice(Math.floor(Math.random()*pool.length),1)[0]);
  engine.SendMessage('DefenseGame','SetTeams',players.map(c=>c.id).join(',')+'|'+order()+(enemy?enemy.order:'301'));
  $('go').disabled=true;
 };
 window.addEventListener('defense-event',({detail:d})=>{
  $('pick').hidden=true;$('hud').hidden=false;
  $('timer').textContent=d.time;
  ['blue','red'].forEach((id,i)=>{
   $(id).innerHTML=players.slice(i*3,i*3+3).map((c,j)=>c.name+'<meter max="150" value="'+d.hp[i*3+j]+'"></meter>').join('');
  });
  if(d.result){
   $('result').querySelector('h2').textContent=['','승리','패배','무승부'][d.result];
   $('result').showModal();
  }
 });
 engine=await createUnityInstance($('game'),{dataUrl:'Build/index.html.data?v=6',frameworkUrl:'Build/index.html.framework.js?v=6',codeUrl:'Build/index.html.wasm?v=6',companyName:'YeNa-929',productName:'TeamDuel46',productVersion:'3'},p=>$('go').textContent='준비 '+Math.round(100*p)+'%');
 $('go').textContent='대전 시작';update();
}
load().catch(e=>{$('names').textContent='불러오기 실패 · '+e.message});
function labels(home,away){
 const tags=Array.from({length:6},(_,i)=>{
  const el=document.createElement('div');
  el.className='tag '+(i<3?'ally':'foe');
  el.innerHTML='<span></span><i></i><b>▼</b>';
  el.firstChild.textContent=(i<3?home:away)+' · '+(i%3+1);
  document.body.append(el);
  return el;
 });
 window.markUnit=(i,x,y,hp)=>{
  Object.assign(tags[i],{px:x*innerWidth,py:y*innerHeight,hidden:hp<=0});
  tags[i].children[1].style.width=100*hp/150+'%';
  if(i!==5)return;
  const placed=[];
  for(const el of tags.filter(t=>!t.hidden).sort((a,b)=>b.py-a.py)){
   const w=el.offsetWidth;
   const left=Math.max(2,Math.min(innerWidth-w-2,el.px-w/2));
   let top=el.py-46;
   while(placed.some(r=>left<r.right+3&&left+w>r.left-3&&Math.abs(top-r.top)<34))top-=35;
   top=Math.max(4,top);
   el.style.transform='translate('+left+'px,'+top+'px)';
   el.lastChild.style.transform='translateY('+Math.max(0,el.py-46-top)+'px)';
   placed.push({left,right:left+w,top});
  }
 };
}

