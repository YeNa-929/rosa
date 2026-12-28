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
 void Effects(Fighter f,Fighter v,DefenseGame.Skill s,float radius){
  if(s.effects==null)return;
  foreach(var e in s.effects){
   string k=e.kind;
   bool good=k.StartsWith("Buff_")||new[]{"Heal","regeneration","Invincible","Melee_Invincible","Shield","Barrier","Cancel_Debuff","Super_Cleanse","Cleanse","DamageReduce","Penetration","Ignore_Invincible","AggroOff","Taunt","ScaleUp","Immune_P"}.Contains(k);
   var anchor=good?f:v;
   foreach(var t in all.Where(x=>x.hp>0&&x.team==anchor.team&&(x==anchor||(good?(s.useTeamBuff>0||s.usePartyPlayTeambuff>0||k=="Heal"):Vector3.Distance(x.pos,v.pos)<=radius)))){
    float amount=Mathf.Clamp(Mathf.Abs(e.amount),.1f,1);
    void Set(string key){t.states[key]=(Time.time+Mathf.Max(.5f,e.seconds),amount,good);}
    switch(k){
     case "Heal":case "regeneration": t.hp=Mathf.Min(150,t.hp+150*(e.amount>1?e.amount/100:amount));break;
     case "Cancel":case "Cancel2":case "Cancel3":case "Cancel_Debuff":case "Cleanse":case "Super_Cleanse":
      foreach(var key in t.states.Where(pair=>pair.Value.good!=good).Select(pair=>pair.Key).ToArray())t.states.Remove(key);
      if(!good)t.shield=0;break;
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