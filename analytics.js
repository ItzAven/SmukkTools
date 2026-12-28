(() => {
  'use strict';
  if (!/^https?:$/.test(location.protocol) || location.hostname === 'sight.smukk.invalid') return;
  const id = 'G-L2WGP2JS5F', key = 'smukk.ga4.v1', flag = 'ga-disable-' + id;
  const sight = !!document.querySelector('.web-guide');
  const root = new URL(document.body.dataset.root || (sight ? '../' : './'), location.href);
  let running = false;
  window[flag] = true;
  const read = () => {
    try { return localStorage.getItem(key); } catch { return null; }
  };
  const button = document.createElement('button');
  button.id = 'sm-privacy';
  button.type = 'button';
  document.querySelector('footer').append(button);
  const panel = document.createElement('aside');
  panel.id = 'sm-consent';
  panel.hidden = true;
  panel.setAttribute('aria-labelledby','sm-heading');
  panel.innerHTML = `<style>
  #sm-privacy{background:none;color:var(--accent,#bdacff);border:0;font:inherit;font-size:14px;cursor:pointer;text-decoration:underline;text-underline-offset:4px;padding:6px}
  .site-footer:has(#sm-privacy){flex-wrap:wrap}
  #sm-consent[hidden]{display:none}
  #sm-consent{box-sizing:border-box;position:fixed;z-index:9999;right:14px;bottom:14px;width:min(430px,100% - 28px);max-height:85dvh;overflow:auto;background:#17161f;color:#faf9ff;padding:21px;border:1px solid #484159;border-radius:17px;box-shadow:0 12px 50px #0009;font:15px/1.5 "DM Sans",sans-serif}
  #sm-heading{font:700 21px/1.2 "Space Grotesk",sans-serif;margin:0}
  #sm-consent p{color:#d3d0df;margin:10px 0}
  #sm-consent a{color:#ccbaff;text-decoration:underline;font-size:14px}
  #sm-consent div{display:flex;gap:10px;margin-top:16px}
  #sm-consent button{flex:1;background:#30293f;color:#faf8ff;border:1px solid #8e77bd;border-radius:10px;min-height:44px;font:600 15px "DM Sans",sans-serif;cursor:pointer}
  #sm-consent button:hover{background:#493b65}
  @media(max-width:600px){
    #sm-consent{right:8px;bottom:max(8px,env(safe-area-inset-bottom));width:calc(100% - 16px);padding:12px 14px;font-size:13px;line-height:1.35;max-height:60dvh}
    #sm-heading{font-size:16px}
    #sm-consent p{margin:5px 0}
    #sm-consent a{font-size:13px}
    #sm-consent div{margin-top:8px;gap:8px}
    #sm-consent button{font-size:14px}
  }
  </style><h2 id="sm-heading"></h2><p></p><a href="https://policies.google.com/technologies/partner-sites" target="_blank" rel="noopener noreferrer"></a><div><button type="button" id="sm-no"></button><button type="button" id="sm-yes"></button></div>`;
  document.body.append(panel);
  const label = (sel,en,hu) => panel.querySelector(sel).textContent = document.documentElement.lang === 'hu' ? hu : en;
  function translate(){
    button.textContent = document.documentElement.lang === 'hu' ? 'Sütibeállítások' : 'Cookie settings';
    label('h2','Allow analytics cookies?','Engedélyezed a mérési sütiket?');
    label('p','With your permission, Google Analytics uses cookies to measure visits, tool use, download clicks and demo plays. You can change your choice in Cookie settings at any time.',
      'Az engedélyeddel a Google Analytics sütikkel méri a látogatásokat, az eszközök használatát, a letöltési kattintásokat és a videóindításokat. A láblécben bármikor módosíthatod a döntésed.');
    label('a','How Google uses data','Hogyan használja a Google az adatokat?');
    label('#sm-no','Decline','Elutasítom');
    label('#sm-yes','Allow','Elfogadom');
  }
  translate();
  new MutationObserver(translate).observe(document.documentElement,{attributes:true,attributeFilter:['lang']});
  button.onclick = () => { panel.hidden=false; panel.querySelector('button').focus(); };
  function tag(){ window.dataLayer.push(arguments); }
  function start(){
    if(running) return;
    running = true;
    window[flag] = false;
    window.dataLayer = window.dataLayer || [];
    tag('consent','default',{analytics_storage:'granted',ad_storage:'denied',ad_personalization:'denied',ad_user_data:'denied'});
    tag('js',new Date());
    let ref = '';
    try {ref = new URL(document.referrer).origin + '/';} catch {}
    const campaign = new URLSearchParams(location.search);
    const attribution = {};
    for(const field of ['source','medium','campaign','content']){
      const value=campaign.get('utm_'+field);
      if(value && /^[a-z0-9_-]{1,48}$/i.test(value))
        attribution['campaign_'+(field==='campaign'?'name':field)]=value;
    }
    tag('config',id,{...attribution,allow_google_signals:false,allow_ad_personalization_signals:false,
      cookie_prefix:'smukk',cookie_domain:'none',cookie_path:root.pathname,cookie_expires:15552000,
      page_location:location.origin+location.pathname,page_referrer:ref});
    const js=document.createElement('script');
    js.async=true;
    js.referrerPolicy='origin';
    js.src='https://www.googletagmanager.com/gtag/js?id='+id;
    document.head.append(js);
    event('app_view',document.body.dataset.tool);
  }
  function apply(value){
    panel.hidden = value === 'yes' || value === 'no';
    if(value==='yes') return start();
    window[flag]=true;
    for(const entry of document.cookie.split(';')){
      const name=entry.trim().split('=')[0];
      if(/^smukk_+ga(?:_|$)/.test(name))
        document.cookie=name+'=; Max-Age=0; Path='+root.pathname+'; SameSite=Lax';
    }
    if(running){running=false;location.reload();}
  }
  function decide(value){
    try {localStorage.setItem(key,value);} catch {}
    apply(value);
  }
  panel.querySelector('#sm-no').onclick=()=>decide('no');
  panel.querySelector('#sm-yes').onclick=()=>decide('yes');
  window.addEventListener('storage',e=>{if(e.key===key || e.key===null) apply(read());});
  window.addEventListener('pageshow',e=>{if(e.persisted) apply(read());});
  apply(read());
  function event(name,tool){
    if(running && tool) tag('event',name,{tool_name:tool,send_to:id});
  }
  document.addEventListener('click',e=>{
    if(!running) return;
    const a=e.target.closest('a');
    if(a?.matches('.download[href],#get')){
      const file=new URL(a.href).pathname.split('/').pop();
      event('download_click',a.closest('[data-tool]')?.dataset.tool || (sight?'smukk-sight':'other'));
    }
    const tile=e.target.closest('.web-tool');
    if(tile) event('tool_open',['sight','palette','keyboard','reaction','image'][Array.from(document.querySelectorAll('.web-tool')).indexOf(tile)]);
    else if(a?.matches('.designer-link,#quick-designer')) event('tool_open','sight');
    if(sight && e.target.closest('#png,#export')) event('export_click',e.target.closest('#png')?'png':'json');
  },true);
  const played=new WeakSet();
  document.addEventListener('playing',e=>{
    const v=e.target;
    if(!running || v.tagName!=='VIDEO' || played.has(v))return;
    played.add(v);
    event('demo_start',v.closest('[data-tool]')?.dataset.tool || /^assets\/(sight|brave|palette|keyboard|mouse|image)\.mp4$/.exec(v.dataset.movie)?.[1] || 'other');
  },true);
})();
