"use strict";
let current;
let status = "Choose Connect Chrome tab in DARLING first.";
function end(s, why) {
  if (!s || current !== s) return;
  current = null;
  clearTimeout(s.timer);
  clearTimeout(s.ttl);
  s.port.disconnect();
  chrome.action.setBadgeText({text:""});
  status = why;
}

// Runs only in the isolated world of the top-level document. No page messaging.
function page(origin, command, value, approved) {
  if (location.origin !== origin || document.hidden || window !== top ||
      document.querySelector("input[type=password],input[autocomplete*=cc-],input[autocomplete=one-time-code],iframe[src*=captcha]") ||
      /login|sign.in|checkout|payment|banking|password|credential|captcha|verify|account|auth|wallet/i.test(location.pathname+" "+document.title))
    throw Error("Restricted page");
  const visible = el => {
    const r = el.getBoundingClientRect(), style = getComputedStyle(el);
    return r.width > 1 && r.height > 1 && r.top >= 0 && r.bottom <= innerHeight &&
      r.left >= 0 && r.right <= innerWidth && style.visibility === "visible" && Number(style.opacity) > 0 &&
      el.contains(document.elementFromPoint(r.left+r.width/2,r.top+r.height/2));
  };
  const nodes = Array.from(document.querySelectorAll("h1,h2,h3,a[href]")).slice(0,180).filter(visible);
  const name = el => el.innerText.trim().replace(/\s+/g," ");
  const safe = text => text && text.length <= 96 && !/[\u0000-\u001f\u202a-\u202e\u2066-\u2069]|password|otp\b|token|secret|@|\d{6}/i.test(text);
  if (command === "Read") return nodes.map(name).filter(safe).slice(0,16);
  if (command === "Scroll" && ["up","down"].includes(value)) {
    window.scrollBy(0,innerHeight*(value === "up" ? -.7 : .7));
    return;
  }
  if (!value || typeof value !== "string" || value.length>320 || /[\u0000-\u001f\u202a-\u202e\u2066-\u2069]/.test(value)) throw Error();
  const type = command === "Type";
  const matches = type ? Array.from(document.querySelectorAll('input[type="search"]')).filter(el =>
    visible(el) && !el.value && !el.disabled && !el.readOnly && !el.autocomplete.startsWith("cc-") && el.isConnected)
    : nodes.filter(el => safe(name(el)) && name(el).toLowerCase() === value.toLowerCase());
  if (matches.length !== 1) throw Error();
  const el = matches[0];
  if (command === "Point") {
    el.animate([{outline:"4px solid #ff2e88"},{outline:"4px solid #fda4cf"}],{duration:950,iterations:3});
    return;
  }
  let url;
  if (!type) {
    if (command !== "Click" || el.tagName !== "A" || el.hasAttribute("download")) throw Error();
    url = new URL(el.href);
    if (url.origin !== origin || url.username || url.password || url.search || url.hash ||
        !/^\/[a-z0-9/_.-]*$/i.test(url.pathname) ||
        /logout|login|sign|delete|remove|install|download|transfer|account|pay|order|submit|auth|checkout|confirm|unsubscribe|follow|purchase/i.test(url.pathname))
      throw Error();
  }
  if (!approved) {
    const id = crypto.randomUUID();
    globalThis.__darlingReview = {id,el,command,value,href:url?.href,path:location.href};
    setTimeout(()=>{if (globalThis.__darlingReview?.id===id) delete globalThis.__darlingReview;},31000);
    return {id,text:type ? "Type in the single empty search field on "+origin+"?\n\n"+value :
      "Follow “"+name(el)+"”?\n\n"+url.href};
  }
  const last = globalThis.__darlingReview;
  delete globalThis.__darlingReview;
  if (!last || last.id !== approved || last.el !== el || last.command !== command ||
      last.value !== value || last.href !== url?.href || last.path !== location.href) throw Error();
  if (type) {
    el.value = value;
    el.dispatchEvent(new Event("input",{bubbles:true}));
    return el.value === value;
  }
  location.assign(url.href);
}

async function execute(s,command,value="",approved="") {
  const tab = await chrome.tabs.get(s.tab);
  if (!tab.active || tab.incognito || tab.windowId !== s.window || tab.url !== s.url ||
      current !== s || Date.now()>=s.until) throw Error("Tab identity changed");
  if (!(await chrome.windows.get(s.window)).focused) throw Error("Focus lost");
  const target = s.document ? {tabId:s.tab,documentIds:[s.document]} : {tabId:s.tab,frameIds:[0]};
  const [reply] = await chrome.scripting.executeScript({target,func:page,args:[s.origin,command,value,approved]});
  if (current !== s || !reply || reply.frameId !== 0 || !reply.documentId ||
      (s.document && reply.documentId !== s.document)) throw Error("Document changed");
  s.document = reply.documentId;
  return reply.result;
}

// Chrome may expose the 128-bit document token without UUID separators.
// Keep the original for scripting targets and canonicalize only the pipe representation.
function wireDocument(s) {
  const token = s.document.replace(/^([a-f0-9]{8})([a-f0-9]{4})([a-f0-9]{4})([a-f0-9]{4})([a-f0-9]{12})$/i,"$1-$2-$3-$4-$5");
  if (!/^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/i.test(token)) throw Error("Invalid document identifier");
  return token;
}

async function poll(s) {
  if (current !== s) return;
  try {
    const labels = await execute(s,"Read");
    if (!Array.isArray(labels)) throw Error("Page restricted");
    s.port.postMessage({session:s.session,tab:s.tab,document:wireDocument(s),origin:s.origin,seq:++s.seq,active:true,labels});
    s.timer = setTimeout(()=>end(s,"Desktop timed out."),3000);
  } catch (error) {
    if (current !== s) return;
    if (error.message === "Focus lost") {
      // Never read a background page. Keep the grant alive without any page data.
      if (!s.document) { s.timer=setTimeout(()=>poll(s),600); return; }
      s.port.postMessage({session:s.session,tab:s.tab,document:wireDocument(s),origin:s.origin,seq:++s.seq,active:false,labels:[]});
      s.timer=setTimeout(()=>end(s,"Desktop timed out."),3000);
      return;
    }
    const why=["Document changed","Page restricted","Tab identity changed","Invalid document identifier"].includes(error.message)
      ? error.message : "Chrome could not inspect this page";
    end(s,why+". Share again from a public HTTPS page.");
  }
}

async function receive(s,m) {
  if (current !== s) return;
  clearTimeout(s.timer);
  if (m.session !== s.session || m.tab !== s.tab || m.document !== wireDocument(s) || m.origin !== s.origin ||
      m.seq !== s.seq || !["Idle","Point","Click","Type","Scroll"].includes(m.command) || typeof m.value !== "string")
    return end(s,"Invalid command.");
  try {
    if (s.review && Date.now()>=s.review.until) { s.review=null; chrome.action.setBadgeText({text:"ON"}); }
    if (s.review?.approved && m.command === "Idle" && Date.now()>=s.review.approved) {
      const r = s.review;
      s.review = null;
      const result = await execute(s,r.command,r.value,r.id);
      end(s,result === true ? "Draft verified. Sharing ended." : "Check the page. Sharing ended.");
      return;
    }
    if (m.command !== "Idle" && !s.review) {
      const preview = await execute(s,m.command,m.value);
      if (m.command === "Click" || m.command === "Type") {
        if (!preview?.id || !preview?.text) throw Error();
        s.review={...preview,command:m.command,value:m.value,until:Date.now()+30000};
        chrome.action.setBadgeText({text:"?"});
      }
    }
    s.timer=setTimeout(()=>poll(s),800);
  } catch { end(s,"No unique safe target. Check the page and share again."); }
}

async function popup(m) {
  if (m.action==="end") end(current,"Sharing ended.");
  if (m.action==="share" && !current) {
    const tab=await chrome.tabs.get(m.tab), url=new URL(tab.url);
    if (!tab.active || tab.incognito || url.protocol!=="https:" || url.username || url.password || url.port ||
        !/^[a-z0-9.-]+\.[a-z]{2,}$/i.test(url.hostname) || url.hostname.includes("xn--")) throw Error();
    const port=chrome.runtime.connectNative("local.darling.tab");
    const s=current={port,session:crypto.randomUUID(),seq:0,tab:tab.id,window:tab.windowId,url:tab.url,
      origin:url.origin,until:Date.now()+300000};
    port.onDisconnect.addListener(()=>{
      const reason=chrome.runtime.lastError?.message || "Desktop connection closed.";
      end(s,reason+" Check the native host and Connect Chrome tab.");
    });
    port.onMessage.addListener(reply=>receive(s,reply));
    s.ttl=setTimeout(()=>end(s,"Sharing expired."),300000);
    chrome.action.setBadgeText({text:"ON"});
    // Let the action popup close and return focus to the tab before the first sample.
    s.timer=setTimeout(()=>poll(s),450);
  }
  const s=current;
  if (s && m.tab!==s.tab) end(s,"Tab changed.");
  if (current && m.action==="approve" && s.review && m.approval===s.review.id && Date.now()<s.review.until)
    s.review.approved=Date.now()+100;
  return {status:current?"Sharing "+s.origin:status,sharing:!!current,review:current?.review};
}

chrome.runtime.onMessage.addListener((message,sender,respond)=>{
  if (sender.id!==chrome.runtime.id || sender.url!==chrome.runtime.getURL("popup.html")) return;
  popup(message).then(respond,()=>respond({status:"Select a public HTTPS page.",sharing:!!current}));
  return true;
});
chrome.tabs.onRemoved.addListener(id=>{if(current?.tab===id) end(current,"Tab closed.");});
chrome.tabs.onUpdated.addListener((id,change)=>{
  if(current?.tab===id && (change.url || change.status==="loading")) end(current,"Page changed.");
});
chrome.tabs.onActivated.addListener(info=>{if(current && info.tabId!==current.tab) end(current,"Tab changed.");});
