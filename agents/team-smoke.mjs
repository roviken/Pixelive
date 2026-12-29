import { createRequire } from "node:module";
import assert from "node:assert/strict";
import { setTimeout as sleep } from "node:timers/promises";
const {Client}=createRequire(new URL("../server/package.json",import.meta.url))("@colyseus/sdk");
const client=new Client("ws://127.0.0.1:"+Number(process.env.PIXELIVE_LOCAL_PORT || 2628));
const town=await client.joinOrCreate("world",{name:"Tester",actorKind:"human"});
const route=[[-6,-5],[-5,-1],[-1,3],[8.5,9.5]];
let world, lobby, room, state, fired=false;
const lines=[];
town.onMessage("agentTalk",raw=>{ const line=JSON.parse(raw); if(line.from && line.from!==town.sessionId) lines.push(line); });
town.onMessage("world",raw=>world=JSON.parse(raw));
town.onMessage("snow",raw=>lobby=JSON.parse(raw));
town.onMessage("portalSeat",async raw=>{
  room=await client.consumeSeatReservation(JSON.parse(raw));
  room.onMessage("battleEvent",()=>{});
  room.onMessage("battle",raw=>{
    state=JSON.parse(raw);
    const ai=state.players.find(p=>p.actorKind==="agent");
    if(ai && state.snowballs.some(b=>b.ownerId===ai.id)) fired=true;
  });
});
async function until(fn){
  for(let i=0;i<240;i++){if(fn())return;await sleep(100);}
  throw Error("Timed out: "+String(fn));
}
try {
  const self=()=>world?.players.find(p=>p.id===town.sessionId);
  const agent=()=>world?.players.find(p=>p.actorKind==="agent");
  await until(()=>self() && agent());
  console.log("Agent",agent().name,agent().x,agent().y);
  if(process.argv.includes("--social")){
    const say=text=>town.send("agentTalk",{to:"",text:"小雪，"+text});
    const start=agent();
    say("你好");
    await until(()=>lines.some(l=>l.from===agent().id));
    say("好呀");
    await until(()=>lines.length>=3);
    for(let tick=0;tick<140;tick++){
      await sleep(100);
      assert.equal(agent().x,start.x);
      assert.equal(agent().y,start.y);
    }
    console.log("PASS conversation stays still beyond old timeout");
    say("跟我走");
    await until(()=>lines.some(l=>l.text.includes("带路")));
    const initial=agent().x;
    for(let i=0;i<10;i++){ town.send("move","1,0"); await sleep(100); }
    town.send("move","0,0");
    await until(()=>agent().x>initial+2 && Math.hypot(agent().x-self().x,agent().y-self().y)<2);
    say("停一下");
    await until(()=>lines.some(l=>l.text.includes("歇")));
    const stopped=agent().x;
    for(let i=0;i<17;i++){ town.send("move","1,0"); await sleep(100); }
    town.send("move","0,0");
    assert.ok(Math.hypot(agent().x-self().x,agent().y-self().y)>5);
    say("你好");
    const count=lines.length;
    await sleep(1200);
    assert.equal(lines.length,count);
    assert.equal(agent().x,stopped);
    console.log("PASS greeting, follow, stop, distance limit");
  }
  await until(()=>{
    const p=self();
    if(p.inReadyZone) return true;
    const [x,y]=route[0]??[9,9];
    if(Math.hypot(x-p.x,y-p.y)<0.45) route.shift();
    const step=d=>Math.abs(d)<0.2?0:Math.sign(d);
    town.send("move",[step(x-p.x),step(y-p.y)].join(","));
  });
  town.send("move","0,0");
  town.send("snow","create");
  await until(()=>lobby?.available?.some(p=>p.id===agent().id));
  town.send("snow","invite:"+agent().id);
  await until(()=>lobby?.members?.length===2);
  console.log("Accepted invitation");
  town.send("snow","start");
  await until(()=>state?.phase==="playing");
  const ai=state.players.find(p=>p.actorKind==="agent");
  assert.equal(ai.side,state.players.find(p=>p.id===room.sessionId).side);
  assert.equal(state.players.filter(p=>p.side===ai.side).length,3);
  await until(()=>fired);
  console.log("PASS Xiaoxue joins team and throws a snowball");
} finally {
  await room?.leave();
  await town.leave();
}
