from pathlib import Path as P
import re,json,shutil,collections
web=P('C:/mon/tower_defense_web')
res=web/'Assets/Resources'
roster=json.loads((res/'offline_character_pool.json').read_text(encoding='utf-8-sig'))['eligibleCharacters']
out=[]
missing=set()
for c in roster:
 p=c['prefab']
 key=P(p).name
 model=P('monster/'+p+'.prefab').read_text(encoding='utf8')
 clips=[]
 for name,path in re.findall(r'- name: (\S+)\s+path: (.+?\.anim)',model):
  src=P(path)
  if not src.exists():
   missing.add(path)
   continue
  dst=res/'Motions'/src.relative_to(src.parts[0])
  dst.parent.mkdir(parents=True,exist_ok=True)
  if not dst.exists():shutil.copyfile(src,dst)
  clips.append(dict(name=name,path=dst.relative_to(res).with_suffix('').as_posix()))
 ai=P('ai/'+key+'.prefab')
 data=ai.read_text(encoding='utf8') if ai.exists() else ''
 block=data.partition('\n  skillList:\n')[2].partition('\n  passiveSkillList:')[0]
 skills=[]
 for s in block.split('  - aniName: ')[1:]:
  row={'aniName':s.splitlines()[0]}
  for k,v in re.findall(r'^    (\w+): ([-+0-9.eE]+)$',s,re.M):
   try:row[k]=float(v)
   except ValueError:pass
  skills.append(row)
 out.append(dict(id=c['id'],clips=clips,skills=skills,party=P('ai/ai/'+key+'_PartyAI.prefab').exists()))
(res/'BattleData.json').write_text(json.dumps(dict(units=out),ensure_ascii=False,indent=1),encoding='utf8')
print('units,party,skills,missing',len(out),sum(x['party'] for x in out),sum(len(x['skills']) for x in out),len(missing))
for prefix in ['atk','skill','skill05','active']:
 print(prefix,sum(any(c['name'].startswith(prefix) for c in x['clips']) for x in out))
print(collections.Counter(len(x['skills']) for x in out),list(missing)[:4])
print([(s['aniName'],s.get('coolTime')) for s in out[0]['skills']])
