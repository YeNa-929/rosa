import {DurableObject} from "cloudflare:workers";
import roster from "./WebSite/characters.json";
const valid=new Set(roster.characters.map(c=>c.id));
const origin="https://yena-929.github.io";
const headers={"Access-Control-Allow-Origin":origin,"Access-Control-Allow-Methods":"GET, POST, OPTIONS","Access-Control-Allow-Headers":"Content-Type","Cache-Control":"no-store"};
export class Decks extends DurableObject{
 async fetch(req){
  const db=this.ctx.storage.sql;
  if(new URL(req.url).pathname==='/posts')return board(req,db);
  db.exec("CREATE TABLE IF NOT EXISTS decks(owner TEXT PRIMARY KEY, payload TEXT, updated INTEGER)");
  if(req.method==="GET")return Response.json(db.exec("SELECT payload,updated FROM decks ORDER BY updated DESC LIMIT 200").toArray().map(r=>({...JSON.parse(r.payload),revision:r.updated})),{headers});
  const body=await req.json();
  if(new URL(req.url).pathname==='/result'){
   const {revision,match,result}=body;
   const reply=(data,status=200)=>Response.json(data,{headers,status});
   if(!Number.isSafeInteger(revision)||![1,2].includes(result)||typeof match!=='string'||!/^[a-f0-9-]{36}$/.test(match))return reply(null,400);
   db.exec("CREATE TABLE IF NOT EXISTS results(matchId TEXT PRIMARY KEY, revision INTEGER)");
   const row=db.exec("SELECT owner,payload FROM decks WHERE updated=?",revision).toArray()[0];
   if(!row)return reply(null,409);
   const deck=JSON.parse(row.payload);
   const field=result===1?'losses':'wins';
   if(!db.exec("SELECT 1 FROM results WHERE matchId=?",match).toArray().length){
    deck[field]=(deck[field]||0)+1;
    db.exec("INSERT INTO results VALUES(?,?)",match,revision);
    db.exec("UPDATE decks SET payload=? WHERE owner=?",JSON.stringify(deck),row.owner);
   }
   return reply({wins:deck.wins||0,losses:deck.losses||0});
  }
  const {name,ids,order,key}=body;
  if(new URL(req.url).pathname==='/mine'){
   if(typeof key!=="string"||!/^[a-f0-9-]{36}$/.test(key))return Response.json(null,{headers});
   const mine=db.exec("SELECT payload,updated FROM decks WHERE substr(owner,1,36)=? ORDER BY updated DESC",key).toArray().map(r=>({...JSON.parse(r.payload),revision:r.updated}));
   return Response.json(body.all===true?mine:(mine[0]||null),{headers});
  }
  if(typeof name!=="string"||!name.trim()||name.length>16||!Array.isArray(ids)||ids.length!==3||new Set(ids).size!==3||!ids.every(id=>valid.has(id))||typeof order!=="string"||!/^[0-3]{3}$/.test(order)||typeof key!=="string"||!/^[a-f0-9-]{36}$/.test(key))return new Response(null,{status:400,headers});
  const now=Math.max(Date.now(),(db.exec("SELECT MAX(updated) AS last FROM decks").toArray()[0].last||0)+1);
  const label=name.trim().normalize('NFC');
  const previous=db.exec("SELECT owner,payload,updated FROM decks WHERE substr(owner,1,36)=?",key).toArray().find(r=>JSON.parse(r.payload).name.normalize('NFC')===label);
  if(previous&&previous.updated>now-5000)return new Response(null,{status:429,headers});
  const owner=previous?.owner??(key+":"+crypto.randomUUID());
  db.exec("INSERT OR REPLACE INTO decks VALUES(?,?,?)",owner,JSON.stringify({name:label,ids,order}),now);
  db.exec("DELETE FROM decks WHERE owner IN (SELECT owner FROM decks ORDER BY updated DESC LIMIT -1 OFFSET 200)");
  db.exec("CREATE TABLE IF NOT EXISTS results(matchId TEXT PRIMARY KEY, revision INTEGER)");
  db.exec("DELETE FROM results WHERE revision NOT IN (SELECT updated FROM decks)");
  return Response.json({ok:true,revision:now,replaced:!!previous},{headers});
 }
}
export default {async fetch(req,env){
 if(req.method==="OPTIONS")return new Response(null,{headers});
 if(req.method!=="GET"&&(req.method!=="POST"||req.headers.get("Origin")!==origin||Number(req.headers.get("Content-Length")??9999)>(new URL(req.url).pathname==="/posts"?690000:512)))return new Response(null,{status:403,headers});
 return env.DECKS.get(env.DECKS.idFromName("arena")).fetch(req);
}};

async function board(req,db){
 const reply=(data,status=200)=>Response.json(data,{headers,status});
 db.exec("CREATE TABLE IF NOT EXISTS posts(id INTEGER PRIMARY KEY AUTOINCREMENT,title TEXT,body TEXT,photo TEXT,salt TEXT,pin TEXT,stamp INTEGER,failed INTEGER DEFAULT 0,locked INTEGER DEFAULT 0)");
 const id=Number(new URL(req.url).searchParams.get('id'));
 if(req.method==='GET'){
  if(id)return reply(db.exec("SELECT title,body,photo FROM posts WHERE id=?",id).toArray()[0]||null);
  return reply(db.exec("SELECT id,title,stamp,length(photo)>0 as attached FROM posts ORDER BY id DESC LIMIT 100").toArray());
 }
 const d=await req.json();
 if(typeof d.pin!=='string'||!/^\d{4}$/.test(d.pin))return reply({},400);
 const now=Date.now();
 const encoder=new TextEncoder();
 async function digest(salt){
  const key=await crypto.subtle.importKey('raw',encoder.encode(d.pin),'PBKDF2',false,['deriveBits']);
  return btoa(String.fromCharCode(...new Uint8Array(await crypto.subtle.deriveBits({name:'PBKDF2',hash:'SHA-256',salt:encoder.encode(salt),iterations:25000},key,256))));
 }
 if(id){
  const row=db.exec("SELECT salt,pin,locked FROM posts WHERE id=?",id).toArray()[0];
  if(!row||row.locked>now)return reply({},429);
  if(row.pin!==await digest(row.salt)){
   db.exec("UPDATE posts SET failed=(failed+1)%5,locked=CASE WHEN failed>=4 THEN ? ELSE 0 END WHERE id=?",now+600000,id);
   return reply({},403);
  }
  db.exec("DELETE FROM posts WHERE id=?",id);
  return reply({ok:true});
 }
 const {title,body,photo=''}=d;
 if(typeof title!=='string'||!title.trim()||title.length>70||typeof body!=='string'||!body.trim()||body.length>2000||typeof photo!=='string'||photo.length>666668||(photo&&(!photo.startsWith('/9j/')||atob(photo).length>500000)))return reply({},400);
 const salt=crypto.randomUUID(),pin=await digest(salt);
 if(db.exec('SELECT 1 FROM posts WHERE stamp>? LIMIT 1',now-10000).toArray().length)return reply({},429);
 db.exec('INSERT INTO posts(title,body,photo,salt,pin,stamp) VALUES(?,?,?,?,?,?)',title.trim(),body.trim(),photo,salt,pin,now);
 return reply({ok:true});
}
