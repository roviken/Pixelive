import { Client } from "@colyseus/sdk";
import assert from "node:assert/strict";
import {setTimeout as delay} from "node:timers/promises";
const endpoint = process.env.ENDPOINT || "ws://127.0.0.1:2567";
const rooms = [];
async function connect(name) {
  const r = await new Client(endpoint).joinOrCreate("world",{name});
  rooms.push(r);
  r.onMessage("world",json=>r.snapshot=JSON.parse(json).players);
  return r;
}
async function until(ok) {
  for(let i=0;i<60;i++){if(ok())return;await delay(50);}
  throw Error("timeout: "+ok);
}
try {
  const a=await connect("Alice"), b=await connect("Bob");
  assert.equal(a.roomId,b.roomId);
  await until(()=>rooms.every(r=>r.snapshot?.length===2));
  const x=(r,id)=>r.snapshot.find(p=>p.id===id).x;
  const ax=x(b,a.sessionId), bx=x(a,b.sessionId);
  a.send("move","1,0"); b.send("move","-1,0");
  await until(()=>x(b,a.sessionId)>ax && x(a,b.sessionId)<bx);
  await delay(500);
  const stopped=x(b,a.sessionId);
  a.send("move","999,0");
  await delay(150);
  assert.equal(x(b,a.sessionId),stopped);
  await rooms.pop().leave();
  await until(()=>a.snapshot.length===1 && a.snapshot[0].id===a.sessionId);
  console.log("PASS",a.roomId,"movement, expiry, invalid input, cleanup");
} finally {await Promise.all(rooms.map(r=>r.leave()));}
