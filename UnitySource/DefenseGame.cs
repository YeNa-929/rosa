using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Scripting;

public class DefenseGame : MonoBehaviour
{
    [Serializable] public class Clip { public string name,path; }
    [Serializable] public class Fx {public string path;public int role;}
    [Serializable] public class Effect {public string kind; public float amount,seconds; public int target;}
    [Serializable] public class Skill {
        public string aniName;
        public Effect[] effects; public Fx[] fx;
        public float moveToTarget,moveToTargetPivotX,moveToTargetPivotZ,moveSpeed,moveStartFrame,moveEndFrame;
        public float useTeamBuff,usePartyPlayTeambuff;
        public float skillIndex,range,range_pvp,multiTargetRange,multiTargetRange_pvp,
            damageMul,coolTime,firstHitFrame,hitInterval,maxHitCount,projectile;
    }
    [Serializable] public class Unit { public int id; public float atkScale,defScale,hpScale; public Clip[] clips; public Skill[] skills; }
    [Serializable] class Data { public Unit[] units; }
    [Serializable] class Character { public int id; public string prefab; }
    [Serializable] class Pool { public Character[] eligibleCharacters; }
    Unit[] units;
    Character[] pool;
    GameObject lineup;
    public GameObject[] guildRoots,roundRoots;

    void Awake(){
        units=JsonUtility.FromJson<Data>(Resources.Load<TextAsset>("BattleData").text).units;
        pool=JsonUtility.FromJson<Pool>(Resources.Load<TextAsset>("offline_character_pool").text).eligibleCharacters;
    }

    [Preserve] public void SetTeams(string csv){
        var parts=csv.Split('|'); var ids=parts[0].Split(',').Select(s=>int.TryParse(s,out int n)?n:-1).ToArray();
        if(ids.Length!=6 || ids.Take(3).Distinct().Count()!=3 || ids.Skip(3).Distinct().Count()!=3 ||
           ids.Any(id=>!pool.Any(c=>c.id==id)))return;
        bool round=parts.Length>2&&parts[2]=="round";
        foreach(var obj in guildRoots)obj.SetActive(!round);
        foreach(var obj in roundRoots)obj.SetActive(round);
        Duel.Round=round;
        float startX=round?4.45f:5.3f,startZ=round?2.85f:3.45f;
        var next=new GameObject("Teams");
        next.SetActive(false);
        var fighters=new Duel.Fighter[6];
        try{
            for(int i=0;i<6;i++){
                var c=pool.First(p=>p.id==ids[i]);
                var u=units.First(p=>p.id==c.id);
                int side=i<3?1:-1;
                var obj=Instantiate(Resources.Load<GameObject>("Units/"+c.prefab),
                    Duel.Inside(new Vector3(-startX*side,Duel.FloorY,i%3==1?startZ:i%3==2?-startZ:0)),
                    Quaternion.Euler(0,side*90,0),next.transform);
                var anim=obj.GetComponentInChildren<Animation>(true);
                if(!anim)anim=obj.AddComponent<Animation>();
                foreach(var link in u.clips){
                    var clip=Resources.Load<AnimationClip>(link.path);
                    if(!clip)throw new Exception(link.path);
                    anim.AddClip(clip,link.name);
                }
                var bounds=obj.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if(bounds.Length>0){
                    var b=bounds[0].bounds;
                    foreach(var mesh in bounds)b.Encapsulate(mesh.bounds);
                    if(b.size.y>.001f)obj.transform.localScale*=2.56f/b.size.y;
                }
                fighters[i]=new Duel.Fighter{t=obj.transform,team=i/3,slot=parts.Length>1&&parts[1].Length>i?parts[1][i]-48:i%4,anim=anim,data=u};
            }
        }catch{Destroy(next);throw;}
        if(lineup)Destroy(lineup);
        lineup=next;
        next.SetActive(true);
        (GetComponent<Duel>()??gameObject.AddComponent<Duel>()).Init(fighters);
    }
}

