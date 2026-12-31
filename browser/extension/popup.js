const ui = id => document.getElementById(id);
async function run(action) {
  try {
    const [tab] = await chrome.tabs.query({active:true,currentWindow:true});
    const result = await chrome.runtime.sendMessage({action,tab:tab.id,approval:ui("approve").dataset.id});
    ui("status").textContent = result.status;
    ui("preview").textContent = result.review?.text || "";
    ui("approve").dataset.id = result.review?.id || "";
    ui("approve").hidden = !result.review;
    ui("share").hidden = result.sharing;
    ui("end").hidden = !result.sharing;
    if (action === "share" && result.sharing) window.close();
  } catch { ui("status").textContent = "Connection unavailable. Reopen this popup."; }
}
for (const key of ["share","approve","end"]) ui(key).onclick = () => run(key);
run("status");
