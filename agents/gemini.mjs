import { stdin, stdout } from "node:process";
import { createInterface } from "node:readline/promises";
import { Writable } from "node:stream";

export async function readKey() {
  if (process.env.GEMINI_API_KEY) return process.env.GEMINI_API_KEY.trim();
  if (!stdin.isTTY) throw Error("Set GEMINI_API_KEY first.");
  const silent = new Writable({ write(chunk, enc, done) { done(); } });
  const input = createInterface({ input: stdin, output: silent, terminal: true });
  try {
    stdout.write("Gemini API key (hidden): ");
    return (await input.question("")).trim();
  } finally {
    input.close();
    stdout.write("\n");
  }
}

export async function generate(key, input, timeoutMs = 60000) {
  const model = process.env.GEMINI_MODEL || "gemini-4-hydrogen";
  const res = await fetch("https://generativelanguage.googleapis.com/v1beta/interactions", {
    method: "POST", redirect: "error", signal: AbortSignal.timeout(timeoutMs),
    headers: { "Content-Type": "application/json", "x-goog-api-key": key },
    body: JSON.stringify({ model, input })
  });
  const data = await res.json();


  if (!res.ok) throw Error("Gemini HTTP " + res.status);
  const parts = data.outputs ?? data.steps ?? data.output ?? [];
  function extract(part) {
    if (Array.isArray(part)) return part.map(extract).join("");
    if (typeof part === "string") return part;
    if (!part || /thought|input|reasoning/.test(part.type ?? "")) return "";
    return part.text ?? extract(part.content ?? part.parts ?? part.output);
  }
  const reply = extract(parts).trim();
  if (!reply) throw Error("Empty model response");
  return reply;
}
