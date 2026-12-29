import profile from "./xiaoxue.json" with {type:"json"};
import { Dialogue } from "./dialogue.mjs";
import { Conversation } from "./conversation.mjs";
import { createRequire } from "node:module";
import { resolvePosition } from "../server/dist/plaza.js";
import { resolveArenaPosition, snowballHitsObstacle } from "../server/dist/arena.js";
import { ARENA_CONFIG as map } from "../server/dist/arena_config.js";
import { generate, readKey } from "./gemini.mjs";

const { Client } = createRequire(new URL("../server/package.json", import.meta.url))("@colyseus/sdk");
const dialogue = new Dialogue();
const modelChat = process.argv.includes("--model-chat");
const rules = process.argv.includes("--rules");
const key = rules ? "" : await readKey();
if (!rules && !key) throw Error("Missing Gemini key. Use --rules for offline play.");
const port = Number(process.env.PIXELIVE_LOCAL_PORT || 2628);
const client = new Client("ws://127.0.0.1:" + port);
const town = await client.joinOrCreate("world", { name:profile.name, roleId:profile.roleId, actorKind:"agent" });
console.log("Xiaoxue online", town.roomId, rules ? "rules" : "Gemini");
const dist = (a,b) => Math.hypot(a.x-b.x,a.y-b.y);
const point = (x,y) => ({x,y});
const gate = point(8.5,9.5);
const plaza = point(-2,-2);
let mode = "", battle, joining = false, nextMove = 0, goal = "WANDER", tactic = profile.battleStyle;
let budget = key ? (process.argv.includes("--once") ? 1 : 4) : 0;
let pending = false, nextDecision = 0, revision = 0, lastMove = "", lastSent = 0;
let solo = process.argv.includes("--ffa");

// Movement decisions use numeric summaries only. Model dialogue requires explicit opt-in.
async function think(summary, choices, context) {
  if (!budget || pending || Date.now() < nextDecision) return;
  budget--;
  pending = true;
  const version = revision;
  nextDecision = Date.now()+45000;
  try {
    const reply = await generate(key, profile.temperament + " " +
      context + " " + JSON.stringify(summary) + ". Choose exactly one word: " + choices.join(", "));
    const action = reply.trim().toUpperCase();
    if (version !== revision) return;
    if (!choices.includes(action)) { console.warn("Ignored invalid model decision"); return; }
    if (battle) tactic = action;
    else { goal = action; destination = null; }
    console.log("Gemini decision:",action);
  } catch (error) {
    const reason = /^Gemini HTTP [0-9]+$/.test(error.message) ? error.message : error.cause?.code ?? error.name;
    console.warn("Gemini unavailable:",reason,"Using local navigation and tactics.");
  } finally { pending = false; }
}

// Grid search using the same collision functions as the server. Check edges too.
function clear(a,b,resolve) {
  const n=Math.ceil(dist(a,b)*5);
  for(let i=1;i<=n;i++){
    const x=a.x+(b.x-a.x)*i/n,y=a.y+(b.y-a.y)*i/n;
    if(dist(resolve(x,y),{x,y})>0.001) return false;
  }
  return true;
}
function waypoint(self,target,resolve) {
  if(clear(self,target,resolve)) return target;
  const open=[self],seen=new Set();
  for(let i=0;i<open.length && i<1500;i++){
    const p=open[i];
    if(i && clear(p,target,resolve)) return p.first;
    for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){
      const q=point(p.x+dx,p.y+dy),k=Math.round(q.x)+":"+Math.round(q.y);
      if(seen.has(k)||!clear(p,q,resolve)) continue;
      seen.add(k);
      open.push({...q,first:p.first||q});
    }
  }
  return self;
}
function move(room,self,target,resolve) {
  const p=waypoint(self,target,resolve);
  const step=d=>Math.abs(d)<0.28?0:Math.sign(d);
  const cmd=step(p.x-self.x)+","+step(p.y-self.y);
  if(cmd!==lastMove || Date.now()-lastSent>200){
    room.send("move",cmd);
    lastMove=cmd; lastSent=Date.now();
  }
}
const stops=[plaza,point(-6,3),point(-3,7),point(-6,-6),point(3,5),gate,point(6,-1)];
const favorites=profile.favoritePlaces.map(k=>({tree:plaza,post:stops[2],gate})[k]).filter(Boolean);
const chat=new Conversation();
const random=(lo,hi)=>lo+Math.random()*(hi-lo);
let destination=null,restUntil=0,rerouteAt=0,stepBreak=0,stepAgain=0;
let lastSpeech=0,chatTurn=0;
function say(to,text,address=""){
  const turn=++chatTurn;
  const typing=Math.min(profile.maxResponseMs ?? 2600, random(...profile.responseMs) + text.length * (profile.typingMsPerChar ?? 55));
  lastSpeech=Date.now()+typing;
  setTimeout(()=>{
    if(turn===chatTurn && !battle && !joining) town.send("agentTalk",{to,text,address});
  },typing);
}
function pauseWalk(){
  revision++;
  destination=null;
  goal="WANDER";
  town.send("move","0,0");
  lastMove="0,0";
  lastSent=Date.now();
}
town.onMessage("agentTalk",async raw=>{
  if(battle || joining) return;
  const {from,text,channel,address}=JSON.parse(raw);
  if(!from || channel==="system" || from===town.sessionId) return;
  const hall=channel==="hall";
  if(address && address!==town.sessionId) return;
  const addressed=address===town.sessionId || text.includes(profile.name);
  if(hall && !addressed && (chat.partner!==from || !/^(你好|嗨|哈喽|在吗|在干嘛|一起打雪球|再见|拜拜|跟我走|停一下|去北门|好呀|组队)/.test(text))) return;
  const target=hall?"":from;
  if(mode || solo) return say(target,"我在等开赛呢。",hall?from:"");
  const plain=text.replace(/^@/u,"");
  const message=(plain.startsWith(profile.name) ? plain.slice(profile.name.length).replace(/^[，,：: ]+/u,"") : text) || "在吗";
  let reply=chat.reply(from,message,Date.now());
  if(chat.partner===from) pauseWalk();
  if(modelChat && budget>0 && hall && address===town.sessionId && chat.partner===from &&
     chat.intent==="talk" && !/跟|走|停|等我|带路|邀请|组队|北门|你是谁|真人|机器人|AI/i.test(message)){
    const turn=++chatTurn;
    const current=()=>turn===chatTurn && !battle && !joining && !mode && chat.partner===from;
    reply=await dialogue.answer(from,message,reply,prompt=>{
      budget--;
      return generate(key,prompt,4500);
    },current);
    if(!current()) return;
    if(chat.last?.id===from) chat.last.response=reply;
  }
  say(target,reply,hall?from:"");
});
function stroll(me,players,near) {
  const now=Date.now();
  const friend=chat.update(players,me,now);
  if(chat.partner){
    if(!friend || now<lastSpeech) return me;
    if(chat.intent==="follow") return dist(me,friend)>profile.followDistance?friend:me;
    if(chat.intent==="gate") return dist(me,friend)>profile.guideWaitDistance || me.inReadyZone?me:gate;
    return me;
  }
  // Behave like a regular player strolling the town unless autoGreet is explicitly enabled.
  if(profile.autoGreet){
    const visitor=near.find(p=>dist(me,p)<profile.greetDistance &&
      now-(chat.met.get(p.id)??0)>profile.greetCooldownMs);
    if(visitor && now>lastSpeech+6000){
      pauseWalk();
      say("",chat.greet(visitor.id,now,me.inReadyZone));
      return me;
    }
  }
  if(now<restUntil || now<stepAgain) return me;
  if(!destination || now>rerouteAt){
    const options=[...stops,...favorites].filter(p=>dist(me,p)>3);
    const jitter=profile.wanderJitter ?? 0.85;
    const rawDest=goal==="MEET" && near.length?point(near[0].x,near[0].y):
      goal==="GATE"?gate:goal==="PLAZA"?plaza:options[Math.floor(Math.random()*options.length)];
    destination=goal==="WANDER"
      ? resolvePosition(rawDest.x+random(-jitter,jitter), rawDest.y+random(-jitter,jitter))
      : rawDest;
    goal="WANDER";
    rerouteAt=now+random(11000,17000);
    stepBreak=now+random(2400,6200);
  }
  if(dist(me,destination)<0.75){
    destination=null; restUntil=now+random(...profile.restMs); return me;
  }
  if(now>stepBreak){
    stepAgain=now+random(400,1050); stepBreak=now+random(2500,5100); return me;
  }
  return destination;
}
town.onMessage("snow",raw=>{
  const state=JSON.parse(raw);
  if(state.state!==mode) {
    mode=state.state; revision++; chat.reset(); chatTurn++;
    console.log("Lobby:",mode||"idle");
    if(mode==="invite") town.send("snow","accept");
    if(mode==="party") solo=false;
  }
});
town.onMessage("world",raw=>{
  if(battle || joining || Date.now()<nextMove) return;
  nextMove=Date.now()+100;
  const {players}=JSON.parse(raw);
  const me=players.find(p=>p.id===town.sessionId);
  if(!me) return;
  const near=players.filter(p=>p.actorKind==="human" && dist(me,p)<8).sort((a,b)=>dist(me,a)-dist(me,b));
  if(!modelChat && !mode && !solo && !chat.partner) void think({nearby:near.length,atGate:me.inReadyZone},
    near.length?["MEET","GATE","PLAZA"]:["GATE","PLAZA"],
    "GATE is the arena entrance, PLAZA is the holiday tree. Prefer GATE when alone.");
  if(solo && !mode && me.inReadyZone){
    solo=false; town.send("snow","ffa");
  }
  const target=mode || solo ? gate : stroll(me,players,near);
  move(town,me,target,resolvePosition);
});
town.onMessage("portalSeat",async raw=>{
  if(joining||battle) return;
  joining=true;
  town.send("move","0,0");
  try {
    const room=await client.consumeSeatReservation(JSON.parse(raw));
    battle=room; revision++; nextDecision=0; tactic=profile.battleStyle;
    let nextShot=0,playing=false,finished=false;
    room.onLeave(()=>{ battle=null; revision++; nextDecision=0; console.log("Returned to town"); });
    room.onMessage("battleEvent",()=>{});
    room.onMessage("battle",raw=>{
      const state=JSON.parse(raw);
      if(state.phase==="results" && !finished){
        finished=true;
        setTimeout(()=>{if(battle===room) void room.leave();},Math.min(7800,state.timeRemainingMs));
      }
      if(state.phase!=="playing" || Date.now()<nextMove) return;
      nextMove=Date.now()+110;
      const me=state.players.find(p=>p.id===room.sessionId);
      if(!me?.alive) return;
      if(!playing){console.log("Playing, side",me.side);playing=true;}
      const enemies=state.players.filter(p=>p.alive && p.id!==me.id && (!me.side||p.side!==me.side))
        .sort((a,b)=>dist(me,a)-dist(me,b));
      const enemy=enemies[0];
      if(!enemy) return;
      const range=dist(me,enemy);
      void think({hp:me.hp,ammo:me.ammo,enemies:enemies.length,range:Math.round(range)},
        ["ATTACK","FLANK","SUPPLY"],"Pick a snowball tactic.");
      const supply=state.powerups?.filter(p=>p.kind==="medkit" && me.hp<me.maxHp || p.kind==="ammo_pack" && !me.ammo || tactic==="SUPPLY")
        .sort((a,b)=>dist(me,a)-dist(me,b))[0];
      const dx=enemy.x-me.x,dy=enemy.y-me.y;
      const visible=clear(me,enemy,(x,y)=>snowballHitsObstacle(x,y,map.snowballRadius,map.obstacles)?point(Infinity,Infinity):point(x,y));
      const sign=Math.sin(Date.now()/1400)>0?1:-1;
      const flank=point(me.x-sign*Math.sign(dy)*2,me.y+sign*Math.sign(dx)*2);
      const strafe=visible && range<(tactic==="FLANK"?9:5) && clear(me,flank,resolveArenaPosition);
      move(room,me,supply || (strafe?flank:enemy),resolveArenaPosition);
      if(visible && range<map.snowballMaxRange && me.ammo && Date.now()>nextShot){
        const jitterRad=((profile.battleAimJitterDeg ?? 4.5)*Math.PI/180)*random(-1,1);
        const cos=Math.cos(jitterRad),sin=Math.sin(jitterRad);
        room.send("throw",{dx:dx*cos-dy*sin,dy:dx*sin+dy*cos});
        nextShot=Date.now()+random(...(profile.battleShotCooldownMs ?? [550,1050]));
      }
    });
  } catch { console.warn("Could not enter battle"); }
  finally { joining=false; }
});
town.onLeave(()=>process.exit(0));
