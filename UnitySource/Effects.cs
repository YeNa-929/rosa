using UnityEngine;
using System.Linq;
using System.Runtime.InteropServices;
public partial class Duel {
 [System.Serializable] class Status {
  public int active; public int[] cd;public string flags;
  public Status(Fighter f){
   active=f.hp>0?f.active:0;
   cd=f.cd.Skip(1).Select(t=>Mathf.Max(0,Mathf.CeilToInt(t-Time.time))).ToArray();
   flags=string.Join(",",f.states.Keys.Where(k=>f.Mod(k)>0));
  }
 }
 static bool IsHeal(string kind)=>kind=="Heal"||kind=="Cure"||kind=="regeneration"||kind=="heal4";
 static bool HasHeal(DefenseGame.Skill skill)=>skill.effects!=null&&skill.effects.Any(e=>IsHeal(e.kind));
 System.Collections.IEnumerator HealTeam(int team, DefenseGame.Effect e){
  float interval=e.kind=="heal4" ? .5f : 1f;
  int ticks=Mathf.Max(1,Mathf.RoundToInt(e.seconds/interval));
  float step=150f*Mathf.Clamp01(e.amount/100f)/ticks;
  for(int i=0;i<ticks;i++){
   if(i>0)yield return new WaitForSeconds(interval);
   foreach(var t in all){
    if(t.team!=team||t.hp<=0||t.hp>=150f)continue;
    t.hp=Mathf.Min(150f,t.hp+step);
    t.states["healing"]=(Time.time+.48f,1f,true);
   }
  }
 }
 void StatusVisual(Fighter t,string name,float seconds){
  var prefab=Resources.Load<GameObject>("Effects/1 project/prefab09/common_buff/debuff_"+name);
  if(!prefab)return;
  if(t.visuals.TryGetValue(name,out var old)&&old)Destroy(old);
  bool head=name=="stun"||name=="fear"||name=="confusion"||name=="all_panic";
  var go=Instantiate(prefab,t.pos+Vector3.up*(head?2.65f:0f),Quaternion.identity);
  go.transform.SetParent(t.t,true);
  t.visuals[name]=go;
  float duration=Mathf.Max(.5f,seconds);
  var block=new MaterialPropertyBlock();
  foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
   r.GetPropertyBlock(block);
   block.SetFloat("_FxBirth",Time.timeSinceLevelLoad);
   block.SetFloat("_FxLife",duration);
   r.SetPropertyBlock(block);
  }
  go.SetActive(true);
  foreach(var a in go.GetComponentsInChildren<Animation>())if(a.clip&&!a.isPlaying)a.Play();
  foreach(var ps in go.GetComponentsInChildren<ParticleSystem>())ps.Play(false);
  Destroy(go,duration);
 }
 static void ClearVisuals(Fighter t){
  foreach(var go in t.visuals.Values)if(go)Destroy(go);
  t.visuals.Clear();
 }
 void Effects(Fighter f,Fighter v,DefenseGame.Skill s,float radius){
  if(s.effects==null)return;
  foreach(var e in s.effects){
   string k=e.kind;
   if(IsHeal(k)){StartCoroutine(HealTeam(f.team,e));continue;}
   bool good=k.StartsWith("Buff_")||new[]{"Invincible","Melee_Invincible","Shield","Barrier","Cancel_Debuff","Super_Cleanse","Cleanse","DamageReduce","Penetration","Ignore_Invincible","AggroOff","Taunt","ScaleUp","Immune_P"}.Contains(k);
   var anchor=good?f:v;
   foreach(var t in all.Where(x=>x.hp>0&&x.team==anchor.team&&(x==anchor||(good?(s.useTeamBuff>0||s.usePartyPlayTeambuff>0):Vector3.Distance(x.pos,v.pos)<=radius)))){
    float amount=Mathf.Clamp(Mathf.Abs(e.amount),.1f,1);
    void Set(string key){t.states[key]=(Time.time+Mathf.Max(.5f,e.seconds),amount,good);}
    switch(k){
     case "Stun":case "Fear":case "Confusion":case "All_Panic":case "Imprison":case "pause":
      StatusVisual(t,k.ToLowerInvariant(),e.seconds);break;
    }
    switch(k){
     case "Cancel":case "Cancel2":case "Cancel3":case "Cancel_Debuff":case "Cleanse":case "Super_Cleanse":
      foreach(var key in t.states.Where(pair=>pair.Value.good!=good).Select(pair=>pair.Key).ToArray())t.states.Remove(key);
      if(good)ClearVisuals(t);else t.shield=0;break;
     case "Buff_All":case "ScaleUp":Set("atk");Set("def");break;
     case "Debuff_All":case "ScaleDown":Set("weak");Set("break");break;
     case "Buff_Atk":case "Buff_Atk_AtkSpeed":case "Buff_Damage":Set("atk");break;
     case "Buff_Def":case "DamageReduce":Set("def");break;
     case "Debuff_Def":Set("break");break;
     case "Debuff_Atk":case "DeBuff_Damage":case "Blind":Set("weak");break;
     case "Stun":case "Fright":case "Petrification":case "Imprison":case "pause":Set("stun");break;
     case "Snare":Set("root");break;
     case "Debuff_MoveSpeed":case "lazy":Set("slow");break;
     case "Silence":Set("silence");break;
     case "Taunt":Set("taunt");break;
     case "AggroOff":Set("hide");break;
     case "Invincible":case "Melee_Invincible":Set("immune");break;
     case "Penetration":case "Ignore_Invincible":Set("pierce");break;
     case "Shield":case "Barrier":t.shield=15*amount;Set("shield");break;
     default:continue;
    }
   }
  }
 }
}
