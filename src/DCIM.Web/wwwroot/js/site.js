// AMS2 政府標案版：前端 JavaScript 採同站台 /api/* 呼叫，避免 IIS 發佈後跨 Port 失敗。
const api = window.DCIM_API_BASE || ''; // MVC Localhost API：同一 IIS 網站目錄 /api/*，不再依賴 固定 Port
const RACK_U_COUNT = 42;
let currentRack = '';
let currentRackStatus = 'Green';
let lastDevice = null;
let allRacks = [];
let mapZoom = 1;
let currentRackIntro = "";
let currentRackOwner = "";
let currentMerge = { isMerged:false, units:[], mergeMasterU:0, mergeGroupId:"" };
let currentManualStatuses = [];

async function getJson(url){
  const res = await fetch(url);
  if(!res.ok) throw new Error('API呼叫失敗：' + res.status);
  return await res.json();
}

const rackZoneMeta = {
  A: { label:'A排12櫃：只放置交換器', count:12, purpose:'只放置交換器' },
  B: { label:'B排12櫃：非通X室各單位可申請伺服器上架', count:12, purpose:'非通X室各單位可申請伺服器上架' },
  C: { label:'C排12櫃：非通X室各單位可申請伺服器上架', count:12, purpose:'非通X室各單位可申請伺服器上架' },
  D: { label:'D排12櫃：僅通X室各單位可申請伺服器上架', count:12, purpose:'僅通X室各單位可申請伺服器上架' },
  E: { label:'E排12櫃：僅通X室各單位可申請伺服器上架', count:12, purpose:'僅通X室各單位可申請伺服器上架' },
  F: { label:'F排12櫃：僅通X室各單位可申請伺服器上架', count:12, purpose:'僅通X室各單位可申請伺服器上架' },
  G: { label:'G排12櫃：機房維運緩衝區 / 待分配櫃位', count:12, purpose:'機房維運緩衝區 / 待分配櫃位' },
  H: { label:'H排12櫃：上櫃前測試區', count:12, purpose:'上櫃前測試區' }
};

function rackAreaLabel(rackNo){
  const zone = String(rackNo || '').substring(0,1).toUpperCase();
  return rackZoneMeta[zone] ? `${zone}排｜${rackZoneMeta[zone].purpose}` : '未定義區域';
}

function rackOverlayPosition(index){
  // 以附件底圖比例描點：A區12櫃分布於中下方，B/C/D/E/F/G/H 分區列於左右兩側與測試區。
  const positions = [
    [7,54],[14,54],[21,54],[28,54],[35,54],[42,54],[49,54],[56,54],[63,54],[70,54],[77,54],[84,54],
    [7,66],[14,66],[21,66],[28,66],[35,66],[42,66],
    [49,66],[56,66],[63,66],[70,66],[77,66],[84,66],
    [7,78],[14,78],[21,78],[28,78],[35,78],[42,78],
    [49,78],[56,78],[63,78],[70,78],[77,78],[84,78],
    [8,40],[18,40],[28,40],[38,40],[48,40],[58,40],
    [68,40],[78,40],[88,40],[68,29],[78,29],[88,29],[50,29],[58,29]
  ];
  return positions[(index-1) % positions.length];
}

function buildZoneSummary(){
  return Object.keys(rackZoneMeta).map(k => `<span class="zone-chip">${rackZoneMeta[k].label}</span>`).join('');
}

function getZonePolygonDefaults(racks){
  const zones = {};
  racks.forEach(r => {
    const rackNo = r.rackNo || r.RackNo || '';
    const z = String(r.zone || r.Zone || rackNo.substring(0,1)).toUpperCase();
    const x = Number(r.x || r.X || 50), y = Number(r.y || r.Y || 50);
    if(!zones[z]) zones[z] = { minX:x, maxX:x, minY:y, maxY:y };
    zones[z].minX = Math.min(zones[z].minX, x); zones[z].maxX = Math.max(zones[z].maxX, x);
    zones[z].minY = Math.min(zones[z].minY, y); zones[z].maxY = Math.max(zones[z].maxY, y);
  });
  Object.keys(rackZoneMeta).forEach((z, idx) => {
    if(!zones[z]){
      const top = 8 + idx * 10;
      zones[z] = { minX:4, maxX:96, minY:top, maxY:top+7 };
    }
  });
  const result = {};
  Object.keys(zones).sort().forEach(z => {
    const b = zones[z];
    const left = Math.max(0, b.minX - 4), top = Math.max(0, b.minY - 5);
    const right = Math.min(100, b.maxX + 4), bottom = Math.min(100, b.maxY + 5);
    result[z] = [
      {x:left, y:top}, {x:right, y:top}, {x:right, y:bottom}, {x:left, y:bottom}
    ];
  });
  return result;
}
function loadZonePolygons(racks){
  const defaults = getZonePolygonDefaults(racks);
  try{
    const saved = JSON.parse(localStorage.getItem('dcimZonePolygons') || '{}');
    Object.keys(defaults).forEach(z => {
      if(Array.isArray(saved[z]) && saved[z].length >= 3) defaults[z] = saved[z];
    });
  }catch(e){}
  return defaults;
}
function saveZonePolygons(){
  const data = {};
  document.querySelectorAll('.rack-zone-poly').forEach(poly => {
    const z = poly.dataset.zone;
    data[z] = (poly.dataset.points || '').split(' ').filter(Boolean).map(pair => {
      const [x,y] = pair.split(',').map(Number); return {x,y};
    });
  });
  localStorage.setItem('dcimZonePolygons', JSON.stringify(data));
  alert('已儲存各區虛線多邊形框線位置（本機離線模式）。');
}
function resetZonePolygons(){
  localStorage.removeItem('dcimZonePolygons');
  loadRacks();
}
function buildZoneFrames(racks){
  const polys = loadZonePolygons(racks);
  const polygonHtml = Object.keys(polys).sort().map(z => {
    const pts = polys[z].map(p => `${Number(p.x).toFixed(2)},${Number(p.y).toFixed(2)}`).join(' ');
    const label = polys[z].reduce((a,p)=>({x:Math.max(a.x,p.x), y:Math.min(a.y,p.y)}), {x:0,y:100});
    const handles = polys[z].map((p,i)=>`<circle class="zone-handle" data-zone="${z}" data-idx="${i}" cx="${p.x}" cy="${p.y}" r="1.25"></circle>`).join('');
    return `<g class="zone-group" data-zone="${z}"><polygon class="rack-zone-poly" data-zone="${z}" data-points="${pts}" points="${pts}"></polygon>${handles}<text class="zone-label" data-zone="${z}" x="${Math.max(3, Math.min(94,label.x-6))}" y="${Math.max(4, label.y-1)}">--&lt;${z}&gt;--</text></g>`;
  }).join('');
  return `<svg id="zonePolygonLayer" class="zone-polygon-layer" viewBox="0 0 100 100" preserveAspectRatio="none">${polygonHtml}</svg>`;
}
function enableZonePolygonEdit(){
  const svg = document.getElementById('zonePolygonLayer');
  const base = document.getElementById('roomBaseMap');
  if(!svg || !base) return;
  let drag = null;
  const toPct = ev => {
    const r = base.getBoundingClientRect();
    return { x: Math.max(0, Math.min(100, ((ev.clientX-r.left)/r.width)*100)), y: Math.max(0, Math.min(100, ((ev.clientY-r.top)/r.height)*100)) };
  };
  const parse = poly => (poly.dataset.points || '').split(' ').filter(Boolean).map(pair=>{const [x,y]=pair.split(',').map(Number); return {x,y};});
  const write = (z, pts) => {
    const group = svg.querySelector(`.zone-group[data-zone="${z}"]`);
    const poly = group?.querySelector('.rack-zone-poly');
    if(!poly) return;
    const s = pts.map(p=>`${p.x.toFixed(2)},${p.y.toFixed(2)}`).join(' ');
    poly.dataset.points = s; poly.setAttribute('points', s);
    group.querySelectorAll('.zone-handle').forEach((h,i)=>{ h.setAttribute('cx', pts[i].x); h.setAttribute('cy', pts[i].y); });
    const label = pts.reduce((a,p)=>({x:Math.max(a.x,p.x), y:Math.min(a.y,p.y)}), {x:0,y:100});
    const text = group.querySelector('.zone-label');
    if(text){ text.setAttribute('x', Math.max(3, Math.min(94,label.x-6))); text.setAttribute('y', Math.max(4,label.y-1)); }
  };
  svg.addEventListener('pointerdown', ev => {
    const t = ev.target;
    if(t.classList.contains('zone-handle')){
      drag = {type:'vertex', zone:t.dataset.zone, idx:Number(t.dataset.idx)};
    }else if(t.classList.contains('rack-zone-poly') || t.classList.contains('zone-label')){
      const z = t.dataset.zone;
      const poly = svg.querySelector(`.rack-zone-poly[data-zone="${z}"]`);
      drag = {type:'move', zone:z, start:toPct(ev), pts:parse(poly)};
    }
    if(drag){ svg.setPointerCapture(ev.pointerId); ev.preventDefault(); }
  });
  svg.addEventListener('pointermove', ev => {
    if(!drag) return;
    const p = toPct(ev);
    const poly = svg.querySelector(`.rack-zone-poly[data-zone="${drag.zone}"]`);
    let pts = parse(poly);
    if(drag.type === 'vertex') pts[drag.idx] = p;
    else { const dx=p.x-drag.start.x, dy=p.y-drag.start.y; pts=drag.pts.map(q=>({x:Math.max(0,Math.min(100,q.x+dx)), y:Math.max(0,Math.min(100,q.y+dy))})); }
    write(drag.zone, pts);
  });
  svg.addEventListener('pointerup', () => drag=null);
  svg.addEventListener('pointercancel', () => drag=null);
}

function buildStatusLines(rackStatus){
  const lines=[];
  for(let u=1; u<=RACK_U_COUNT; u++){
    const st = resolveDeviceStatusByRack(rackStatus || 'Green', u);
    if(st === 'Red') lines.push({u, st, text:`第${u}U-紅色狀態：系統斷線`});
    if(st === 'Yellow') lines.push({u, st, text:`第${u}U-黃色狀態：維護中`});
  }
  return lines;
}
function buildStatusLinesHtml(rackNo, rackStatus){
  const lines = buildStatusLines(rackStatus);
  if(lines.length === 0) return `<div class="intro-row muted">紅/黃異常狀態：無</div>`;
  return lines.map(x => `<div class="intro-row status-line ${x.st}">${escapeHtml(x.text)}</div>`).join('');
}
function showRackTooltip(ev, el){
  const tip = document.getElementById('rackTooltip');
  if(!tip || !el) return;
  const rackNo = el.dataset.rack || '';
  const status = el.dataset.status || 'Green';
  const intro = el.dataset.intro || '';
  tip.innerHTML = `<div class="tip-row tip-title">櫃號：${escapeHtml(rackNo)}：${escapeHtml(intro)}</div>${buildStatusLinesHtml(rackNo,status)}<div class="tip-row tip-blank">&nbsp;</div>`;
  tip.classList.remove('hidden');
  moveRackTooltip(ev);
}
function moveRackTooltip(ev){
  const tip = document.getElementById('rackTooltip');
  const base = document.getElementById('roomBaseMap');
  if(!tip || !base || tip.classList.contains('hidden')) return;
  const rect = base.getBoundingClientRect();
  tip.style.left = `${Math.min(rect.width-260, Math.max(10, ev.clientX - rect.left + 18))}px`;
  tip.style.top = `${Math.min(rect.height-90, Math.max(10, ev.clientY - rect.top + 18))}px`;
}
function hideRackTooltip(){ const tip=document.getElementById('rackTooltip'); if(tip) tip.classList.add('hidden'); }
function attrEsc(s){ return escapeHtml(s).replace(/'/g,'&#39;'); }


async function loadRacks(){
  const racks = await getJson(`${api}/api/racks`);
  allRacks = racks;
  const map = document.getElementById('rackMap');
  const savedMap = localStorage.getItem('dcimRoomBaseMap');
  const baseStyle = savedMap ? ` style="background-image:url('${savedMap}')"` : '';
  const overlayCells = racks.map((r) => {
    const x = Number(r.x || r.X || 50);
    const y = Number(r.y || r.Y || 50);
    const rackNo = r.rackNo || r.RackNo;
    const status = r.status || r.Status || 'Green';
    const purpose = r.purpose || r.Purpose || rackAreaLabel(rackNo);
    const clickHandler = status === 'LightBlue' ? `openReservedRack('${rackNo}')` : `openRack('${rackNo}','${status}')`;
    const intro = r.introRacks || r.IntroRacks || r.sysInfo || r.SysInfo || purpose;
    const owner = r.rackOwner || r.RackOwner || '';
    return `<button class="rack-cell gis-rack ${status}" data-rack="${rackNo}" data-status="${status}" data-x="${x}" data-y="${y}" data-intro="${attrEsc(intro)}" data-owner="${attrEsc(owner)}" style="left:${x}%;top:${y}%;" onclick="${clickHandler}" onmouseenter="showRackTooltip(event,this)" onmousemove="moveRackTooltip(event)" onmouseleave="hideRackTooltip()">
      <span class="rack-marquee"><span>${rackNo}：${escapeHtml(intro)}</span></span><small>${shortStatusText(status)}</small>
    </button>`;
  }).join('');
  const zoneFrames = buildZoneFrames(racks);
  map.innerHTML = `
    <div class="map-toolbar">
      <b>第一層：機房櫃位2D配置圖（A/B/C/D/E/F/G/H 全區機櫃定位 / WebGIS）</b>
      <span class="toolbar-actions">
        <input id="rackSearchInput" list="rackSearchList" class="rack-search-input" placeholder="機櫃代號，例如 A01" onkeydown="if(event.key==='Enter') searchRackAndOpen()">
        <datalist id="rackSearchList">${racks.map(x=>`<option value="${x.rackNo || x.RackNo}"></option>`).join('')}</datalist>
        <input id="assetSearchInput" class="rack-search-input" placeholder="伺服器財產編號，例如 HID-A01-U01" onkeydown="if(event.key==='Enter') searchRackAndOpen()">
        <button class="blue" onclick="searchRackAndOpen()">查詢</button>
        <button class="blue" onclick="toggleMapFullscreen()">全螢幕</button>
        <button class="yellow" onclick="setMapZoom(0.9)">底圖縮小</button>
        <button class="green" onclick="setMapZoom(1.1)">底圖放大</button>
        <label class="map-scale-label">底圖大小<input id="mapScaleRange" type="range" min="60" max="180" value="100" oninput="setMapScalePercent(this.value)"><span id="mapScaleText">100%</span></label>
        <label class="blue upload-label">更換底圖<input type="file" accept="image/*" onchange="handleBaseMapUpload(event)"></label>
        <button class="green" onclick="saveRackPositions()">儲存櫃位座標</button><button class="green" onclick="saveZonePolygons()">儲存區域框線</button><button class="yellow" onclick="resetZonePolygons()">重設區域框線</button>
      </span>
    </div>
    <div class="zone-summary">${buildZoneSummary()}</div>
    <div class="position-help">操作：拖拉機櫃至底圖任意位置；各區虛線框可直接拖曳移動，拖拉角點可形成不特定多邊形；「底圖縮小/放大」只改變上傳底圖的長寬大小，不改變各機櫃方格定位點。按「儲存櫃位座標」後，由 C# API 寫入 MSSQL。</div>
    <div id="roomBaseMap" class="room-base-map"${baseStyle}>
      <div class="map-compass">N</div>
      ${zoneFrames}
      ${overlayCells}
      <div id="rackTooltip" class="rack-tooltip hidden"></div>
    </div>`;
  enableRackDrag();
  enableZonePolygonEdit();
  await loadMapConfig();
  loadWorkflowQueue().catch(()=>{});
  if(!currentRack){
    const defRack = racks.find(x => String(x.rackNo || x.RackNo).toUpperCase() === 'A01') || racks[0];
    const defRackNo = (defRack?.rackNo || defRack?.RackNo || 'A01');
    const defStatus = (defRack?.status || defRack?.Status || 'Green');
    await openRack(defRackNo, defStatus, 1);
  }
}


function enableRackDrag(){
  const base = document.getElementById('roomBaseMap');
  if(!base) return;
  let dragging = null;
  base.querySelectorAll('.gis-rack').forEach(btn => {
    btn.addEventListener('pointerdown', ev => {
      dragging = btn;
      btn.setPointerCapture(ev.pointerId);
      ev.preventDefault();
    });
    btn.addEventListener('pointermove', ev => {
      if(dragging !== btn) return;
      const rect = base.getBoundingClientRect();
      const x = Math.max(0, Math.min(100, ((ev.clientX - rect.left) / rect.width) * 100));
      const y = Math.max(0, Math.min(100, ((ev.clientY - rect.top) / rect.height) * 100));
      btn.style.left = `${x}%`;
      btn.style.top = `${y}%`;
      btn.dataset.x = x.toFixed(2);
      btn.dataset.y = y.toFixed(2);
    });
    btn.addEventListener('pointerup', () => dragging = null);
    btn.addEventListener('pointercancel', () => dragging = null);
  });
}

async function saveRackPositions(){
  const items = Array.from(document.querySelectorAll('#roomBaseMap .gis-rack')).map(x => ({
    rackNo: x.dataset.rack,
    x: Number(x.dataset.x),
    y: Number(x.dataset.y)
  }));
  try{
    await fetch(`${api}/api/racks/positions`, {
      method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify({ positions: items, scaleRatio: mapZoom })
    });
    alert(`已儲存 ${items.length} 筆櫃位座標與底圖比例尺 ${Math.round(mapZoom*100)}%，可與第二層立體機櫃互動。`);
  }catch(err){
    alert('座標儲存失敗：' + err.message);
  }
}

function handleBaseMapUpload(e){
  const file = e.target.files && e.target.files[0];
  if(!file) return;
  const reader = new FileReader();
  reader.onload = function(){
    const url = String(reader.result);
    localStorage.setItem('dcimRoomBaseMap', url);
    const base = document.getElementById('roomBaseMap');
    if(base) base.style.backgroundImage = `url('${url}')`;
  };
  reader.readAsDataURL(file);
}

function shortStatusText(st){
  if(st === 'Red') return '警示';
  if(st === 'Yellow') return '途中';
  if(st === 'Gray') return '可申請';
  if(st === 'LightBlue') return '已預約';
  return '正常';
}

function resolve3USpan(u){
  // 跨 3U 規則：以最下面那一 U 為主代號；上方 2U 留白不標號，但點選仍回到最下面 U。
  const bottoms = [1,4,7,10,13,16,19,22,25,28,31,34,37,40];
  let bottom = bottoms[0];
  for(const b of bottoms){ if(u >= b && u <= b + 2){ bottom = b; break; } }
  return { bottomU: bottom, isBottom: u === bottom };
}

function markRackFloating(rackNo){
  document.querySelectorAll('.gis-rack').forEach(x=>x.classList.remove('rack-floating-focus'));
  const el = document.querySelector(`.gis-rack[data-rack="${rackNo}"]`);
  if(el){
    el.classList.add('rack-floating-focus');
    el.scrollIntoView({behavior:'smooth', block:'center', inline:'center'});
  }
}

async function searchRackAndOpen(){
  const rackInput = document.getElementById('rackSearchInput');
  const assetInput = document.getElementById('assetSearchInput');
  const rackNo = (rackInput?.value || '').trim().toUpperCase();
  const assetNo = (assetInput?.value || '').trim().toUpperCase();
  if(!rackNo && !assetNo){ alert('請輸入機櫃代號或伺服器財產編號。'); return; }
  let targetRackNo = rackNo;
  let targetU = 1;
  try{
    const r = await getJson(`${api}/api/racks/search?rackNo=${encodeURIComponent(rackNo)}&assetNo=${encodeURIComponent(assetNo)}`);
    if(!r.found && !r.Found){ alert(r.message || r.Message || '查無資料'); return; }
    targetRackNo = (r.rackNo || r.RackNo || rackNo).toUpperCase();
    targetU = Number(r.u || r.U || 1);
  }catch(e){
    if(!rackNo){ alert('API查詢失敗，且未輸入機櫃代號：' + e.message); return; }
  }
  const rack = allRacks.find(x => String(x.rackNo || x.RackNo).toUpperCase() === targetRackNo);
  if(!rack){ alert('查無櫃位代號：' + targetRackNo); return; }
  const status = rack.status || rack.Status || 'Green';
  markRackFloating(targetRackNo);
  switchTab('rackTab');
  await openRack(targetRackNo, status, targetU);
}

async function toggleMapFullscreen(){
  const el = document.getElementById('rackTab') || document.getElementById('roomBaseMap');
  if(!el) return;
  if(!document.fullscreenElement){
    await openRack(currentRack || 'A01', currentRackStatus || 'Green', 1);
    el.requestFullscreen?.();
  }else{
    document.exitFullscreen?.();
  }
}

function setMapZoom(factor){
  mapZoom = Math.max(0.6, Math.min(1.8, Math.round(mapZoom * factor * 100) / 100));
  applyMapZoom();
}

function setMapScalePercent(value){
  mapZoom = Math.max(0.6, Math.min(1.8, Number(value || 100) / 100));
  applyMapZoom();
}

function applyMapZoom(){
  const el = document.getElementById('roomBaseMap');
  if(el){
    // P3 修正：只改變「上傳底圖/背景底圖」的長寬大小。
    // 不再使用 transform: scale()，避免連同 .gis-rack 機櫃方格一起被縮放或造成定位點偏移。
    const pct = Math.round(mapZoom * 100);
    el.style.transform = '';
    el.style.transformOrigin = '';
    el.style.marginBottom = '';
    el.style.backgroundSize = `${pct}% ${pct}%`;
    el.style.backgroundRepeat = 'no-repeat';
    el.style.backgroundPosition = 'center center';
    el.dataset.baseMapScale = String(pct);
  }
  const range = document.getElementById('mapScaleRange');
  const text = document.getElementById('mapScaleText');
  if(range) range.value = String(Math.round(mapZoom * 100));
  if(text) text.textContent = `${Math.round(mapZoom * 100)}%`;
}

async function loadMapConfig(){
  try{
    const c = await getJson(`${api}/api/racks/map-config`);
    mapZoom = Number(c.scaleRatio || c.ScaleRatio || 1);
    applyMapZoom();
  }catch(e){ applyMapZoom(); }
}

async function openReservedRack(rackNo){
  markRackFloating(rackNo);
  const rack = await getJson(`${api}/api/racks/${rackNo}`);
  await openRack(rackNo, 'LightBlue');
  showReservedApplyForm(rack.applyForm || rack.ApplyForm || { rackNo, status:'已預約上架' });
}

function showReservedApplyForm(f){
  showModal(`<h2>已預約上架申請單內容</h2>
    <table class="apply-table"><tbody>
      <tr><th>申請單號</th><td>${escapeHtml(f.applyNo || f.ApplyNo || '')}</td></tr>
      <tr><th>櫃位</th><td>${escapeHtml(f.rackNo || f.RackNo || '')}</td></tr>
      <tr><th>U位置</th><td>${escapeHtml(f.uLocation || f.ULocation || '待審核分配')}</td></tr>
      <tr><th>申請人</th><td>${escapeHtml(f.applicant || f.Applicant || '')}</td></tr>
      <tr><th>申請單位</th><td>${escapeHtml(f.applicantDepartment || f.ApplicantDepartment || '')}</td></tr>
      <tr><th>設備資產標籤</th><td>${escapeHtml(f.assetNo || f.AssetNo || '')}</td></tr>
      <tr><th>設備名稱</th><td>${escapeHtml(f.deviceName || f.DeviceName || '')}</td></tr>
      <tr><th>預計進入機房日期</th><td>${escapeHtml(f.expectedInDate || f.ExpectedInDate || '')}</td></tr>
      <tr><th>申請原因</th><td>${escapeHtml(f.reason || f.Reason || '')}</td></tr>
      <tr><th>狀態</th><td><span class="tag LightBlue">${escapeHtml(f.status || f.Status || '已預約上架')}</span></td></tr>
    </tbody></table>`);
}

async function openRack(rackNo, rackStatus, focusU){
  markRackFloating(rackNo);
  currentRack = rackNo;
  currentRackStatus = rackStatus || 'Green';
  currentMerge = await loadRackMerge(rackNo);
  currentManualStatuses = await loadManualStatuses(rackNo);
  document.getElementById('rackTitle').innerHTML = `<b>${rackNo}</b> 第二層：立體第${rackNo}機櫃：有 42U 櫃位 / 第一層狀態：<span class="tag ${currentRackStatus}">${statusText(currentRackStatus)}</span>
    <button class="yellow small" onclick="openMergeDialog()">機櫃伺服器合併功能</button>
    <button class="blue small" onclick="openManualStatusDialog()">設定狀態值</button>`;
  await refreshSystemIntro(rackNo);
  const rows = [];
  for(let u=RACK_U_COUNT; u>=1; u--){
    const st = resolveEffectiveStatus(currentRackStatus, u);
    const merged = isUnitMerged(u);
    const isMaster = merged && Number(currentMerge.mergeMasterU || currentMerge.MergeMasterU) === u;
    const hideIntro = merged && !isMaster;
    const mergeCls = merged ? 'u-merged' : '';
    const masterCls = isMaster ? 'u-merge-master' : '';
    const code = `U${String(u).padStart(2,'0')}`;
    const txt = hideIntro ? '' : `${statusText(st)}｜${code} 獨立狀態`;
    rows.push(`<div class="u-row ${st} ${mergeCls} ${masterCls}" data-u="${u}" onclick="loadDevice('${rackNo}',${u})"><span>${code}</span><span>${txt}</span></div>`);
  }
  document.getElementById('rack42u').innerHTML = rows.join('');
  const wf = await getJson(`${api}/api/workflow/current/${rackNo}`);
  document.getElementById('workflowPanel').innerHTML = machineRoomRecordTable([wf]);
  await loadDevice(rackNo, Number(focusU || 1));
}

function resolveDeviceStatusByRack(rackStatus, u){
  // 規則(1)：第一層綠色 -> 第二層不得出現紅/黃；第一層紅色 -> 第二層不得出現黃色。
  if(rackStatus === 'Green') return 'Green';
  if(rackStatus === 'Red') return (u % 6 === 0 || u % 11 === 0) ? 'Red' : 'Green';
  if(rackStatus === 'Yellow') return (u % 5 === 0 || u % 8 === 0) ? 'Yellow' : 'Green';
  if(rackStatus === 'Gray') return 'Gray';
  if(rackStatus === 'LightBlue') return 'LightBlue';
  return 'Green';
}

function statusText(st){
  return st === 'Red' ? '紅色：斷網' : st === 'Yellow' ? '黃色更新在途中' : st === 'Gray' ? '灰色尚可申請之櫃位' : st === 'LightBlue' ? '淺藍色：已被預約上架' : '綠色正常';
}

function switchTab(tabId){
  document.querySelectorAll('.tab-pane').forEach(x => x.classList.remove('active'));
  document.querySelectorAll('.nav-link').forEach(x => x.classList.remove('active'));
  const pane = document.getElementById(tabId);
  if(pane) pane.classList.add('active');
  const btn = document.querySelector(`.nav-link[data-tab="${tabId}"]`);
  if(btn) btn.classList.add('active');
}

async function loadDevice(rackNo,u){
  markUFocus(u);
  const d = await getJson(`${api}/api/racks/${rackNo}/u/${u}`);
  if(!d.status || !d.Status){ d.status = resolveEffectiveStatus(currentRackStatus, u); }
  d.status = d.status || d.Status;
  lastDevice = d;
  const showYellow = d.status === 'Yellow';
  const showRed = d.status === 'Red';
  document.getElementById('deviceDetail').innerHTML = `
    <div class="health">${d.healthPercent}%</div>
    <p><b>${d.deviceName}</b></p>
    <p>設備識別碼 HID：<b>${d.hid}</b></p>
    <p>IP：${d.ip}</p>
    <p>使用網系：${networkBadge(d.networkType || d.NetworkType || '軍網')}</p>
    <p>狀態：<span class="tag ${d.status}">${statusText(d.status)}</span></p>
    ${showYellow ? partLifeWarningBlock(d) : ''}
    <p>保管人：<b>${d.custodian}</b></p>
    <p>所屬單位：<b>${d.ownerDepartment}</b></p>
    <div class="device-actions">
      ${showYellow ? `<button class="yellow" onclick="showApplyAttachmentFromDevice()">更新在途中：進出機房申請表</button>` : ''}
      ${showRed ? `<button class="red" onclick="showDeviceApply('${d.rackNo}',${d.u})">待更新：設備進出機房申請表申請</button>` : ''}
      ${d.status === 'Gray' ? `<button class="blue" onclick="showGrayRackApply('${d.rackNo}',${d.u})">尚可申請：新增上櫃申請</button>` : ''}
      ${d.status === 'LightBlue' ? `<button class="lightblue" onclick="openReservedRack('${d.rackNo}')">已預約上架：查看申請單</button>` : ''}
    </div>
    ${showYellow ? inTransitRecordBlock(d) : ''}
    <h3>零件 BOM 表</h3>
    <table class="bom-table"><thead><tr><th>零件</th><th>狀態</th><th>上次更換時間</th></tr></thead><tbody>
      ${d.parts.map(p=>`<tr><td>${p.partName}</td><td>${p.status}</td><td>${p.lastReplaceTime}</td></tr>`).join('')}
    </tbody></table>`;
}

function networkBadge(type){
  const t = type || '軍網';
  const cls = t === '民網' ? 'Civil' : t === '專網' ? 'Special' : 'Military';
  return `<span class="network-badge ${cls}">${t}</span>`;
}

function partLifeWarningBlock(d){
  const life = getPartLifeInfo(d);
  const warn = (life.availableMonths - life.usedMonths) < 1;
  const cls = warn ? '' : ' ok';
  return `<div class="part-life-box${cls}">
    <div class="part-life-text">已使用年限：${life.usedYearsText} / 可使用年限：${life.availableYearsText}；差超過年限：${life.overLimitText}</div>
    ${warn ? `<div class="life-warning">警示：可使用年限 - 已使用年限 &lt; 1 個月，請立即更新零組件。</div><button class="yellow" onclick="showUpdateApplyForm()">請更新</button>` : `<div>剩餘可用月數：${life.remainingMonths} 個月</div>`}
  </div>`;
}

function getPartLifeInfo(d){
  const usedMonths = d.u % 2 === 0 ? 35.5 : 24;
  const availableMonths = d.u % 2 === 0 ? 36 : 48;
  return {
    usedMonths,
    availableMonths,
    remainingMonths: Math.max(0, Math.round((availableMonths - usedMonths) * 10) / 10),
    overLimitText: usedMonths > availableMonths ? `超過${Math.round((usedMonths - availableMonths) * 10) / 10}個月` : '尚未超過',
    usedYearsText: `${Math.floor(usedMonths/12)}年${Math.round(usedMonths%12)}個月`,
    availableYearsText: `${Math.floor(availableMonths/12)}年${availableMonths%12}個月`
  };
}

function showUpdateApplyForm(){
  const d = lastDevice || { rackNo:'R04', u:40, hid:'HID-R04-U40', deviceName:'R04-U40 應用伺服器', applicant:'黃雅婷', applicantDepartment:'資訊處-應用系統科', custodian:'王小明', ownerDepartment:'資訊處-系統維運科' };
  const life = getPartLifeInfo(d);
  const applyStatus = (d.applyStatus || d.status || '').toString();
  showModal(`<h2>更新申請單</h2>
    <table class="update-apply-table"><tbody>
      <tr><th>更新申請單號</th><td>UPD-${buildApplyNo(d)}</td></tr>
      <tr><th>設備識別碼 HID</th><td><b>${applyStatus.indexOf('尚可申請')>=0 ? '' : d.hid}</b></td></tr>
      <tr><th>櫃位/U位</th><td>${d.rackNo} / U${String(d.u).padStart(2,'0')}</td></tr>
      <tr><th>零組件年限</th><td>已使用年限：${life.usedYearsText} / 可使用年限：${life.availableYearsText}</td></tr>
      <tr><th>申請原因</th><td>零組件可使用年限不足 1 個月，申請更新。</td></tr>
      <tr><th>申請人/單位</th><td>${d.applicant || '黃雅婷'} / ${d.applicantDepartment || '資訊處-應用系統科'}</td></tr>
      <tr><th>保管人/所屬單位</th><td>${applyStatus.indexOf('尚可申請')>=0 ? '' : ((d.custodian || '王小明') + ' / ' + (d.ownerDepartment || '資訊處-系統維運科'))}</td></tr>
    </tbody></table>
    <div class="device-actions"><button class="green" onclick="closeModal()">送出測試申請</button></div>`);
}

function inTransitRecordBlock(d){
  const applyNo = buildApplyNo(d);
  return `<h3>在途中記錄</h3>
    <table class="transit-table"><thead><tr><th>申請單號</th><th>設備HID</th><th>預計進入日期</th><th>備註</th><th class="action-col">操作</th></tr></thead><tbody>
      <tr>
        <td>${applyNo}</td>
        <td>${d.hid}</td>
        <td>2026-05-06</td>
        <td id="remark-${applyNo}">等待機房窗口確認進場時段。</td>
        <td><button class="blue small" onclick="editRemark('${applyNo}')">修改備註</button></td>
      </tr>
    </tbody></table>`;
}

function editRemark(applyNo){
  const el = document.getElementById(`remark-${applyNo}`);
  const oldText = el ? el.innerText : '';
  const html = `<h2>修改在途中記錄備註</h2>
    <p>申請單號：<b>${applyNo}</b></p>
    <textarea id="remarkEditor" class="remark-editor">${escapeHtml(oldText)}</textarea>
    <div class="device-actions"><button class="blue" onclick="saveRemark('${applyNo}')">儲存備註</button><button onclick="closeModal()">取消</button></div>`;
  showModal(html);
}

function saveRemark(applyNo){
  const val = document.getElementById('remarkEditor').value;
  const el = document.getElementById(`remark-${applyNo}`);
  if(el) el.innerText = val || '無備註';
  closeModal();
}

async function loadWorkflowQueue(){
  const dateInput = document.getElementById('workflowDate');
  const dateValue = dateInput?.value || new Date().toISOString().substring(0,10);
  if(dateInput && !dateInput.value) dateInput.value = dateValue;
  const data = await getJson(`${api}/api/workflow/queue?date=${encodeURIComponent(dateValue)}`);
  document.getElementById('workflowPanel').innerHTML = machineRoomRecordTable(data);
}

function machineRoomRecordTable(data){
  return `<table class="wf-table"><thead><tr><th>審查狀態</th><th>申請單</th><th>櫃位</th><th>申請人/單位</th><th>備註</th><th>更新時間</th><th>明細/PDF</th><th>列印</th></tr></thead><tbody>
    ${data.map(x=>`<tr>
      <td>${reviewBadge(x)}</td>
      <td>${x.id}</td>
      <td>${x.rackNo}</td>
      <td>${x.applicant}</td>
      <td>${x.remark || ''}</td>
      <td>${x.updatedAt}</td>
      <td><button class="blue small" onclick='showRecordDetail(${JSON.stringify(x)})'>明細</button></td>
      <td><button class="green small" onclick='printRecord(${JSON.stringify(x)})'>列印</button></td>
    </tr>`).join('')}
  </tbody></table><p>審查狀態簡化顯示：<span class="review Pending">審查中</span> / <span class="review Rejected">已駁回</span> / <span class="review Approved">已通過</span>。按「明細」才顯示哪一關待審中或在哪一關被駁回。</p>`;
}

function reviewBadge(x){
  const status = x.reviewStatus || (x.status === '正常' ? 'Approved' : x.status === '待更新' ? 'Rejected' : 'Pending');
  const text = status === 'Approved' ? '已通過' : status === 'Rejected' ? '已駁回' : '審查中';
  return `<span class="review ${status}">${text}</span>`;
}

function showRecordDetail(x){
  const url = x.pdfUrl || '/attachments/apply-form-demo.pdf';
  showModal(`<h2>機房進出記錄明細</h2>
    <table class="apply-table"><tbody>
      <tr><th>申請單號</th><td>${x.id}</td></tr>
      <tr><th>櫃位</th><td>${x.rackNo}</td></tr>
      <tr><th>審查關卡</th><td>第${x.stepNo}關：${x.stepName}</td></tr>
      <tr><th>申請人/單位</th><td>${x.applicant}</td></tr>
      <tr><th>審查狀態</th><td>${reviewBadge(x)}</td></tr>
      <tr><th>關卡明細</th><td>${escapeHtml(x.reviewText || '')}</td></tr>
      <tr><th>備註</th><td>${x.remark || ''}</td></tr>
      <tr><th>PDF電子檔</th><td><button class="blue" onclick="openPdfPopup(event, '${url}')">彈出PDF電子檔</button></td></tr>
    </tbody></table>
    <div class="device-actions"><button class="green" onclick='printRecord(${JSON.stringify(x)})'>列印本筆記錄</button></div>`);
}

function printRecord(x){
  const w = window.open('', 'printMachineRoomRecord', 'width=900,height=720,scrollbars=yes,resizable=yes');
  w.document.write(`<html><head><title>${x.id} 機房進出記錄</title><style>body{font-family:Microsoft JhengHei,Arial;padding:24px}table{width:100%;border-collapse:collapse}th,td{border:1px solid #777;padding:8px;text-align:left}th{background:#eef6ff}.badge{font-weight:bold}</style></head><body>
    <h1>機房進出記錄列印</h1>
    <table><tbody>
      <tr><th>申請單號</th><td>${x.id}</td></tr>
      <tr><th>櫃位</th><td>${x.rackNo}</td></tr>
      <tr><th>關卡</th><td>第${x.stepNo}關：${x.stepName}</td></tr>
      <tr><th>申請人/單位</th><td>${x.applicant}</td></tr>
      <tr><th>審查狀態</th><td class="badge">${x.reviewText || ''}</td></tr>
      <tr><th>備註</th><td>${x.remark || ''}</td></tr>
      <tr><th>更新時間</th><td>${x.updatedAt}</td></tr>
    </tbody></table>
    <p>PDF電子檔：${x.pdfUrl || '/attachments/apply-form-demo.pdf'}</p>
  </body></html>`);
  w.document.close();
  w.focus();
  w.print();
}

async function loadLogs(category){
  const data = await getJson(`${api}/api/logs/${category}?take=100`);
  const target = category === 'UserLog' ? 'userLogPanel' : 'logPanel';
  document.getElementById(target).innerHTML = `<h3>${category}</h3><table class="log-table"><thead><tr><th>時間戳</th><th>等級</th><th>訊息</th><th>執行IP</th></tr></thead><tbody>
    ${data.map(x=>`<tr><td>${x.timeStamp}</td><td>${x.level}</td><td>${x.message}</td><td>${x.executeIp}</td></tr>`).join('')}
  </tbody></table>`;
}

function showApplyAttachment(){
  const d = lastDevice || {
    hid: 'HID-R04-U40', rackNo: currentRack || 'R04', u: 40, applicant: '黃雅婷', applicantDepartment: '資訊處-應用系統科',
    deviceName: 'R04-U40 應用伺服器', custodian:'王小明', ownerDepartment:'資訊處-系統維運科'
  };
  showApplyForm(d, '更新在途中');
}

function showApplyAttachmentFromDevice(){
  if(lastDevice){
    const panel = document.getElementById('transitPanel');
    if(panel) panel.innerHTML = inTransitRecordBlock(lastDevice);
  }
  showApplyForm(lastDevice, '更新在途中');
}

function buildApplyNo(d){
  return `WF-20260505-${String((d.u || 1) + 100).padStart(3,'0')}`;
}

function showApplyForm(d, applyStatus){
  const applyNo = buildApplyNo(d);
  showModal(`<h2>進出機房申請表</h2>
    <table class="apply-table"><tbody>
      <tr><th>申請單號</th><td>${applyStatus.indexOf('尚可申請')>=0 ? '' : applyNo}</td></tr>
      <tr><th>設備識別碼 HID</th><td><b>${applyStatus.indexOf('尚可申請')>=0 ? '' : d.hid}</b></td></tr>
      <tr><th>櫃位/U位</th><td>${d.rackNo} / U${String(d.u).padStart(2,'0')}</td></tr>
      <tr><th>設備名稱</th><td>${applyStatus.indexOf('尚可申請')>=0 ? '' : d.deviceName}</td></tr>
      <tr><th>申請人</th><td>${applyStatus.indexOf('尚可申請')>=0 ? '' : (d.applicant || '黃雅婷')}</td></tr>
      <tr><th>申請單位</th><td>${applyStatus.indexOf('尚可申請')>=0 ? '' : (d.applicantDepartment || '資訊處-應用系統科')}</td></tr>
      <tr><th>保管人/所屬單位</th><td>${applyStatus.indexOf('尚可申請')>=0 ? '' : ((d.custodian || '王小明') + ' / ' + (d.ownerDepartment || '資訊處-系統維運科'))}</td></tr>
      <tr><th>預計進入機房日期</th><td>2026-05-06</td></tr>
      <tr><th>狀態</th><td>${applyStatus}</td></tr>
      <tr><th>附件</th><td><a href="/attachments/apply-form-demo.pdf" target="_blank" onclick="openPdfPopup(event, '/attachments/apply-form-demo.pdf')">申請單PDF電子檔</a></td></tr>
    </tbody></table>`);
}

function openPdfPopup(e, url){
  if(e) e.preventDefault();
  window.open(url, 'applyPdfPopup', 'width=900,height=720,scrollbars=yes,resizable=yes');
}

function showGrayRackApply(rackNo,u){
  const d = lastDevice || { rackNo, u, hid:'', applicant:'', applicantDepartment:'', deviceName:'', custodian:'', ownerDepartment:''};
  showApplyForm(d, '尚可申請之櫃位');
}

function showDeviceApply(rackNo,u){
  const d = lastDevice || { rackNo, u, hid:`HID-${rackNo}-U${String(u).padStart(2,'0')}`, applicant:'張國銘', applicantDepartment:'資料中心-基礎設施科', deviceName:`${rackNo}-U${String(u).padStart(2,'0')} 應用伺服器`, custodian:'陳美玲', ownerDepartment:'資料中心-機房管理科'};
  showApplyForm(d, '待更新');
}
function markUFocus(u){
  document.querySelectorAll('.u-row').forEach(x=>x.classList.remove('u-floating-focus'));
  document.querySelectorAll(`.u-row[data-u="${u}"]`).forEach(x=>x.classList.add('u-floating-focus'));
}
function showModal(html){document.getElementById('modalContent').innerHTML=html;document.getElementById('modal').classList.remove('hidden');}
function closeModal(){document.getElementById('modal').classList.add('hidden');}
function escapeHtml(s){return String(s).replace(/[&<>"]/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]));}

loadRacks().catch(err=>{document.getElementById('rackMap').innerHTML = `<div class="tag Red">${err.message}</div>`});


// 2026-06-01 IntroRacks：依目前第一層按下之櫃位編號，讀寫 RacksMaster.IntroRacks
async function refreshSystemIntro(rackNo){
    let text = "";
    let owner = "";
    try{
      const r = await getJson(`${api}/api/racks/${rackNo || "DEFAULT"}/sysinfo`);
      text = r.introRacks || r.IntroRacks || r.sysInfo || r.SysInfo || "";
    }catch(e){}
    const rack = allRacks.find(x => String(x.rackNo || x.RackNo).toUpperCase() === String(rackNo || '').toUpperCase());
    owner = (rack?.rackOwner || rack?.RackOwner || currentRackOwner || '');
    if(!owner && lastDevice) owner = lastDevice.custodian || lastDevice.Custodian || '';
    currentRackIntro = text;
    currentRackOwner = owner;
    document.querySelectorAll('.system-intro-line').forEach(el=>{
        el.innerHTML = `<div class="system-intro-box">
          <div class="intro-row"><b>${escapeHtml(rackNo || '未選取櫃位')}：${renderSystemInfo(text)}</b><span class="system-intro-edit" onclick="editSystemIntro()">［編輯］</span></div>
          <div class="intro-row">保管人：<b id="rackOwnerText">${escapeHtml(owner || '尚未設定')}</b><span class="system-intro-edit" onclick="editRackOwner()">［編輯］</span></div>
          ${buildStatusLinesHtml(rackNo || currentRack, currentRackStatus)}
          <div class="intro-row intro-blank">&nbsp;</div>
        </div>`;
    });
}

function renderSystemInfo(text){
    const clean = String(text || '').trim();
    if(!clean) return '<span class="muted">尚無系統介紹</span>';
    return clean.split('#').filter(x => x.trim().length > 0).map(x => `&lt;${escapeHtml(x.trim())}&gt;`).join('<br/>');
}

async function editSystemIntro(){
    const rackNo = currentRack || "DEFAULT";
    let text = "機防盤點自動化系統";
    try{ const r = await getJson(`${api}/api/racks/${rackNo}/sysinfo`); text = r.introRacks || r.IntroRacks || r.sysInfo || r.SysInfo || text; }catch(e){}
    const content = `
        <h2>編輯系統介紹：${escapeHtml(rackNo)}</h2>
        <p style="font-family:'DFKai-SB','標楷體','KaiTi',serif;font-size:16px;font-weight:900;">寫入資料表 RacksMaster，欄位 IntroRacks；輸入 # 會於網頁顯示時自動換行。</p>
        <textarea id="systemIntroText" class="remark-editor">${escapeHtml(text)}</textarea>
        <div class="device-actions">
            <button class="blue" onclick="saveSystemIntroText()">儲存</button>
            <button class="yellow" onclick="closeModal()">取消</button>
        </div>`;
    showModal(content);
}
async function saveSystemIntroText(){
    const rackNo = currentRack || "DEFAULT";
    const value = document.getElementById('systemIntroText')?.value || '機防盤點自動化系統';
    try{
      await fetch(`${api}/api/racks/${rackNo}/sysinfo`, {method:"POST", headers:{"Content-Type":"application/json"}, body:JSON.stringify({rackNo:rackNo, introRacks:value})});
    }catch(e){ console.warn(e); }
    await refreshSystemIntro(rackNo);
    closeModal();
}

function editRackOwner(){
  const rackNo = currentRack || 'DEFAULT';
  showModal(`<h2>編輯保管人：${escapeHtml(rackNo)}</h2>
    <p>儲存後同步更新資料庫 RacksMaster.RackOwner。</p>
    <input id="rackOwnerEditor" class="rack-search-input" style="width:100%" value="${escapeHtml(currentRackOwner || '')}" />
    <div class="device-actions"><button class="blue" onclick="saveRackOwner()">儲存</button><button class="yellow" onclick="closeModal()">取消</button></div>`);
}

async function saveRackOwner(){
  const rackNo = currentRack || 'DEFAULT';
  const value = document.getElementById('rackOwnerEditor')?.value || '';
  await fetch(`${api}/api/racks/${rackNo}/owner`, {method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({rackNo, rackOwner:value})});
  currentRackOwner = value;
  const rack = allRacks.find(x => String(x.rackNo || x.RackNo).toUpperCase() === rackNo.toUpperCase());
  if(rack) rack.rackOwner = value;
  await refreshSystemIntro(rackNo);
  closeModal();
}



async function loadRackMerge(rackNo){
  try{return await getJson(`${api}/api/racks/${rackNo}/merge`);}catch(e){return {isMerged:false, units:[], mergeMasterU:0, mergeGroupId:''};}
}
function mergeUnits(){ return (currentMerge.units || currentMerge.Units || []).map(Number); }
function isUnitMerged(u){ return !!(currentMerge.isMerged ?? currentMerge.IsMerged) && mergeUnits().includes(Number(u)); }
function openMergeDialog(){
  const units = mergeUnits();
  const rows = [];
  for(let u=RACK_U_COUNT; u>=1; u--){
    rows.push(`<label class="merge-unit"><input type="checkbox" value="${u}" ${units.includes(u)?'checked':''}> U${String(u).padStart(2,'0')}</label>`);
  }
  showModal(`<h2>機櫃伺服器合併功能：${escapeHtml(currentRack)}</h2>
    <label class="inline-check"><input id="mergeEnabled" type="checkbox" ${(currentMerge.isMerged || currentMerge.IsMerged)?'checked':''}>是否合併</label>
    <div class="merge-grid">${rows.join('')}</div>
    <p>按下「確定修改」後，被勾選的 U 位只保留最小 U 的伺服器系統介紹，其它 U 隱藏介紹，並以粗體橘黃色線框標示。</p>
    <div class="device-actions"><button class="blue" onclick="saveMergeSettings()">確定修改</button><button class="yellow" onclick="closeModal()">取消</button></div>`);
}
async function saveMergeSettings(){
  const enabled = !!document.getElementById('mergeEnabled')?.checked;
  const units = Array.from(document.querySelectorAll('.merge-unit input:checked')).map(x=>Number(x.value));
  currentMerge = await (await fetch(`${api}/api/racks/${currentRack}/merge`, {method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({rackNo:currentRack, isMerged:enabled, units})})).json();
  closeModal();
  await openRack(currentRack, currentRackStatus, Number(currentMerge.mergeMasterU || currentMerge.MergeMasterU || 1));
}

async function loadApplySearch(){
  const applicant = document.getElementById('applySearchApplicant')?.value || '';
  const custodian = document.getElementById('applySearchCustodian')?.value || '';
  const date = document.getElementById('applySearchDate')?.value || '';
  const qs = new URLSearchParams();
  if(applicant) qs.set('applicant', applicant);
  if(custodian) qs.set('custodian', custodian);
  if(date) qs.set('date', date);
  const data = await getJson(`${api}/api/workflow/applications?${qs.toString()}`);
  document.getElementById('applySearchPanel').innerHTML = applicationSearchTable(data);
}
function clearApplySearch(){ ['applySearchApplicant','applySearchCustodian','applySearchDate'].forEach(id=>{const el=document.getElementById(id); if(el) el.value='';}); loadApplySearch(); }
function applicationSearchTable(data){
  return `<table class="wf-table"><thead><tr><th>申請單號</th><th>申請者</th><th>保管者</th><th>設備</th><th>櫃位</th><th>日期</th><th>第一關</th><th>第二關</th><th>第三關</th><th>目前狀態</th><th>明細</th></tr></thead><tbody>
    ${data.map(x=>`<tr><td>${escapeHtml(x.id||'')}</td><td>${escapeHtml(x.applicant||'')}</td><td>${escapeHtml(x.custodian||'')}</td><td>${escapeHtml(x.deviceName||'')}</td><td>${escapeHtml(x.rackNo||'')}</td><td>${escapeHtml(x.applyDate||'')}</td><td>${stepBadge(x,1)}</td><td>${stepBadge(x,2)}</td><td>${stepBadge(x,3)}</td><td>${reviewBadge(x)}</td><td><button class="blue small" onclick='showRecordDetail(${JSON.stringify(x)})'>查看</button></td></tr>`).join('')}
  </tbody></table>`;
}
function stepBadge(x, step){
  const s = Number(x.reviewStep || x.stepNo || 1);
  const st = x.reviewStatus || 'Pending';
  if(st === 'Approved' || s > step) return '<span class="review Approved">已通過</span>';
  if(st === 'Rejected' && s === step) return '<span class="review Rejected">已駁回</span>';
  if(s === step) return '<span class="review Pending">審查中</span>';
  return '<span class="review Pending">未開始</span>';
}


// 2026-06-12 V6：Excel盤點表 / 登入按鈕管理 / Menu-API-URL 設定
function downloadInventoryExcel(){
  window.location.href = `${api}/api/inventory/excel`;
}

async function loadUiAdmin(){
  await loadLoginButtonConfig();
  await loadMenuApiUrls();
}

async function loadLoginButtonConfig(){
  try{
    const c = await getJson(`${api}/api/ui-admin/login-button`);
    setValue('loginButtonText', c.buttonText || c.ButtonText || '登入');
    setValue('loginButtonColor', c.buttonColor || c.ButtonColor || '#7dd3fc');
    setValue('loginSuccessText', c.successText || c.SuccessText || '登入通過');
    setValue('loginSuccessColor', c.successColor || c.SuccessColor || '#22c55e');
    setValue('loginModifiedBy', c.modifiedBy || c.ModifiedBy || '管理者');
    renderManagedLoginButton(false);
  }catch(e){ console.warn(e); renderManagedLoginButton(false); }
}

function renderManagedLoginButton(success){
  const btn = document.getElementById('managedLoginButton');
  if(!btn) return;
  const text = document.getElementById(success ? 'loginSuccessText' : 'loginButtonText')?.value || (success ? '登入通過' : '登入');
  const color = document.getElementById(success ? 'loginSuccessColor' : 'loginButtonColor')?.value || (success ? '#22c55e' : '#7dd3fc');
  btn.textContent = text;
  btn.style.backgroundColor = color;
  btn.style.color = success ? '#052e16' : '#082f49';
}

function simulateLoginSuccess(){ renderManagedLoginButton(true); }

async function saveLoginButtonConfig(){
  const body = {
    buttonText: getValue('loginButtonText','登入'),
    buttonColor: getValue('loginButtonColor','#7dd3fc'),
    successText: getValue('loginSuccessText','登入通過'),
    successColor: getValue('loginSuccessColor','#22c55e'),
    modifiedBy: getValue('loginModifiedBy','管理者')
  };
  await fetch(`${api}/api/ui-admin/login-button`, { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(body) });
  renderManagedLoginButton(false);
  alert('已儲存登入按鈕設定。');
}

async function loadMenuApiUrls(){
  const target = document.getElementById('menuApiUrlTable');
  if(!target) return;
  try{
    const rows = await getJson(`${api}/api/ui-admin/menus`);
    target.innerHTML = `<table class="apply-table"><thead><tr><th>排序</th><th>Menu文字</th><th>API-URL</th><th>啟用</th><th>修改人</th><th>操作</th></tr></thead><tbody>${rows.map(m=>{
      const id = m.id ?? m.Id;
      const menuText = m.menuText || m.MenuText || '';
      const apiUrl = m.apiUrl || m.ApiUrl || '';
      const sortNo = m.sortNo ?? m.SortNo ?? 1;
      const isEnabled = (m.isEnabled ?? m.IsEnabled) ? true : false;
      const modifiedBy = m.modifiedBy || m.ModifiedBy || '管理者';
      return `<tr><td>${sortNo}</td><td>${escapeHtml(menuText)}</td><td>${escapeHtml(apiUrl)}</td><td>${isEnabled ? '啟用' : '停用'}</td><td>${escapeHtml(modifiedBy)}</td><td><button class="blue small" onclick="editMenuApiUrl(${id},'${jsEsc(menuText)}','${jsEsc(apiUrl)}',${sortNo},${isEnabled},'${jsEsc(modifiedBy)}')">編輯</button><button class="red small" onclick="deleteMenuApiUrl(${id})">刪除</button></td></tr>`;
    }).join('')}</tbody></table>`;
  }catch(e){ target.innerHTML = `<span class="tag Red">Menu設定載入失敗：${escapeHtml(e.message)}</span>`; }
}

function editMenuApiUrl(id, text, url, sortNo, enabled, modifiedBy){
  setValue('menuId', id);
  setValue('menuText', text);
  setValue('menuApiUrl', url);
  setValue('menuSortNo', sortNo);
  setValue('menuModifiedBy', modifiedBy || '管理者');
  const ck = document.getElementById('menuIsEnabled');
  if(ck) ck.checked = !!enabled;
}

function clearMenuForm(){
  setValue('menuId', 0); setValue('menuText',''); setValue('menuApiUrl',''); setValue('menuSortNo',1); setValue('menuModifiedBy','管理者');
  const ck = document.getElementById('menuIsEnabled'); if(ck) ck.checked = true;
}

async function saveMenuApiUrl(){
  const body = {
    id: Number(getValue('menuId','0')),
    menuText: getValue('menuText','未命名功能'),
    apiUrl: getValue('menuApiUrl','/api/racks'),
    sortNo: Number(getValue('menuSortNo','1')),
    isEnabled: !!document.getElementById('menuIsEnabled')?.checked,
    modifiedBy: getValue('menuModifiedBy','管理者')
  };
  await fetch(`${api}/api/ui-admin/menus`, { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(body) });
  clearMenuForm();
  await loadMenuApiUrls();
  alert('已儲存 Menu-API-URL 設定。');
}

async function deleteMenuApiUrl(id){
  if(!confirm('確定刪除這筆 Menu-API-URL？')) return;
  const by = encodeURIComponent(getValue('menuModifiedBy','管理者'));
  await fetch(`${api}/api/ui-admin/menus/${id}?modifiedBy=${by}`, { method:'DELETE' });
  await loadMenuApiUrls();
}

function setValue(id, value){ const el = document.getElementById(id); if(el) el.value = value; }
function getValue(id, fallback){ const el = document.getElementById(id); return (el && String(el.value).trim()) ? String(el.value).trim() : fallback; }
function jsEsc(s){ return String(s || '').replace(/\\/g,'\\\\').replace(/'/g,"\\'").replace(/\n/g,' '); }
['loginButtonText','loginButtonColor','loginSuccessText','loginSuccessColor'].forEach(id=>{
  document.addEventListener('input', ev => { if(ev.target && ev.target.id === id) renderManagedLoginButton(false); });
});
