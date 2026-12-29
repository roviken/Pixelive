import { Client } from "@colyseus/sdk";
import { setTimeout as delay } from "node:timers/promises";
import assert from "node:assert/strict";

const endpoint = "ws://127.0.0.1:" + Number(process.env.PORT || 2567);
const members=[];
async function join(name) {
  const client = new Client(endpoint);
  const room = members.length ? await client.joinById(members[0].room.roomId,{name}) : await client.joinOrCreate("world",{name});
  const lines=[];
  room.onMessage("world",()=>{});
  room.onMessage("snow",()=>{});
  room.onMessage("agentTalk",raw=>lines.push(JSON.parse(raw)));
  const user={room,lines,id:room.sessionId,send:(to,text)=>room.send("agentTalk",{to,text,channel:"system",name:"fake"})};
  members.push(user);
  return user;
}
try {
  const a=await join("Winter"), b=await join("Spring"), c=await join("Summer");
  a.send("","hello");
  await delay(650);
  for(const member of members) {
    assert.equal(member.lines[0].channel,"hall");
    assert.equal(member.lines[0].name,"Winter");
  }
  a.room.send("agentTalk",{to:"",address:b.id,text:"hello Spring",target:"fake"});
  await delay(650);
  for(const member of members) {
    const line=member.lines.pop();
    assert.equal(line.channel,"hall");
    assert.equal(line.address,b.id);
    assert.equal(line.name,"Winter");
    assert.equal(line.target,"Spring");
  }
  a.room.send("agentTalk",{to:"",address:"missing",text:"stale"});
  await delay(650);
  assert.equal(a.lines.pop().channel,"system");
  assert.equal(c.lines.length,1);
  console.log("PASS public addressed speech, trusted target name and stale selection");
  a.send(b.id,"private");
  await delay(650);
  for(const member of [a,b]) assert.equal(member.lines[1].channel,"private");
  assert.equal(c.lines.length,1);
  a.send("missing","secret");
  await delay(250);
  assert.equal(a.lines[2].channel,"system");
  assert.equal(b.lines.length,2);
  assert.equal(c.lines.length,1);
  console.log("PASS hall, direct delivery, bystander isolation and failed recipient");
} finally {
  await Promise.allSettled(members.map(m=>m.room.leave()));
}
