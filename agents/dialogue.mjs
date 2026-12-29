import profile from "./xiaoxue.json" with {type:"json"};

// Keep model-generated speech separate from the action controller.
export class Dialogue {
  turns = [];
  partner = "";
  expires = 0;
  pending = false;

  async answer(id, text, fallback, request, current) {
    if (!text || this.pending || /(?:https?:|@|[0-9]{7}|[A-Za-z0-9_-]{24})/i.test(text)) return fallback;
    if (id!==this.partner || Date.now()>this.expires) this.turns=[];
    this.partner=id;
    this.expires=Date.now()+120000;
    this.pending=true;
    try {
      const prompt=[profile.temperament, ...profile.chatPrompt,
        JSON.stringify({history:this.turns, player:text})].join("\n");
      const reply=(await request(prompt)).trim();
      if (!current() || !reply || Array.from(reply).length>36 || /[<>\r\n]|https?:|^小雪[：:]|[0-9]{7}/i.test(reply)
        || this.turns.some(turn=>turn.reply===reply)) return fallback;
      this.turns.push({player:text,reply});
      this.turns=this.turns.slice(-3);
      return reply;
    } catch {
      console.warn("Gemini chat unavailable. Using local reply.");
      return fallback;
    } finally { this.pending=false; }
  }
}
