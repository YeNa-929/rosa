const $=id=>document.getElementById(id);
let team=[],engine,players;
async function load(){
 const roster=(await (await fetch('characters.json')).json()).characters;
 for(let i=1;i<=3;i++){
   const label=document.createElement('label');
   label.innerHTML=i+'번 <select><option>공격력 높은 적</option><option>공격력 낮은 적</option><option>방어력 높은 적</option><option>방어력 낮은 적</option></select> ';
   $('tactics').append(label);
 }
 const update=()=>{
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
  players=team.slice();
  while(players.length<6)players.push(pool.splice(Math.floor(Math.random()*pool.length),1)[0]);
  engine.SendMessage('DefenseGame','SetTeams',players.map(c=>c.id).join(',')+'|'+Array.from(document.querySelectorAll('select'),s=>s.selectedIndex).join(''));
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
 engine=await createUnityInstance($('game'),{dataUrl:'Build/index.html.data?v=3',frameworkUrl:'Build/index.html.framework.js?v=3',codeUrl:'Build/index.html.wasm?v=3',companyName:'YeNa-929',productName:'TeamDuel46',productVersion:'3'},p=>$('go').textContent='준비 '+Math.round(100*p)+'%');
 $('go').textContent='대전 시작';update();
}
load().catch(e=>{$('names').textContent='불러오기 실패 · '+e.message});
