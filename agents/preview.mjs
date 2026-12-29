import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";
import { once } from "node:events";

const cwd=fileURLToPath(new URL("../server/", import.meta.url));
const port=String(Number(process.env.PIXELIVE_LOCAL_PORT || 2628));
const env={...process.env,HOST:"127.0.0.1",PORT:port,PIXELIVE_LOCAL_PORT:port,PIXELIVE_LOCAL_AGENT:"1"};
delete env.GEMINI_API_KEY;
const server=spawn(process.execPath,["dist/world.js"],{cwd,env,windowsHide:true,stdio:["ignore","pipe","inherit"]});
const ready=new Promise((resolve,reject)=>{
  server.stdout.on("data",chunk=>{ if(chunk.toString().includes("Pixelive listening")) resolve(); });
  server.on("exit",()=>reject(Error("Server exited. Is port 2628 already in use?")));
});
let agent;
function stop() {
  agent?.kill();
  server.kill();
}
process.on("SIGINT",stop);
process.on("exit",stop);
try {
  await ready;
  agent=spawn(process.execPath,["../agents/xiaoxue.mjs",...process.argv.slice(2)],{
    cwd,env:{...process.env,PIXELIVE_LOCAL_PORT:port},stdio:"inherit"
  });
  server.on("exit",()=>agent.kill());
  const done=once(agent,"exit");
  if(!process.argv.includes("--headless")){
    const exe=fileURLToPath(new URL("../client/Builds/TypingPreview/Pixelive.exe",import.meta.url));
    const game=spawn(exe,["-screen-fullscreen","0","-screen-width","1280","-screen-height","800"],{env,stdio:"ignore"});
    game.on("error",()=>{console.error("Windows preview unavailable");stop();});
    game.on("exit",stop);
  }
  const [code]=await done;
  process.exitCode=code??0;
} finally { stop(); }
