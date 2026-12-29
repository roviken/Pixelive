import profile from "./xiaoxue.json" with {type:"json"};

// Social state is local to one town connection. Only explicit requests start motion.
export class Conversation {
  partner = "";
  intent = "idle";
  deadline = 0;
  awaySince = null;
  met = new Map();
  turn = 0;
  last = null;

  reset() {
    this.last = null;
    this.partner = "";
    this.intent = "idle";
    this.deadline = 0;
    this.awaySince = null;
  }
  begin(id, now, intent, duration) {
    this.partner = id;
    this.intent = intent;
    this.deadline = now + duration;
    this.awaySince = null;
    this.met.set(id, now);
  }
  greet(id, now, atGate) {
    const familiar = this.met.has(id);
    this.begin(id, now, "greet", profile.firstPauseMs);
    if (familiar) return profile.returnGreeting;
    if (atGate) return "我在看大家打雪球。想一起玩吗？";
    return profile.greetings[Math.floor(Math.random()*profile.greetings.length)];
  }
  update(players, me, now) {
    for (const [id,t] of this.met) if (now-t>1800000) this.met.delete(id);
    const friend = players.find(p=>p.id===this.partner);
    if (!friend || now>=this.deadline) {
      this.reset();
      return;
    }
    const distance = Math.hypot(me.x-friend.x,me.y-friend.y);
    const limit = this.intent==="follow" ? 9 : 5;
    if (distance>limit) {
      this.awaySince ??= now;
      if (now-this.awaySince>=profile.leaveGraceMs) this.reset();
      return;
    }
    this.awaySince=null;
    return friend;
  }
  reply(id, message, now) {
    if (this.partner && this.partner!==id && this.intent!=="greet")
      return "等我一下呀。";
    const text=message.trim().replace(/[。！!~～？?]+$/u,"").replace(/\s+/gu,"");
    const last=this.last?.id===id ? this.last : null;
    const response=this.respond(id,text,now,last);
    this.last={id,text,response};
    return response;
  }
  pick(options, lastResponse = "") {
    if (options.length === 1) return options[0];
    const fresh = options.filter(o => o !== lastResponse);
    const pool = fresh.length ? fresh : options;
    return pool[this.turn++ % pool.length];
  }
  respond(id,text,now,last) {
    const previous=this.partner===id?this.intent:"idle";
    this.begin(id, now, "talk", Infinity);
    if (/不想玩|不打了|不想打|不想组队|不打雪|不想去|别催/.test(text))
      return this.pick(["行，那歇会儿。", "没事，逛逛也挺好。"], last?.response);
    if (/心情不好|难过|不开心|好烦|好累|有点累|郁闷/.test(text))
      return this.pick(["我陪你待会儿，想说就说。", "先歇会儿吧，不用硬撑。"], last?.response);
    if (/迷路|找不到路/.test(text)) return "你旁边有什么？";
    if (/输了|没赢|打不过|又输/.test(text)) return "差几分呀？";
    if (/赢了|拿了第一|第一名/.test(text))
      return this.pick(["厉害啊，最后一球谁扔的？", "稳！手感不错嘛。"], last?.response);
    if (last?.response==="差几分呀？" && /[一二两三四五六七八九十0-9]+分?/.test(text))
      return /^(?:就|才|差|只差)?[一二两三123]分?$/.test(text) ? "就差一点，太可惜了。" : "下次咱俩试试包抄。";
    if (/你叫什么|叫什么名字|你是谁|怎么称呼/.test(text)) return "我叫"+profile.name+"，是小镇里的 AI。";
    if (/你喜欢|爱好|兴趣/.test(text)) return "我喜欢逛邮局，看那些雪景明信片。";
    if (/我也喜欢|我也是/.test(text) && last?.response.includes("明信片")) return "下次一起去挑一张？";
    if (/你在哪|你人呢/.test(text)) return "找头上写着小雪的那个。";
    if (/你在干嘛|你在做什么|你在干什么/.test(text) && previous==="talk")
      return this.pick(["在听你说呀。", "没干啥，就在这听你说呢。"], last?.response);
    if (/打雪仗|打雪球|玩雪球/.test(text) && /怎么|规则/.test(text))
      return "进场后用鼠标左键扔雪球。";
    if (/^(?:在吗|嗨|你好|哈喽)$/.test(text) && last?.text===text)
      return this.pick(["在呢，想说啥？", "在呀，咋啦？"], last?.response);
    if (/听不懂|没听懂|不明白|答非所问|不会聊天|听懂了吗|不理解/.test(text))
      return last?.response.includes("没跟上") ? "刚才那句我没接上。你是想问我会做什么吗？" :
        "我只懂一些小镇里的话，复杂的还接不上。";
    if (/(?:会|能|可以)(?:干|做|玩|帮我做)?(?:什么|啥)|有什么(?:用|功能|本事)|能干嘛|有啥用|怎么和你玩/.test(text))
      return last?.response.includes("带路") ? "说「跟我走」我就跟着你。想比赛就邀请我！" :
        "我会陪你散步、带路，还能组队打雪球！";
    if (/怎么(?:跟|陪)|怎么散步/.test(text)) return "你说「跟我走」，我就跟着你。";
    if (/怎么(?:组队|邀请|打雪球|玩)|怎么玩|怎么拉/.test(text))
      return "到北门点「创建队伍」，再邀请我就行。";
    if (/怎么(?:带路|去北门)|怎么去/.test(text)) return "说「带我去北门」，我走前面。";
    if (/^(比如呢|比如|然后呢|怎么做|还有呢|怎么弄|怎么说|具体点)$/.test(text) && last)
      return /雪球|带路|散步/.test(last.response) ? "想逛逛就说「跟我走」，想去赛场就说「去北门」。" :
        "比如你可以问我「北门在哪儿？」";
    if (/是(?:人机|真人|机器人|AI)|你是人吗/i.test(text)) return "我是小雪，小镇里的 AI。";
    if (/再见|拜拜|回头见|^bye$/i.test(text)) {
      this.begin(id,now,"bye",2200);
      return this.pick(["回头见！", "拜拜，玩得开心。"], last?.response);
    }
    if (/^(?:请|你)?(?:停|停下|停一下|停一停|别跟|别动|不去|不要走|等等|等我|别跟着我|不要跟着我)(?:了|我|吧|呀)?$/.test(text))
      return this.pick(["好，我在这儿歇会儿。", "行，我停下等你。"], last?.response);
    if (/^(请|小雪[，, ]*)?(跟我走|跟我来|跟着我|一起走|陪我走走|陪我散步)(吧|呀|啊)?$/.test(text)) {
      this.begin(id,now,"follow",45000);
      return this.pick(["好呀，你带路！", "走着，你先走。"], last?.response);
    }
    if (/^(请|小雪[，, ]*)?(带路|去北门|带我去北门|带我去竞技场)(吧|呀|啊)?$/.test(text)) {
      this.begin(id,now,"gate",25000);
      return this.pick(["走，带你去北门！", "行，跟我往北门走。"], last?.response);
    }
    if (/北门|竞技场/.test(text)) return "过了圣诞树就是北门。";
    if (/打雪|组队|比赛/.test(text)) return this.pick(["好呀，北门拉我！", "可以啊，你去北门建个队。"], last?.response);
    if (/在干嘛|干啥|做什么|忙什么|在干什么|在做啥/.test(text))
      return this.pick(["看雪呢，你呢？", "随便逛逛，刚路过树那边。", "吹吹风，顺便看树灯。"], last?.response);
    if (/在吗|^在$|^在不在$/.test(text)) return this.pick(["在呀，怎么啦？", "在呢。"], last?.response);
    if (/冷不冷|好冷|冷吗/.test(text)) return this.pick(["手都冻红啦！", "有点冷，站久了脚都凉。"], last?.response);
    if (/谢谢|多谢/.test(text)) return this.pick(["不客气呀。", "没事儿。"], last?.response);
    if (/哈哈|嘿嘿/.test(text)) return this.pick(["哈哈哈。", "笑啥呢。"], last?.response);
    if (/名字|你是谁/.test(text)) return "我叫"+profile.name+"，是小镇里的 AI。";
    if (/爱好|喜欢|兴趣/.test(text)) return "我喜欢"+profile.interests.join("、")+"。你呢？";
    if (/你好|嗨|哈喽|hello|^hi$/i.test(text))
      return previous==="greet"?"嗨，来玩啦？":this.pick(["嗨，我在呢。", "嗨，刚上线？"], last?.response);
    if (/^(好呀|好的|好|嗯|行|走吧|可以)$/.test(text))
      return profile.listening[this.turn++ % profile.listening.length];
    if (/^(是|是啊|对|对啊|对的)$/.test(text) && last?.response.includes("会做什么"))
      return "我会带路，也能陪你打雪球！";
    if (/^(我也|我也是|我也喜欢)/.test(text)) return this.pick(["那下次一起呀！", "巧了嘛。"], last?.response);
    if (/无聊|没事干/.test(text)) return this.pick(["要不要来一场雪球赛？", "要不要去北门打两局？"], last?.response);
    if (/你呢|你怎么样/.test(text)) return this.pick(["刚逛了一圈，正想找人打雪球呢。", "还行，就在雪地里晃悠。"], last?.response);
    if (/^(在|有|可以|能不能|会不会)?聊(?:天|聊)/.test(text)) return "好呀，想聊小镇还是雪球赛？";
    if (last?.response.includes("你想问哪一个")) return "要不先逛逛？我可以帮你带路。";
    if (last?.text===text || last?.response.includes("没跟上"))
      return "我比较熟悉小镇和雪球赛。你想问哪一个？";
    return this.pick(["这句我没跟上，能换个说法吗？", "嗯？刚才没听明白，再说一遍？", "这句有点没接住，说小镇或雪球我比较熟。"], last?.response);
  }
}
