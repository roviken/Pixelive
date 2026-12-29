import { test } from "node:test";
import assert from "node:assert/strict";
import { Conversation } from "./conversation.mjs";

const me={x:0,y:0};
const player={id:"a",x:2,y:0};
test("conversation stays put, even after the former timeout",()=>{
  const c=new Conversation();
  c.greet("a",0,false);
  c.reply("a","你好",1000);
  for(const text of ["好的","北门在哪里？","好呀","不要跟着我","嗯"]){
    c.reply("a",text,2000);
    assert.equal(c.intent,"talk");
    assert.equal(c.update([player],me,90000),player);
  }
  c.reply("b","跟我走",95000);
  assert.equal(c.partner,"a");
  assert.equal(c.intent,"talk");
});
test("explicit movement and ending the conversation",()=>{
  const c=new Conversation();
  c.reply("a","跟我走",0);
  assert.equal(c.intent,"follow");
  c.reply("a","停一下",10);
  assert.equal(c.intent,"talk");
  c.reply("a","带我去北门",20);
  assert.equal(c.intent,"gate");
  c.reply("a","再见",30);
  c.update([player],me,3000);
  assert.equal(c.partner,"");
});
test("leaving range or disconnecting releases attention",()=>{
  const c=new Conversation();
  c.reply("a","你好",0);
  c.update([{...player,x:7}],me,1000);
  assert.equal(c.partner,"a");
  c.update([{...player,x:7}],me,5100);
  assert.equal(c.partner,"");
  c.reply("a","你好",6000);
  c.update([],me,6100);
  assert.equal(c.partner,"");
});

test("understanding, capabilities and follow-up stay distinct",()=>{
  const c=new Conversation();
  assert.match(c.reply("a","你为啥听不懂",0),/小镇/);
  assert.match(c.reply("a","你对会什么？",1000),/散步/);
  assert.match(c.reply("a","比如呢？",2000),/跟我走/);
  assert.equal(c.intent,"talk");
  assert.match(c.reply("a","你都会什么？",3000),/雪球/);
  assert.match(c.reply("a","怎么组队？",4000),/创建队伍/);
  const responses = ["甲","乙","丙"].map((message,i)=>c.reply("a",message,5000+i));
  assert.equal(new Set(responses).size,3);
});

test("respects a refusal and follows a short story",()=>{
  const c=new Conversation();
  assert.match(c.reply("a","不想打雪球",10),/歇/);
  assert.match(c.reply("a","又输了",20),/几分/);
  assert.match(c.reply("a","两分",30),/可惜/);
  assert.equal(c.intent,"talk");
});
test("model prompt keeps short context isolated and rejects stale or repeated output",async()=>{
  const {Dialogue}=await import("./dialogue.mjs");
  const d=new Dialogue();
  const ok=()=>true;
  const ask=(id,text,response,valid=ok)=>d.answer(id,text,"local",response,valid);
  assert.equal(await ask("a","上轮我输给了蓝队",async()=>"差几分呀？"),"差几分呀？");
  assert.equal(await ask("a","两分",async p=>p.includes("上轮我输给了蓝队")?"差几分呀？":"bad"),"local");
  assert.equal(await ask("b","在干嘛",async p=>p.includes("上轮我输给了蓝队")?"bad":"看灯呢"),"看灯呢");
  assert.equal(await ask("b","还有呢",async()=>"迟到",()=>false),"local");
  assert.equal(await ask("b","123456789",async()=>"bad"),"local");
});
