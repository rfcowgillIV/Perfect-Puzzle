using System;using System.Linq;using System.Collections.Generic;using PerfectPuzzle.Cases;using PerfectPuzzle.Runtime;using UnityEngine;
static class P{static void Main(){
 string[] cast={"porter","bursar","fellow","cook","verger","student"};
 var T=new (string,string[])[]{("before_six",new[]{"bursar","fellow"}),("top_shelf",new[]{"bursar","cook"}),("keys",new[]{"fellow","cook"}),("ink",new[]{"porter","bursar"}),("flour",new[]{"porter","fellow"}),("second_box",new[]{"porter","cook"}),("limp",new[]{"fellow"}),("second_box_still_full",new string[0])};
 var box=new CaseDefinition{caseId="case06",title="t",teaches="t",hintLadder=new[]{"a","b","c"},secondsBeforeHintOffered=180,isIngredientBox=true};
 box.clues=T.Select(t=>new Clue{name=t.Item1,clueId=t.Item1,title=t.Item1,description="d",foundWhere="w",eliminates=t.Item2,required=true}).ToArray();
 box.puzzle=new DeductionPuzzle{question="q",suspects=cast.Select(c=>new Suspect{name=c,suspectId=c,displayName="The "+c,facts="f"}).ToArray(),correctSuspectId="",wrongAnswerResponses=cast.Select(c=>new WrongAnswerResponse{suspectId=c,response="r"}).ToArray()};
 var tray=T.Take(7).Select(t=>t.Item1).ToArray();var said=new Dictionary<string,(int,string)>();var raw=new Dictionary<string,int>();int n=0;
 foreach(var goal in new[]{true,false})foreach(var size in new[]{3,4,6})for(int a=0;a<7;a++)for(int b=0;b<7;b++)for(int c=0;c<7;c++){if(a==b||b==c||a==c)continue;var tri=new[]{tray[a],tray[b],tray[c]};
  foreach(var who in cast.Take(size))foreach(var h in new[]{null,tri[0],tri[1],tri[2]})foreach(var pr in h==null?new[]{false}:new[]{true,false})foreach(var (r,e) in new[]{(1,0),(3,1),(3,2)}){
   n++;var ch=new CaseAssembler.Choices{HasGoal=goal,CastSize=size,ClueIds=tri.ToList(),CulpritId=who,HerringClueId=h,PlantProof=pr,Rounds=r,EarnedClues=e};
   var p=CaseAssembler.Assemble(box,ch,"second_box_still_full").Validate();string s=AhaVoice.Judge(p);string k=s.Contains("tidy word")||s.Contains("<")?"!! "+System.Text.RegularExpressions.Regex.Replace(s.Substring(s.IndexOf('<')<0?0:s.IndexOf('<')),"'[^']*'","'X'"):s.Substring(0,Math.Min(60,s.Length)).Replace("\n"," ");
   if(k.Contains("still fit"))k="(names) still fit";
   said[k]=said.TryGetValue(k,out var o)?(o.Item1+1,o.Item2):(1,$"{size} {string.Join("+",tri)} {who} lie={h} proof={pr} r={r}/{e}");}}
 Console.WriteLine(n+" puzzles");foreach(var x in said.OrderByDescending(x=>x.Value.Item1))Console.WriteLine($"{x.Value.Item1,7}  {x.Key}   e.g. {x.Value.Item2}");}}
