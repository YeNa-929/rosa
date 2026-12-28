from pathlib import Path as P
import re,subprocess,shutil
root=P('C:/mon/analysis/combined_project/ExportedProject/Assets')
idx={}
for line in subprocess.check_output(['rg','--no-heading','--no-line-number','-g','*.meta','^guid: ','.'],cwd=root).decode('utf8').splitlines():
 p,g=line.split(':guid: ')
 idx[g.strip()]=P(p[:-5])
todo=[P('BG/unity/PvP/Team_PVP_A02.unity')]
done=set()
while todo:
 p=todo.pop()
 if p in done or p.suffix in ['.cs','.dll']:continue
 done.add(p)
 d=P('Assets/Arena')/p
 d.parent.mkdir(parents=True,exist_ok=True)
 for ext in ['', '.meta']:
  shutil.copyfile(str(root/p)+ext,str(d)+ext)
 if p.suffix.lower() in ['.unity','.asset','.mat','.prefab','.controller']:
  todo.extend(idx[g] for g in re.findall('guid: ([a-f0-9]{32})',(root/p).read_text(errors='ignore')) if g in idx)
print(len(done))
