const points=[],statusNames={healing:'회복',atk:'공격↑',def:'방어↑',weak:'공격↓',break:'방어↓',root:'속박',slow:'둔화',stun:'기절',fright:'공포',fear:'두려움',stone:'석화',confusion:'혼란',all_panic:'주화입마',pause:'정지',imprison:'구속',charm:'매혹',silence:'침묵',taunt:'도발',hide:'은신',immune:'무적',pierce:'관통',shield:'보호막'};
function mountHUD(players,home,away){
 ['blue','red'].forEach((id,t)=>{
  let box=$(id),title=document.createElement('strong');title.textContent=t?away:home;box.append(title);
  players.slice(t*3,t*3+3).forEach((c,j)=>{
   let card=document.createElement('div');card.className='fighter';card.title=c.name;card.id='unit'+(3*t+j);
   card.innerHTML='<div class="face"><img src="faces/'+c.id+'.png"><div class="life"><i></i><b></b></div></div><div class="skills"></div><div class="pass"></div><em></em>';
   for(let k=1;k<=5;k++){
    let a=document.createElement('div');a.title=k===5?'패시브':k+'번 스킬';
    a.dataset.char=c.id;a.style.backgroundImage='url(icons/'+c.id+'-'+k+'.png)';
    card.querySelector(k===5?'.pass':'.skills').append(a);
   }
   box.append(card);
  });
 });
}
function paintHUD(d){
 $('timer').textContent=Math.floor(d.time/60)+':'+String(d.time%60).padStart(2,'0');
 d.hp.forEach((hp,i)=>{
  const u=$('unit'+i),n=Math.ceil(hp/1.5)+'%',s=d.units[i];
  u.classList.toggle('dead',!hp);u.querySelector('i').style.width=n;u.querySelector('b').textContent=n;
  const bar=document.querySelectorAll('.tag')[i];
  const flags=hp?s.flags.split(','):[];
  const effect=['stone','pause','charm','stun','confusion','fright','imprison','all_panic','fear'].find(k=>flags.includes(k))||'';
  if(bar&&bar.dataset.effect!==effect){
   bar.dataset.effect=effect;
   bar.querySelector('.statusMark')?.remove();
   if(effect){
    const mark=document.createElement('b');
    mark.className='statusMark';
    mark.title=statusNames[effect];
    if(['fright','stun','all_panic','fear','confusion'].includes(effect)){
     const img=new Image();img.src='status24/'+effect+'.png';img.alt=mark.title;mark.append(img);
    }else mark.textContent=mark.title;
    bar.append(mark);
   }
  }
  u.querySelector('em').textContent=s.flags.split(',').map(k=>statusNames[k]).join(' ');
  u.querySelectorAll('.skills div').forEach((a,j)=>{
   a.textContent=s.cd[j]||'';a.classList.toggle('casting',j+1===s.active);
  });
 });
}
async function photoData(file){
 if(!file)return '';
 const img=await createImageBitmap(file);
 const c=document.createElement('canvas');let scale=Math.min(1,1600/Math.max(img.width,img.height));
 try{
  for(let i=0;i<9;i++){
   c.width=Math.max(1,Math.round(img.width*scale));c.height=Math.max(1,Math.round(img.height*scale));
   c.getContext('2d').drawImage(img,0,0,c.width,c.height);
   const data=c.toDataURL('image/jpeg',.84).split(',')[1];
   if(data.length<=666664)return data;scale*=.78;
  }
  throw Error();
 }finally{img.close()}
}
function initMenus(api){
 const url=api.read.replace(/\/$/,'')+'/posts';
 async function request(id='',data){
  const r=await fetch(url+(id?'?id='+id:''),data?{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(data)}:{});
  if(!r.ok)throw Error(r.status===429?'잠시 후 다시 시도하세요':r.status===403?'비밀번호를 확인하세요':'처리하지 못했습니다.');
  return r.json();
 }
 async function posts(){
  const rows=await request();$('posts').replaceChildren();
  if(!rows.length)$('posts').textContent='아직 등록된 요청이 없습니다.';
  for(const r of rows){
   const el=document.createElement('details'),head=document.createElement('summary');
   head.textContent=(r.attached?'▧ ':'')+r.title+' · '+new Date(r.stamp).toLocaleDateString('ko-KR');
   el.append(head);$('posts').append(el);
   el.ontoggle=async()=>{
    if(!el.open||el.children.length>1)return;
    try{
     const post=await request(r.id);const body=document.createElement('p');body.textContent=post.body;el.append(body);
     if(post.photo){const im=new Image();im.src='data:image/jpeg;base64,'+post.photo;el.append(im)}
     const del=document.createElement('button');del.textContent='삭제';el.append(del);
     del.onclick=async()=>{const pin=prompt('삭제 비밀번호 4자리');if(!pin)return;
      try{await request(r.id,{pin});await posts()}catch(e){alert(e.message)}};
    }catch{$('msg').textContent='글을 열지 못했습니다.'}
   };
  }
 }
 document.querySelectorAll('nav button').forEach(b=>b.onclick=()=>{
  document.querySelectorAll('nav button').forEach(x=>{x.classList.toggle('on',x===b);$(x.dataset.view).hidden=x!==b});
  $('pick').scrollTop=0;document.querySelector('footer').hidden=b.dataset.view==='board';
  if(b.dataset.view==='board')posts().catch(()=>$('msg').textContent='목록을 불러오지 못했습니다.');
  if(b.dataset.view==='opponents')$('refresh').click();
 });
 $('compose').onsubmit=async e=>{
  e.preventDefault();const f=e.target,btn=f.querySelector('button');btn.disabled=true;
  try{
   $('msg').textContent='등록 중…';
   const photo=await photoData($('photo').files[0]);
   await request('',{...Object.fromEntries(new FormData(f)),photo});
   f.reset();$('msg').textContent='등록했습니다.';await posts();
  }catch(err){$('msg').textContent=err.message||'사진을 변환하지 못했습니다.'}finally{btn.disabled=false}
 };
}

function bindScreen(){
 const btn=$('full'),hint=$('screenHint'),root=document.documentElement;
 const active=()=>document.fullscreenElement||document.webkitFullscreenElement;
 let timer;
 function message(text){hint.textContent=text;clearTimeout(timer);timer=setTimeout(()=>hint.textContent='',3500)}
 function sync(){
  btn.textContent=active()?'⛶ 나가기':'⛶ 전체화면';
  if(!active())try{screen.orientation?.unlock?.()}catch{}
  window.dispatchEvent(new Event('resize'));
 }
 for(const event of ['fullscreenchange','webkitfullscreenchange'])document.addEventListener(event,sync);
 btn.onclick=async()=>{
  try{
   if(active()){await (document.exitFullscreen||document.webkitExitFullscreen).call(document);return}
   await (root.requestFullscreen||root.webkitRequestFullscreen).call(root);
   try{await screen.orientation.lock('landscape')}catch{
    if(innerHeight>innerWidth)message('기기를 가로로 돌려 주세요');
   }
  }catch{message('이 브라우저에서는 전체화면을 지원하지 않습니다.')}
 };
}
