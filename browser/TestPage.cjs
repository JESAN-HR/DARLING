// Disposable local HTML. Exercise the exact injected function in Chrome without an extension install.
const {readFileSync,writeFileSync,mkdtempSync}=require("node:fs");
const {tmpdir}=require("node:os");
const {resolve,join}=require("node:path");
const {spawnSync}=require("node:child_process");
const {pathToFileURL}=require("node:url");
const source=readFileSync(join(__dirname,"extension","bridge.js"),"utf8");
const assert=require("node:assert/strict");
const wireDocument=require("node:vm").runInNewContext(
  source.slice(source.indexOf("function wireDocument("),source.indexOf("async function poll("))+"\nwireDocument");
const canonical="12345678-90ab-cdef-1234-567890abcdef";
const compact=canonical.replaceAll("-","");
const session={document:compact};
assert.equal(wireDocument(session),canonical);
assert.equal(session.document,compact);
assert.equal(wireDocument({document:canonical}),canonical);
assert.throws(()=>wireDocument({document:compact+"0"}),/Invalid document identifier/);
const page=source.slice(source.indexOf("function page("),source.indexOf("async function execute("));
const dir=mkdtempSync(join(tmpdir(),"DarlingBrowser-"));
const html=join(dir,"fixture.html");
function test(){
  const call=(cmd,text="",approve="")=>page(location.origin,cmd,text,approve);
  const check=good=>{if(!good)throw Error("Failed fixture check");};
  function denied(fn){let blocked=false;try{fn();}catch{blocked=true;}check(blocked);}
  check(call("Read").join()==="Welcome,Topics");
  call("Point","topics");
  denied(()=>call("Click","topics")); // cross-origin
  denied(()=>call("Point","missing"));
  const field=document.querySelector("input");
  const draft=call("Type","fixture only");
  check(draft.id && !field.value);
  denied(()=>call("Type","other text",draft.id));
  const again=call("Type","fixture only");
  check(call("Type","fixture only",again.id)===true && field.value==="fixture only");
  denied(()=>call("Type","overwrite"));
  field.type="password";
  denied(()=>call("Read"));
  field.remove();
  call("Scroll","down");
  check(scrollY>0);
  document.body.textContent="DARLING_PAGE_PASS";
}
writeFileSync(html,'<!doctype html><meta charset="utf-8"><body style="height:4000px"><h1>Welcome</h1><a href="https://example.com/topics">Topics</a> <input type="search"><script>'+
  page+';try{('+test.toString()+')()}catch(e){document.body.textContent=e.stack}</script>');
const chrome=resolve(process.env.ProgramFiles,"Google","Chrome","Application","chrome.exe");
const run=spawnSync(chrome,["--headless=new","--disable-gpu","--disable-background-networking","--disable-sync",
  "--no-first-run","--no-default-browser-check","--host-resolver-rules=MAP * ~NOTFOUND",
  "--user-data-dir="+join(dir,"profile"),"--dump-dom",pathToFileURL(html).href],{windowsHide:true,timeout:30000,encoding:"utf8"});
if(run.status!==0 || !run.stdout.includes('>DARLING_PAGE_PASS</body>')) {
  console.error(run.error || run.stdout.slice(-600) || run.stderr.slice(-300));process.exit(1);
}
console.log("PASS Chrome local fixture: labels, pointer, cross-origin denial, draft, changed text, overwrite, password and scroll.");
