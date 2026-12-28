(() => {
 const bank=window.duelBank, buffers=new Map(),last=new Map();
 const button=document.getElementById('audioToggle');
 let ctx,master,party=[],enabled=localStorage.rosaAudio!=='off',ended=false,voiceUntil=0,fxCount=0;
 function label(){
  button.textContent=enabled?'소리 켜짐':'소리 꺼짐';
  button.setAttribute('aria-pressed',String(enabled));
 }
 label();
 button.onclick=()=>{
  enabled=!enabled;
  if(ctx){ctx.resume().catch(()=>{});master.gain.setTargetAtTime(enabled?.82:0,ctx.currentTime,.025)}
  label();localStorage.rosaAudio=enabled?'on':'off';
 };
 function get(key){
  if(!buffers.has(key))buffers.set(key,fetch('sound19/'+key+'.mp3').then(r=>{
   if(!r.ok)throw Error('clip');return r.arrayBuffer()
  }).then(b=>ctx.decodeAudioData(b)).catch(()=>{buffers.delete(key);return null}));
  return buffers.get(key);
 }
 async function play(key,level,index,voice=false,loop=false,delay=0){
  if(!key||!ctx||ended||(!enabled&&!loop))return;
  const when=ctx.currentTime+delay;
  const buf=await get(key);
  if(!buf||ended||(!loop&&ctx.currentTime-when>.45))return;
  const t=Math.max(ctx.currentTime,when);
  if(!loop){
   if(voice&&t<voiceUntil||!voice&&fxCount>=9||t-(last.get(key)??-10)<.105)return;
   if(voice)voiceUntil=t+Math.min(3,buf.duration);else fxCount++;
   last.set(key,t);
  }
  const src=ctx.createBufferSource(),gain=ctx.createGain();
  src.buffer=buf;src.loop=loop;gain.gain.value=level;
  src.connect(gain);
  if(!loop&&ctx.createStereoPanner){
   const pan=ctx.createStereoPanner();pan.pan.value=index<3?-.22:.22;gain.connect(pan).connect(master);
  }else gain.connect(master);
  src.onended=()=>{if(!loop&&!voice)fxCount--;src.disconnect();gain.disconnect()};
  src.start(t);
 }
 window.startDuelSound=(players,arena)=>{
  try{
   ctx=new (window.AudioContext||window.webkitAudioContext)();
   master=ctx.createGain();master.gain.value=enabled?.82:0;
   master.connect(ctx.createDynamicsCompressor()).connect(ctx.destination);
   ctx.resume().catch(()=>{});
   party=players.map(p=>bank[p.id]);
   play(bank[arena],.24,0,false,true);
   const queue=new Set();
   for(const c of party){
    if(!c)continue;
    queue.add(c.voices[0]);
    for(const [motion,clips] of Object.entries(c.motions))if(/^(atk|skill01)/.test(motion))clips.forEach(k=>k&&queue.add(k));
   }
   for(const c of party)if(c){
    for(const clips of Object.values(c.motions))clips.forEach(k=>k&&queue.add(k));
    c.voices.forEach(k=>queue.add(k));if(c.die)queue.add(c.die);
   }
   const list=[...queue];
   async function warm(){while(list.length&&!ended)await get(list.shift())}
   for(let i=0;i<4;i++)warm();
   play(party[0]?.voices[0],.65,0,true);
   document.addEventListener('visibilitychange',()=>{if(ctx&&!ended)(document.hidden?ctx.suspend():ctx.resume()).catch(()=>{})});
  }catch(e){console.warn('Audio unavailable',e)}
 };
 window.duelAudio=(i,motion,phase,k,duration)=>{
  const c=party[i];if(!c||ended)return;
  if(phase===2){play(c.die,.53,i,true);return}
  const [cast,hit,line]=c.motions[motion.toLowerCase()]||[];
  if(phase===1){play(hit,.18,i);return}
  play(cast,k===0?.28:.37,i);
  if(line)play(line,.69,i,true);
  else if(k===4&&c.voices.length)play(c.voices[(i+1)%c.voices.length],.55,i,true);
 };
 window.endDuelSound=()=>{
  ended=true;
  if(ctx&&master)master.gain.setTargetAtTime(0,ctx.currentTime+.35,.27);
 };
})();
