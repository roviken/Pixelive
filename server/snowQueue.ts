import { matchMaker, type Client } from "@colyseus/core";
import type { PlayerState } from "./plaza.js";

type Group = { members: User[]; since?: number; battle?: string };
type User = { client: Client; town: string; player: PlayerState; group?: Group; invite?: Group; expires?: number };
const users = new Map<string, User>();
const queue = new Set<Group>();
const id = (u: User) => u.client.sessionId;
const idle = (u: User) => !u.group && !u.player.ready;
const team = (g: Group) => g.members.length > 1;
function status(u: User) {
  const g = u.group;
  const invite = u.invite;
  u.client.send("snow", JSON.stringify({
    state: g?.battle ? "loading" : g?.since ? "queue" : g ? "party" : invite ? "invite" : "",
    leader: g?.members[0] === u, members: g?.members.map(m=>m.player.name) ?? [],
    inviter: invite?.members[0]?.player.name,
    available: g && g.members[0]===u && !g.since && !g.battle && g.members.length<3 ?
      [...users.values()].filter(m=>m.town===u.town && idle(m) && !m.invite).map(m=>({id:id(m),name:m.player.actorKind==="agent" ? "[AI] "+m.player.name : m.player.name})) : []
  }));
}
function refresh(town:string) {
  for(const u of users.values()) if(u.town===town) {
    if(u.invite && (!u.invite.members.length || u.invite.since || u.invite.battle || u.invite.members.length>=3)) u.invite=undefined;
    status(u);
  }
}
export function register(client:Client,town:string,player:PlayerState) {
  if(player.actorKind!=="human" && !(player.actorKind==="agent" && process.env.PIXELIVE_LOCAL_AGENT==="1" && process.env.HOST==="127.0.0.1")) return;
  users.set(client.sessionId,{client,town,player});
  refresh(town);
}
export function occupied(c:Client) { return !!users.get(c.sessionId)?.group; }
function leave(u:User) {
  const g=u.group;
  if(!g) return;
  queue.delete(g);
  g.since=undefined;
  g.members=g.members.filter(m=>m!==u);
  if(g.members.length && !g.battle) {
    const leader=g.members.find(m=>m.player.actorKind==="human");
    if(!leader) {
      for(const member of g.members) member.group=undefined;
      g.members=[];
    } else if(g.members[0]!==leader) {
      g.members=[leader,...g.members.filter(m=>m!==leader)];
    }
  }
  u.group=undefined;
}
export function unregister(c:Client) {
  const u=users.get(c.sessionId);
  if(!u) return;
  users.delete(id(u));
  leave(u);
  refresh(u.town);
}
export function action(c:Client,cmd:unknown) {
  const u=users.get(c.sessionId);
  if(!u || typeof cmd!=="string" || u.player.ready || u.group?.battle) return;
  let g=u.group;
  if(!g && u.invite) {
    if(cmd==="accept" && u.invite.members.length<3 && !u.invite.since && !u.invite.battle && Date.now()<u.expires!) {
      u.group=u.invite;
      u.group.members.push(u);
    }
    u.invite=undefined;
  } else if(!g && u.player.inReadyZone && (cmd==="ffa" || (cmd==="create" && u.player.actorKind==="human"))) {
    g=u.group={members:[u]};
    if(cmd==="ffa") { g.since=Date.now(); queue.add(g); }
  } else if(g && cmd==="leave") leave(u);
  else if(g && cmd==="cancel" && g.since) {
    queue.delete(g); g.since=undefined;
    if(!team(g)) leave(u);
  } else if(g && !g.since && g.members[0]===u) {
    if(cmd==="start" && team(g)) { g.since=Date.now(); queue.add(g); }
    else if(cmd.startsWith("invite:") && g.members.length<3) {
      const m=users.get(cmd.slice(7));
      if(!m || m.town!==u.town || !idle(m) || m.invite) return;
      m.invite=g; m.expires=Date.now()+15000;
    } else return;
  } else return;
  refresh(u.town);
}
export function returned(room:string, session:string) {
  const u=users.get(session);
  if(!u || u.group?.battle!==room) return;
  // A player who leaves mid-match can queue again without waiting for opponents.
  leave(u);
  refresh(u.town);
}
export function release(room:string) {
  for(const u of users.values()) {
    const g=u.group;
    if(!g || g.battle!==room) continue;
    g.battle=undefined;
    if(!team(g) || !g.members.some(m=>m.player.actorKind==="human")) leave(u);
    refresh(u.town);
  }
}
async function launch(groups:Group[]) {
  const mode=team(groups[0])?"team":"ffa";
  const roster=groups.flatMap((g,i)=>g.members.map(u=>({u,side:mode==="team"?i+1:0})));
  for(const g of groups) { queue.delete(g); g.since=undefined; g.battle="pending"; g.members.forEach(status); }
  try {
    const room=await matchMaker.createRoom("portalBattle",{partySize:roster.length,mode});
    for(const g of groups) g.battle=room.roomId;
    const seats=await Promise.all(roster.map(({u,side})=>{
      const {name,roleId,actorKind}=u.player;
      return matchMaker.reserveSeatFor(room,{name,roleId,actorKind},{portal:true,side,session:id(u)});
    }));
    if(roster.some(({u})=>!users.has(id(u)))) throw Error("Player left");
    roster.forEach(({u},i)=>u.client.send("portalSeat",JSON.stringify(seats[i])));
  } catch(error) {
    console.warn("Snow match aborted",error);
    for(const g of groups) {
      g.battle=undefined;
      if(g.members.length===1) leave(g.members[0]);
    }
    roster.forEach(({u})=>refresh(u.town));
  }
}
setInterval(()=>{
  for(const u of users.values()) if(u.invite && Date.now()>=u.expires!) {
    u.invite=undefined; refresh(u.town);
  }
  for(const g of queue) {
    const batch=[...queue].filter(other=>team(other)===team(g)).slice(0,team(g)?2:6);
    if(batch.reduce((n,x)=>n+x.members.length,0)===6 || Date.now()-g.since!>=7000) void launch(batch);
  }
},250).unref();
