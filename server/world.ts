import {Room, Server, type Client} from "@colyseus/core";
import {WebSocketTransport} from "@colyseus/ws-transport";

type Player = {id:string,name:string,x:number,y:number,dx:number,dy:number,until:number};
const clamp = (n:number) => Math.max(-7, Math.min(7,n));
class World extends Room {
  maxClients = 2;
  private players = new Map<string, Player>();
  onCreate() {
    this.onMessage("move", (client, input: unknown) => {
      const p = this.players.get(client.sessionId);
      if (!p || typeof input !== "string") return;
      const match = /^(-?1|0),(-?1|0)$/.exec(input);
      if (!match) return;
      p.dx = Number(match[1]);
      p.dy = Number(match[2]);
      p.until = Date.now()+350;
    });
    this.setSimulationInterval(dt => {
      for (const p of this.players.values()) {
        if (Date.now() > p.until) continue;
        const d = Math.min(100,dt)*0.004/Math.max(1,Math.hypot(p.dx,p.dy));
        p.x = clamp(p.x+p.dx*d);
        p.y = clamp(p.y+p.dy*d);
      }
      this.broadcast("world",JSON.stringify({players:Array.from(this.players.values(),({id,name,x,y})=>({id,name,x,y}))}));
    },50);
  }
  onJoin(client:Client, options?:{name?:unknown}) {
    const id = client.sessionId;
    const alias = typeof options?.name==="string" ? options.name.replace(/[^a-zA-Z0-9_-]/g,"").slice(0,12) : "";
    const x = [...this.players.values()].some(p=>p.x<0) ? 1 : -1;
    this.players.set(id,{id,name:alias||"Guest-"+id.slice(0,4),x,y:0,dx:0,dy:0,until:0});
    console.log("join",this.roomId,id,this.players.size);
  }
  onLeave(client:Client) {
    this.players.delete(client.sessionId);
    console.log("leave",this.roomId,client.sessionId,this.players.size);
  }
}
const server = new Server({transport:new WebSocketTransport({maxPayload:4096})});
server.define("world",World);
const port = Number(process.env.PORT||2567);
await server.listen(port,process.env.HOST||"127.0.0.1");
console.log("Pixelive listening",port);
