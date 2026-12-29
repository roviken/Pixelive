import { readKey, generate } from "./gemini.mjs";

async function main() {
  const key = await readKey();
  if (!key) throw Error("Missing key");
  const reply = await generate(key, "You are Snowbell Arena agent Xiaoxue. Reply only with SNOWBELL_OK.");
  console.log(reply === "SNOWBELL_OK" ? reply : "Unexpected reply");
  if (reply !== "SNOWBELL_OK") throw Error("Unexpected response");
}
main().catch(error => {
  console.error(error.cause?.code || error.message);
  process.exitCode = 1;
});
