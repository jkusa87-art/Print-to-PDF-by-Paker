// Print to PDF by Paker – wersja w przeglądarce.
// Zamienia zdjęcia, dokumenty Word (DOCX), pliki tekstowe, HTML i PDF w jeden plik PDF.
// Wszystko liczone na urządzeniu użytkownika (pdf-lib, fontkit, mammoth) – pliki nigdzie nie są wysyłane.
import { officeToHtml, OFFICE_EXT } from './office.js';
import { CODES, NAMES, MORE } from './i18n-more.js';
export const VERSION = '1.1.0';
// aplikacja na Androida udostępnia most PakerHost (zapis, udostępnianie, druk, wydruki z drukarki)
const host = window.PakerHost || null;
const send = m => host.postMessage(JSON.stringify(m));

const { PDFDocument, rgb } = window.PDFLib;
const $ = id => document.getElementById(id);

// ───────────────────────── teksty ─────────────────────────
const T = {
  pl: {
    howTo: "Jak to działa", howOffline: "Do obejrzenia instrukcji potrzebny jest internet.",
    appName: "Drukuj do PDF by Paker", appShort: "Drukuj do PDF",
    tagline: 'drukuje i konwertuje do PDF', dropTitle: 'Upuść tutaj pliki',
    dropText: 'Zdjęcia, dokumenty i pliki PDF – zrobię z nich jeden PDF', pick: 'Wybierz pliki',
    filesTitle: 'Pliki do PDF', addMore: '+ Dodaj pliki', orderHint: 'Strony powstaną w tej kolejności. Strzałkami zmienisz kolejność.',
    pageSize: 'Rozmiar strony', sizeA4: 'A4', sizeLetter: 'Letter (USA)', sizeFit: 'Jak zdjęcie (bez marginesów)',
    orient: 'Orientacja', orientAuto: 'Automatycznie', orientPortrait: 'Pionowo', orientLandscape: 'Poziomo',
    margins: 'Marginesy', marginNormal: 'Normalne', marginSmall: 'Małe', marginNone: 'Brak', fileName: 'Nazwa pliku',
    make: 'Utwórz PDF', clear: 'Wyczyść listę',
    privacy: 'Wszystko dzieje się na Twoim urządzeniu – pliki nie są nigdzie wysyłane. Po pierwszym otwarciu działa też bez internetu.',
    fullVersion: 'Pełna wersja – wirtualna drukarka PDF dla każdego programu w Windows:',
    free: 'Darmowy dla wszystkich – także firm, szkół i urzędów.', dropOverlay: 'Upuść pliki, aby dodać je do PDF',
    up: 'W górę', down: 'W dół', remove: 'Usuń',
    kPdf: 'PDF', kImage: 'Zdjęcie / obraz', kDocx: 'Dokument Word', kText: 'Plik tekstowy', kHtml: 'Strona HTML', kOffice: 'Dokument', kPrint: 'Wydruk',
    saveAs: 'Zapisz…', share: 'Udostępnij', openPdf: 'Otwórz', printPdf: 'Drukuj', made: 'PDF gotowy: {f} ({p} str.)', saved: 'Zapisano: {f}',
    printerTitle: 'Drukarka w każdej aplikacji', printerText: 'Wybierz Drukuj i drukarkę „Print to PDF by Paker”. Nie ma jej na liście? Włącz ją w ustawieniach drukowania.', printerBtn: 'Ustawienia drukowania',
    settings: 'Ustawienia', theme: 'Motyw', themeSystem: 'Systemowy', themeLight: 'Jasny', themeDark: 'Ciemny', language: 'Język', close: 'Zamknij',
    feedback: 'Prześlij uwagi', fbText: 'Napisz, co poprawić. Zrzut ekranu dołączy się sam do e-maila.', fbMail: 'E-mail (Gmail)', checkUpdate: 'Sprawdź aktualizacje', project: 'Projekt na GitHubie',
    upToDate: 'Masz najnowszą wersję ({v})', updAvail: 'Nowa wersja {v} – zaktualizować?', updating: 'Pobieranie… {p}%', updFail: 'Nie udało się sprawdzić aktualizacji', allowInstall: 'Włącz zgodę na instalowanie i spróbuj ponownie',
    unsupported: 'Tego formatu nie da się zamienić w przeglądarce – pominięty',
    unsupportedOffice: 'Starszy format .doc/.xls/.ppt – otwórz plik i wydrukuj go na drukarce Print to PDF by Paker – pominięty',
    working: 'Tworzę PDF… {i} z {n}: {f}', done: 'Gotowe: {f} ({p} str.) – plik został pobrany.',
    nothing: 'Żaden plik nie nadaje się do PDF.', failedFile: 'Nie udało się dodać pliku {f}: {e}',
    encrypted: 'PDF chroniony hasłem – pominięty', combined: 'Polaczone',
  },
  en: {
    howTo: "How it works", howOffline: "You need an internet connection to view the guide.",
    appName: "Print to PDF by Paker", appShort: "Print to PDF",
    tagline: 'prints and converts to PDF', dropTitle: 'Drop files here',
    dropText: 'Photos, documents and PDF files – I will make one PDF out of them', pick: 'Choose files',
    filesTitle: 'Files for the PDF', addMore: '+ Add files', orderHint: 'Pages are created in this order. Use the arrows to reorder.',
    pageSize: 'Page size', sizeA4: 'A4', sizeLetter: 'Letter (US)', sizeFit: 'Same as image (no margins)',
    orient: 'Orientation', orientAuto: 'Automatic', orientPortrait: 'Portrait', orientLandscape: 'Landscape',
    margins: 'Margins', marginNormal: 'Normal', marginSmall: 'Small', marginNone: 'None', fileName: 'File name',
    make: 'Create PDF', clear: 'Clear list',
    privacy: 'Everything happens on your device – files are never uploaded. Works offline after the first visit.',
    fullVersion: 'Full version – a virtual PDF printer for every Windows program:',
    free: 'Free for everyone – including companies, schools and public offices.', dropOverlay: 'Drop files to add them to the PDF',
    up: 'Up', down: 'Down', remove: 'Remove',
    kPdf: 'PDF', kImage: 'Photo / image', kDocx: 'Word document', kText: 'Text file', kHtml: 'HTML page', kOffice: 'Document', kPrint: 'Printout',
    saveAs: 'Save…', share: 'Share', openPdf: 'Open', printPdf: 'Print', made: 'PDF ready: {f} ({p} pages)', saved: 'Saved: {f}',
    printerTitle: 'A printer in every app', printerText: 'Choose Print and the “Print to PDF by Paker” printer. Not on the list? Enable it in printing settings.', printerBtn: 'Printing settings',
    settings: 'Settings', theme: 'Theme', themeSystem: 'System', themeLight: 'Light', themeDark: 'Dark', language: 'Language', close: 'Close',
    feedback: 'Send feedback', fbText: 'Tell us what to improve. A screenshot is attached to the e-mail automatically.', fbMail: 'E-mail (Gmail)', checkUpdate: 'Check for updates', project: 'Project on GitHub',
    upToDate: 'You have the latest version ({v})', updAvail: 'New version {v} – update?', updating: 'Downloading… {p}%', updFail: 'Could not check for updates', allowInstall: 'Allow installing and try again',
    unsupported: 'This format cannot be converted in the browser – skipped',
    unsupportedOffice: 'Old .doc/.xls/.ppt format – open the file and print it to the Print to PDF by Paker printer – skipped',
    working: 'Creating PDF… {i} of {n}: {f}', done: 'Done: {f} ({p} pages) – the file has been downloaded.',
    nothing: 'None of the files can be turned into a PDF.', failedFile: 'Could not add {f}: {e}',
    encrypted: 'Password-protected PDF – skipped', combined: 'Combined',
  },
};
CODES.forEach((c, i) => { T[c] = Object.fromEntries(Object.entries(MORE).map(([k, v]) => [k, v[i]])); });
// Język: wybrany ręcznie, inaczej systemowy, a gdy go nie ma na liście – angielski.
let lang = (() => {
  let saved = null; try { saved = localStorage.getItem('lang'); } catch {}
  if (NAMES[saved]) return saved;
  for (const tag of navigator.languages?.length ? navigator.languages : [navigator.language || 'en']) {
    const c = String(tag).toLowerCase().split(/[-_]/)[0];
    if (NAMES[c]) return c;
  }
  return 'en';
})();
const t = (k, v = {}) => (T[lang][k] || T.en[k] || k).replace(/\{(\w+)\}/g, (_, n) => v[n] ?? '');
for (const sel of [$('langBtn'), $('setLang')]) for (const [code, name] of Object.entries(NAMES)) sel.add(new Option(name, code));
function applyLang() {
  document.documentElement.lang = lang;
  document.title = t('appName');
  document.querySelectorAll('[data-i18n]').forEach(el => { el.textContent = t(el.dataset.i18n); });
  $('langBtn').value = lang;
  $('setLang').value = lang;
  render();
}
function chooseLang(l) { lang = l; try { localStorage.setItem('lang', lang); } catch {} applyLang(); }
$('langBtn').onchange = e => chooseLang(e.target.value);
$('ver').textContent = VERSION;

// ───────────────────────── rozpoznanie plików ─────────────────────────
const IMG = /\.(jpe?g|png|webp|gif|bmp|avif|svg|ico|jfif)$/i;
const TEXT = /\.(txt|text|md|markdown|csv|tsv|log|json|xml|ini|cfg|conf|ya?ml|js|ts|css|py|java|c|cpp|h|cs|sql|sh|bat|ps1)$/i;
const OFFICE = /\.(xlsx?|pptx?|doc|odt|ods|odp|rtf|pages|numbers|key)$/i;
function kindOf(f) {
  const n = f.name, ty = f.type || '';
  if (/\.pdf$/i.test(n) || ty === 'application/pdf') return 'pdf';
  if (/\.docx$/i.test(n)) return 'docx';
  if (OFFICE_EXT.test(n)) return 'sheet';
  if (/\.html?$/i.test(n) || ty === 'text/html') return 'html';
  if (IMG.test(n) || ty.startsWith('image/')) return 'image';
  if (TEXT.test(n) || ty.startsWith('text/')) return 'text';
  if (OFFICE.test(n)) return 'office';
  return 'other';
}
const KIND_LABEL = { pdf: 'kPdf', image: 'kImage', docx: 'kDocx', text: 'kText', html: 'kHtml', sheet: 'kOffice' };

// ───────────────────────── lista plików ─────────────────────────
let items = []; // {file, kind, url?}
const fmtSize = b => b < 1024 ? b + ' B' : b < 1048576 ? (b / 1024).toFixed(0) + ' KB' : (b / 1048576).toFixed(1) + ' MB';

function addFiles(files) {
  for (const f of files) {
    const kind = kindOf(f);
    items.push({ file: f, kind, url: kind === 'image' ? URL.createObjectURL(f) : null, queueId: f.queueId });
  }
  if (!$('optName').value && items.length) {
    const base = items.length === 1 ? items[0].file.name.replace(/\.[^.]+$/, '') : t('combined');
    $('optName').value = base + '.pdf';
  }
  $('status').textContent = '';
  $('result').hidden = true;
  render();
}
function render() {
  $('work').hidden = items.length === 0;
  $('drop').hidden = items.length > 0;
  const ol = $('list');
  ol.textContent = '';
  items.forEach((it, i) => {
    const li = document.createElement('li');
    const ok = KIND_LABEL[it.kind];
    if (!ok) li.className = 'err';
    const th = it.url ? Object.assign(document.createElement('img'), { src: it.url, alt: '' })
                      : Object.assign(document.createElement('div'), { textContent: (it.file.name.split('.').pop() || '?').slice(0, 4).toUpperCase() });
    th.className = 'thumb';
    const info = ok ? `${t(ok)} · ${fmtSize(it.file.size)}` : t(it.kind === 'office' ? 'unsupportedOffice' : 'unsupported');
    li.innerHTML = `<span class="num">${i + 1}.</span>`;
    li.append(th);
    const meta = document.createElement('div'); meta.className = 'meta';
    meta.innerHTML = '<div class="name"></div><div class="info"></div>';
    meta.querySelector('.name').textContent = it.file.name;
    meta.querySelector('.info').textContent = info;
    li.append(meta);
    const btns = document.createElement('div'); btns.className = 'btns';
    const mk = (txt, title, fn, dis) => { const b = document.createElement('button'); b.textContent = txt; b.title = title; b.setAttribute('aria-label', title); b.disabled = !!dis; b.onclick = fn; btns.append(b); };
    mk('↑', t('up'), () => { [items[i - 1], items[i]] = [items[i], items[i - 1]]; render(); }, i === 0);
    mk('↓', t('down'), () => { [items[i + 1], items[i]] = [items[i], items[i + 1]]; render(); }, i === items.length - 1);
    mk('✕', t('remove'), () => { dropQueued(it); if (it.url) URL.revokeObjectURL(it.url); items.splice(i, 1); if (!items.length) $('optName').value = ''; render(); });
    li.append(btns);
    ol.append(li);
  });
}

$('pickBtn').onclick = () => $('fileInput').click();
$('addBtn').onclick = () => $('fileInput').click();
$('fileInput').onchange = e => { addFiles([...e.target.files]); e.target.value = ''; };
$('clearBtn').onclick = () => { items.forEach(it => { dropQueued(it); it.url && URL.revokeObjectURL(it.url); }); items = []; $('result').hidden = true; $('optName').value = ''; $('status').textContent = ''; render(); };
$('drop').addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); $('fileInput').click(); } });

let dragDepth = 0;
const hasFiles = e => [...(e.dataTransfer?.types || [])].includes('Files');
window.addEventListener('dragenter', e => { if (!hasFiles(e)) return; e.preventDefault(); dragDepth++; $('dropOverlay').hidden = false; });
window.addEventListener('dragover', e => { if (hasFiles(e)) e.preventDefault(); });
window.addEventListener('dragleave', () => { if (--dragDepth <= 0) { dragDepth = 0; $('dropOverlay').hidden = true; } });
window.addEventListener('drop', e => {
  dragDepth = 0; $('dropOverlay').hidden = true;
  if (!hasFiles(e)) return;
  e.preventDefault();
  addFiles([...e.dataTransfer.files]);
});
// wklejanie zdjęć ze schowka (Ctrl+V)
window.addEventListener('paste', e => {
  const fs = [...(e.clipboardData?.files || [])];
  if (fs.length) addFiles(fs);
});

// ───────────────────────── składanie PDF ─────────────────────────
const SIZES = { a4: [595.28, 841.89], letter: [612, 792] };
const MARGINS = { normal: 50, small: 24, none: 0 };
let fontCache = null;
async function fonts(doc) {
  if (!fontCache) {
    const get = f => fetch('lib/' + f).then(r => r.arrayBuffer());
    fontCache = await Promise.all(['DejaVuSans.ttf', 'DejaVuSans-Bold.ttf', 'DejaVuSansMono.ttf'].map(get));
  }
  doc.registerFontkit(window.fontkit);
  const [reg, bold, mono] = await Promise.all(fontCache.map(b => doc.embedFont(b, { subset: true })));
  return { reg, bold, mono };
}

function pageDims(opts, wide) {
  let [w, h] = SIZES[opts.size] || SIZES.a4;
  const land = opts.orient === 'landscape' || (opts.orient === 'auto' && wide);
  return land ? [h, w] : [w, h];
}

// Obraz → bajty PNG/JPEG do pdf-lib (z obrotem wg EXIF, każdy format, który zna przeglądarka)
async function imageBytes(file) {
  const url = URL.createObjectURL(file);
  try {
    const img = await new Promise((res, rej) => { const im = new Image(); im.onload = () => res(im); im.onerror = () => rej(new Error('image')); im.src = url; });
    let w = img.naturalWidth || 1200, h = img.naturalHeight || 900;
    if (/\.svg$/i.test(file.name) || file.type === 'image/svg+xml') { const k = 2000 / Math.max(w, h); w *= k; h *= k; }
    const MAX = 4096, k = Math.min(1, MAX / Math.max(w, h));
    w = Math.max(1, Math.round(w * k)); h = Math.max(1, Math.round(h * k));
    const c = document.createElement('canvas'); c.width = w; c.height = h;
    const g = c.getContext('2d');
    const photo = /\.(jpe?g|jfif|avif|heic)$/i.test(file.name) || /jpeg|avif|heic/.test(file.type);
    if (photo) { g.fillStyle = '#fff'; g.fillRect(0, 0, w, h); }
    g.drawImage(img, 0, 0, w, h);
    const type = photo ? 'image/jpeg' : 'image/png';
    const blob = await new Promise(r => c.toBlob(r, type, 0.92));
    return { bytes: new Uint8Array(await blob.arrayBuffer()), jpeg: photo, w, h };
  } finally { URL.revokeObjectURL(url); }
}

async function addImage(doc, file, opts) {
  const im = await imageBytes(file);
  const emb = im.jpeg ? await doc.embedJpg(im.bytes) : await doc.embedPng(im.bytes);
  if (opts.size === 'fit') {
    const k = 0.75; // 96 dpi → punkty
    const p = doc.addPage([im.w * k, im.h * k]);
    p.drawImage(emb, { x: 0, y: 0, width: im.w * k, height: im.h * k });
    return;
  }
  const [W, H] = pageDims(opts, im.w > im.h);
  const m = MARGINS[opts.margin];
  const s = Math.min((W - 2 * m) / im.w, (H - 2 * m) / im.h, 2);
  const p = doc.addPage([W, H]);
  p.drawImage(emb, { x: (W - im.w * s) / 2, y: (H - im.h * s) / 2, width: im.w * s, height: im.h * s });
}

async function addPdf(doc, file) {
  let src;
  try { src = await PDFDocument.load(await file.arrayBuffer()); }
  catch (e) { if (/encrypt/i.test(String(e))) throw new Error(t('encrypted')); throw e; }
  const pages = await doc.copyPages(src, src.getPageIndices());
  pages.forEach(p => doc.addPage(p));
}

// Prosty skład tekstu: akapity, nagłówki, listy, obrazy – z zawijaniem wierszy
const clean = s => String(s).replace(/\s+/g, ' ').replace(/[\u0000-\u001F\u007F]/g, '');
class Writer {
  constructor(doc, f, opts) {
    this.doc = doc; this.f = f;
    const [W, H] = pageDims({ ...opts, size: opts.size === 'fit' ? 'a4' : opts.size }, false);
    this.W = W; this.H = H; this.m = Math.max(MARGINS[opts.margin], 36);
    this.page = null;
  }
  newPage() { this.page = this.doc.addPage([this.W, this.H]); this.y = this.H - this.m; }
  ensure(h) { if (!this.page || this.y - h < this.m) this.newPage(); }
  space(h) { if (this.page) this.y -= h; }
  text(str, { font = this.f.reg, size = 11, indent = 0, gap = 4, color = rgb(0.1, 0.1, 0.12), lead = 1.35 } = {}) {
    str = String(str).replace(/\t/g, '    ').replace(/[\u0000-\u0008\u000B-\u001F\u007F]/g, '');
    const maxW = this.W - 2 * this.m - indent, lh = size * lead;
    const lines = [];
    for (const raw of str.split(/\r?\n/)) {
      if (raw === '') { lines.push(''); continue; }
      let line = '';
      for (const word of raw.split(/(\s+)/)) {
        const tryLine = line + word;
        if (font.widthOfTextAtSize(tryLine, size) <= maxW) { line = tryLine; continue; }
        if (line.trim()) lines.push(line.trimEnd());
        line = word.trimStart();
        while (font.widthOfTextAtSize(line, size) > maxW) {   // bardzo długie słowo
          let n = line.length;
          while (n > 1 && font.widthOfTextAtSize(line.slice(0, n), size) > maxW) n--;
          lines.push(line.slice(0, n)); line = line.slice(n);
        }
      }
      lines.push(line);
    }
    for (const l of lines) {
      this.ensure(lh);
      if (l) this.page.drawText(l, { x: this.m + indent, y: this.y - size, size, font, color });
      this.y -= lh;
    }
    this.y -= gap;
  }
  table(rows) {
    const cols = Math.max(0, ...rows.map(r => r.length));
    if (!cols) return;
    const size = cols > 8 ? 7 : cols > 5 ? 8 : 9.5, pad = 3, lh = size * 1.3, font = this.f.reg;
    const full = this.W - 2 * this.m;
    const want = Array.from({ length: cols }, (_, i) => Math.min(220, Math.max(24, ...rows.slice(0, 200).map(r => font.widthOfTextAtSize(clean(r[i] || ''), size) + 2 * pad))));
    const k = Math.min(1, full / want.reduce((a, b) => a + b, 0));
    const widths = want.map(x => x * k);
    const wrap = (s, max) => {
      const out = []; let line = '';
      for (const ch of clean(s)) {
        if (font.widthOfTextAtSize(line + ch, size) <= max || !line) { line += ch; continue; }
        const cut = line.lastIndexOf(' ');
        if (cut > 0) { out.push(line.slice(0, cut)); line = line.slice(cut + 1) + ch; } else { out.push(line); line = ch; }
      }
      out.push(line);
      return out;
    };
    for (const r of rows) {
      const cells = widths.map((wd, i) => wrap(r[i] || '', wd - 2 * pad));
      const maxLines = Math.floor((this.H - 2 * this.m - 2 * pad) / lh);
      const hgt = Math.min(maxLines, Math.max(...cells.map(c => c.length))) * lh + 2 * pad;
      this.ensure(hgt);
      let x = this.m;
      cells.forEach((c, i) => {
        this.page.drawRectangle({ x, y: this.y - hgt, width: widths[i], height: hgt, borderWidth: 0.5, borderColor: rgb(0.7, 0.7, 0.72) });
        c.slice(0, maxLines).forEach((l, j) => l && this.page.drawText(l, { x: x + pad, y: this.y - pad - size - j * lh, size, font, color: rgb(0.1, 0.1, 0.12) }));
        x += widths[i];
      });
      this.y -= hgt;
    }
    this.y -= 8;
  }
  async image(bytes, jpeg, w, h) {
    const emb = jpeg ? await this.doc.embedJpg(bytes) : await this.doc.embedPng(bytes);
    const maxW = this.W - 2 * this.m, maxH = this.H - 2 * this.m;
    const s = Math.min(1, maxW / w, maxH / h) * 0.75 > 0 ? Math.min(0.75, maxW / w, maxH / h) : 0.75;
    this.ensure(h * s + 6);
    this.page.drawImage(emb, { x: this.m, y: this.y - h * s, width: w * s, height: h * s });
    this.y -= h * s + 8;
  }
}

function dropQueued(it) { if (host && it.queueId) send({ cmd: 'drop', id: it.queueId }); }

async function addText(doc, file, opts, f) {
  const w = new Writer(doc, f, opts);
  w.newPage();
  const txt = await file.text();
  const mono = !/\.(md|markdown|txt|text)$/i.test(file.name) || /\.(csv|tsv|log)$/i.test(file.name);
  w.text(txt, { font: mono ? f.mono : f.reg, size: mono ? 9.5 : 11, gap: 0 });
}

const HEAD = { H1: 20, H2: 17, H3: 15, H4: 13, H5: 12, H6: 12 };
async function writeDom(w, root, f) {
  const inlineText = el => el.textContent.replace(/\s+/g, ' ').trim();
  async function block(el, depth) {
    for (const n of el.childNodes) {
      if (n.nodeType === 3) { const s = n.textContent.replace(/\s+/g, ' ').trim(); if (s) w.text(s); continue; }
      if (n.nodeType !== 1) continue;
      const tag = n.tagName;
      if (/^(SCRIPT|STYLE|NOSCRIPT|TEMPLATE|HEAD|META|LINK)$/.test(tag)) continue;
      if (HEAD[tag]) { const s = inlineText(n); if (s) { w.space(6); w.text(s, { font: f.bold, size: HEAD[tag], gap: 6 }); } continue; }
      if (tag === 'IMG') { await img(n); continue; }
      if (tag === 'UL' || tag === 'OL') {
        let k = 1;
        for (const li of n.children) {
          if (li.tagName !== 'LI') continue;
          const own = [...li.childNodes].filter(c => !(c.nodeType === 1 && /^(UL|OL)$/.test(c.tagName))).map(c => c.textContent).join(' ').replace(/\s+/g, ' ').trim();
          w.text((tag === 'OL' ? k++ + '. ' : '• ') + own, { indent: 14 + depth * 16, gap: 2 });
          for (const sub of li.children) if (/^(UL|OL)$/.test(sub.tagName)) await block({ childNodes: [sub] }, depth + 1);
        }
        w.space(4); continue;
      }
      if (tag === 'TABLE') {
        w.table([...n.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent.trim())));
        continue;
      }
      if (tag === 'BR') { w.space(6); continue; }
      if (tag === 'HR') { w.space(8); continue; }
      if (/^(P|LI|PRE|BLOCKQUOTE|DT|DD|FIGCAPTION|CAPTION|ADDRESS)$/.test(tag)) {
        for (const im of n.querySelectorAll('img')) await img(im);
        const s = tag === 'PRE' ? n.textContent : inlineText(n);
        const allBold = n.children.length && [...n.children].every(c => /^(STRONG|B)$/.test(c.tagName)) && inlineText(n) === [...n.children].map(c => c.textContent).join('').replace(/\s+/g, ' ').trim();
        if (s) w.text(s, { font: tag === 'PRE' ? f.mono : allBold ? f.bold : f.reg, size: tag === 'PRE' ? 9.5 : 11, indent: tag === 'BLOCKQUOTE' ? 18 : 0, gap: 6 });
        else w.space(6);
        continue;
      }
      await block(n, depth); // DIV, SECTION, SPAN, A itd.
    }
  }
  async function img(el) {
    const src = el.getAttribute('src') || '';
    if (!src.startsWith('data:image/')) return;
    try {
      const blob = await (await fetch(src)).blob();
      const file = new File([blob], /jpeg|jpg/.test(blob.type) ? 'a.jpg' : 'a.png', { type: blob.type });
      const im = await imageBytes(file);
      await w.image(im.bytes, im.jpeg, im.w, im.h);
    } catch {}
  }
  await block(root, 0);
}

let mammothP = null;
function loadMammoth() {
  return mammothP ||= new Promise((res, rej) => {
    const s = document.createElement('script'); s.src = 'lib/mammoth.browser.min.js';
    s.onload = () => res(window.mammoth); s.onerror = () => rej(new Error('mammoth')); document.head.append(s);
  });
}
async function addDocx(doc, file, opts, f) {
  const mammoth = await loadMammoth();
  const { value } = await mammoth.convertToHtml({ arrayBuffer: await file.arrayBuffer() });
  const dom = new DOMParser().parseFromString(`<body>${value}</body>`, 'text/html');
  const w = new Writer(doc, f, opts); w.newPage();
  await writeDom(w, dom.body, f);
}
async function addHtml(doc, file, opts, f) {
  const dom = new DOMParser().parseFromString(await file.text(), 'text/html');
  const w = new Writer(doc, f, opts); w.newPage();
  const title = dom.querySelector('title')?.textContent.trim();
  if (title && !dom.querySelector('h1')) w.text(title, { font: f.bold, size: 18, gap: 8 });
  await writeDom(w, dom.body, f);
}

async function addOffice(doc, file, opts, f) {
  const html = await officeToHtml(file.name, await file.arrayBuffer());
  const dom = new DOMParser().parseFromString(`<body>${html}</body>`, 'text/html');
  const parts = dom.body.querySelectorAll(':scope > section');
  for (const part of parts.length ? parts : [dom.body]) {
    const wide = Math.max(0, ...[...part.querySelectorAll('tr')].map(r => r.children.length)) > 6 || /\.(pptx|ppsx|odp)$/i.test(file.name);
    const w = new Writer(doc, f, { ...opts, orient: opts.orient === 'auto' && wide ? 'landscape' : opts.orient });
    w.newPage();
    await writeDom(w, part, f);
  }
}

async function make() {
  const usable = items.filter(it => KIND_LABEL[it.kind]);
  const st = $('status');
  st.className = 'status';
  if (!usable.length) { st.textContent = t('nothing'); st.className = 'status err'; return; }
  const opts = { size: $('optSize').value, orient: $('optOrient').value, margin: $('optMargin').value };
  $('makeBtn').disabled = true;
  const doc = await PDFDocument.create();
  doc.setProducer('Print to PDF by Paker (web)'); doc.setCreator('Print to PDF by Paker');
  let f = null; const errors = [];
  try {
    for (let i = 0; i < usable.length; i++) {
      const it = usable[i];
      st.textContent = t('working', { i: i + 1, n: usable.length, f: it.file.name });
      await new Promise(r => setTimeout(r, 0));
      try {
        if (it.kind === 'pdf') await addPdf(doc, it.file);
        else if (it.kind === 'image') await addImage(doc, it.file, opts);
        else {
          f ||= await fonts(doc);
          if (it.kind === 'docx') await addDocx(doc, it.file, opts, f);
          else if (it.kind === 'html') await addHtml(doc, it.file, opts, f);
          else if (it.kind === 'sheet') await addOffice(doc, it.file, opts, f);
          else await addText(doc, it.file, opts, f);
        }
      } catch (e) { console.error(e); errors.push(t('failedFile', { f: it.file.name, e: e.message || e })); }
    }
    if (!doc.getPageCount()) throw new Error(errors.join(' ') || t('nothing'));
    const bytes = await doc.save();
    let name = ($('optName').value || t('combined') + '.pdf').trim().replace(/[\\/:*?"<>|]+/g, '_');
    if (!/\.pdf$/i.test(name)) name += '.pdf';
    if (host) {
      showResult(bytes, name);
      st.textContent = t('made', { f: name, p: doc.getPageCount() }) + (errors.length ? ' ' + errors.join(' ') : '');
      if (errors.length) st.className = 'status err';
      return;
    }
    const a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([bytes], { type: 'application/pdf' }));
    a.download = name; document.body.append(a); a.click(); a.remove();
    setTimeout(() => URL.revokeObjectURL(a.href), 60000);
    st.textContent = t('done', { f: name, p: doc.getPageCount() }) + (errors.length ? ' ' + errors.join(' ') : '');
    if (errors.length) st.className = 'status err';
  } catch (e) {
    st.textContent = String(e.message || e); st.className = 'status err';
  } finally { $('makeBtn').disabled = false; }
}
$('makeBtn').onclick = make;

// ───────────────────────── aplikacja ─────────────────────────
let result = null;
function showResult(bytes, name) { result = { bytes, name }; $('result').hidden = false; $('result').scrollIntoView({ block: 'nearest' }); }
function output(action) {
  if (!result) return;
  const id = 'r' + Date.now(), { bytes, name } = result;
  for (let i = 0; i < bytes.length; i += 0x30000) {
    let s = '';
    const part = bytes.subarray(i, i + 0x30000);
    for (let j = 0; j < part.length; j += 0x8000) s += String.fromCharCode(...part.subarray(j, j + 0x8000));
    send({ cmd: 'chunk', id, data: btoa(s) });
  }
  send({ cmd: action, id, name });
}
function setTheme(v) {
  if (v === 'system') delete document.documentElement.dataset.theme; else document.documentElement.dataset.theme = v;
  try { localStorage.setItem('theme', v); } catch {}
}
let version = '';
window.PakerPdf = {
  async receive(json) {
    const m = JSON.parse(json);
    if (m.event === 'files') {
      const files = [];
      for (const x of m.files) {
        const blob = await (await fetch(x.url)).blob();
        const file = new File([blob], x.name, { type: x.type || blob.type });
        if (x.queueId) file.queueId = x.queueId;
        files.push(file);
      }
      addFiles(files);
    } else if (m.event === 'saved') $('status').textContent = t('saved', { f: m.name });
    else if (m.event === 'info') { version = m.version; $('setVer').textContent = m.version; }
    else if (m.event === 'upToDate') $('updMsg').textContent = t('upToDate', { v: version });
    else if (m.event === 'update') { $('updMsg').textContent = ''; const run = () => send({ cmd: 'updateInstall' }); if (window.PakerWersja) window.PakerWersja.ask(m.version, m.current, run, m.manual); else if (confirm(t('updAvail', { v: m.version }))) run(); }
    else if (m.event === 'updateProgress') $('updMsg').textContent = t('updating', { p: m.percent });
    else if (m.event === 'updateFailed') $('updMsg').textContent = t('updFail');
    else if (m.event === 'updateNeedsPermission') $('updMsg').textContent = t('allowInstall');
    else if (m.event === 'error') { $('status').textContent = m.message; $('status').className = 'status err'; }
  },
};
if (host) {
  document.body.classList.add('app');
  $('printer').hidden = false;
  $('langBtn').hidden = true;
  $('saveBtn').onclick = () => output('save');
  $('shareBtn').onclick = () => output('share');
  $('openBtn').onclick = () => output('open');
  $('printBtn').onclick = () => output('print');
  $('printerBtn').onclick = () => send({ cmd: 'printSettings' });
  // jedna zębatka: standardowe okno ustawień ma przycisk „Ustawienia programu”
  window.PakerMoreSettings = () => $('settings').showModal();
  $('setClose').onclick = () => $('settings').close();
  $('setLang').onchange = e => chooseLang(e.target.value);
  let theme = 'system'; try { theme = localStorage.getItem('theme') || 'system'; } catch {}
  $('setTheme').value = theme; setTheme(theme);
  $('setTheme').onchange = e => setTheme(e.target.value);
  $('updBtn').onclick = () => send({ cmd: 'checkUpdate' });
  $('projBtn').onclick = () => send({ cmd: 'link', url: 'https://github.com/jkusa87-art/Print-to-PDF-by-Paker' });
  $('fbBtn').onclick = () => { $('settings').close(); setTimeout(() => { send({ cmd: 'screenshot' }); setTimeout(() => $('fb').showModal(), 150); }, 150); };
  $('fbClose').onclick = () => $('fb').close();
  $('fbMail').onclick = () => { send({ cmd: 'feedbackMail', text: $('fbInput').value }); $('fb').close(); };
}
if (!host && 'serviceWorker' in navigator) navigator.serviceWorker.register('sw.js').catch(() => {});
if ('launchQueue' in window) {
  window.launchQueue.setConsumer(async p => {
    if (!p.files?.length) return;
    addFiles(await Promise.all(p.files.map(h => h.getFile())));
  });
}
// animacja logo po najechaniu
{
  const logo = document.querySelector('img.logo[data-anim]');
  const still = logo.getAttribute('src'), anim = logo.dataset.anim;
  new Image().src = anim;
  const host = logo.closest('.top');
  host.addEventListener('mouseenter', () => { logo.src = anim + '?t=' + Date.now(); });
  host.addEventListener('mouseleave', () => { logo.src = still; });
  logo.addEventListener('touchstart', () => { logo.src = anim + '?t=' + Date.now(); }, { passive: true });
}
applyLang();
window.__print = { addFiles, make, get items() { return items; } };
if (host) send({ cmd: 'ready' });

// ───────────────────────── instrukcja „Jak to działa” (wspólna: pakersoft.com/pomoc) ─────────────────────────
$('howTo').onclick = () => {
  if (!navigator.onLine) { $('howMsg').textContent = t('howOffline'); return; }
  $('howMsg').textContent = '';
  const d = document.createElement('dialog'), dark = document.documentElement.dataset.theme ? document.documentElement.dataset.theme === 'dark' : matchMedia('(prefers-color-scheme: dark)').matches;
  d.id = 'guide';
  d.innerHTML = `<div class="ghead"><b></b><button type="button" class="gx">×</button></div><iframe src="https://pakersoft.com/pomoc/?app=print-to-pdf&embed=1&g=3&lang=${lang}&theme=${dark ? 'dark' : 'light'}"></iframe>`;
  d.querySelector('b').textContent = d.querySelector('iframe').title = t('howTo');
  const x = d.querySelector('.gx'); x.title = x.ariaLabel = t('close');
  d.onclick = e => { if (e.target === d || e.target === x) d.close(); };
  d.addEventListener('close', () => d.remove());
  document.body.append(d); d.showModal();
};
