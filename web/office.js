// Print to PDF by Paker – dokumenty biurowe (XLSX, PPTX, ODT, ODS, ODP, RTF) → prosty HTML.
// Wspólne dla Androida, przeglądarki i programu na Windows. Układ jest uproszczony: tekst, tabele i obrazy.
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

async function unzip(buf) {
  const u = new Uint8Array(buf), v = new DataView(buf);
  let e = u.length - 22;
  while (e >= 0 && v.getUint32(e, true) !== 0x06054b50) e--;
  if (e < 0) throw new Error('ZIP');
  const n = v.getUint16(e + 10, true);
  let p = v.getUint32(e + 16, true);
  const files = new Map();
  for (let i = 0; i < n; i++) {
    const method = v.getUint16(p + 10, true), size = v.getUint32(p + 20, true);
    const nl = v.getUint16(p + 28, true), xl = v.getUint16(p + 30, true), cl = v.getUint16(p + 32, true), off = v.getUint32(p + 42, true);
    const name = new TextDecoder().decode(u.subarray(p + 46, p + 46 + nl));
    const start = off + 30 + v.getUint16(off + 26, true) + v.getUint16(off + 28, true);
    files.set(name, { method, data: u.subarray(start, start + size) });
    p += 46 + nl + xl + cl;
  }
  const bytes = async name => {
    const f = files.get(name);
    if (!f) return null;
    if (f.method === 0) return f.data;
    const s = new Blob([f.data]).stream().pipeThrough(new DecompressionStream('deflate-raw'));
    return new Uint8Array(await new Response(s).arrayBuffer());
  };
  const xml = async name => {
    const b = await bytes(name);
    return b ? new DOMParser().parseFromString(new TextDecoder().decode(b), 'application/xml') : null;
  };
  return { files, bytes, xml };
}

const all = (node, local) => [...node.getElementsByTagNameNS('*', local)];
const kids = (node, local) => [...node.children].filter(c => c.localName === local);
const attr = (el, local) => { for (const a of el.attributes) if (a.localName === local) return a.value; return null; };

async function rels(zip, part) {
  const i = part.lastIndexOf('/');
  const dom = await zip.xml(`${part.slice(0, i)}/_rels/${part.slice(i + 1)}.rels`);
  const map = new Map();
  if (dom) for (const r of all(dom, 'Relationship')) {
    const target = r.getAttribute('Target');
    const path = target.startsWith('/') ? target.slice(1) : new URL(target, 'file:///' + part).pathname.slice(1);
    map.set(r.getAttribute('Id'), path);
  }
  return map;
}

async function imgTag(zip, path) {
  const ext = (path.split('.').pop() || '').toLowerCase();
  const mime = { png: 'image/png', jpg: 'image/jpeg', jpeg: 'image/jpeg', gif: 'image/gif', bmp: 'image/bmp', webp: 'image/webp' }[ext];
  const b = mime && await zip.bytes(path);
  if (!b) return '';
  let s = '';
  for (let i = 0; i < b.length; i += 0x8000) s += String.fromCharCode(...b.subarray(i, i + 0x8000));
  return `<p><img src="data:${mime};base64,${btoa(s)}"></p>`;
}

const table = rows => rows.length ? '<table>' + rows.map(r => '<tr>' + r.map(c => `<td>${esc(c)}</td>`).join('') + '</tr>').join('') + '</table>' : '';
const colIndex = ref => [...ref.replace(/\d+$/, '')].reduce((n, ch) => n * 26 + ch.charCodeAt(0) - 64, 0) - 1;

async function xlsx(zip) {
  const shared = await zip.xml('xl/sharedStrings.xml');
  const strings = shared ? all(shared, 'si').map(si => all(si, 't').filter(t => t.parentElement.localName !== 'rPh').map(t => t.textContent).join('')) : [];
  const styles = await zip.xml('xl/styles.xml');
  const dateStyle = [];
  if (styles) {
    const custom = new Map(all(styles, 'numFmt').map(f => [+f.getAttribute('numFmtId'), f.getAttribute('formatCode') || '']));
    const xfs = all(styles, 'cellXfs')[0];
    if (xfs) for (const x of kids(xfs, 'xf')) {
      const id = +x.getAttribute('numFmtId');
      dateStyle.push((id >= 14 && id <= 22) || /[dy]/i.test((custom.get(id) || '').replace(/"[^"]*"|\[[^\]]*\]|\\./g, '')));
    }
  }
  const wb = await zip.xml('xl/workbook.xml'), map = await rels(zip, 'xl/workbook.xml');
  let html = '';
  for (const sheet of all(wb, 'sheet')) {
    if (sheet.getAttribute('state') === 'hidden') continue;
    const dom = await zip.xml(map.get(attr(sheet, 'id')));
    if (!dom) continue;
    const rows = [];
    for (const row of all(dom, 'row')) {
      const cells = [];
      for (const c of kids(row, 'c')) {
        const type = c.getAttribute('t'), ref = c.getAttribute('r');
        let val = kids(c, 'v')[0]?.textContent ?? '';
        if (type === 's') val = strings[+val] ?? '';
        else if (type === 'inlineStr') val = all(c, 't').map(t => t.textContent).join('');
        else if (type === 'b') val = val === '1' ? 'TRUE' : 'FALSE';
        else if (val !== '' && (!type || type === 'n') && dateStyle[+c.getAttribute('s')]) {
          const d = new Date(Math.round((+val - 25569) * 86400000));
          val = d.toISOString().slice(0, +val % 1 ? 16 : 10).replace('T', ' ');
        } else if (val !== '' && (!type || type === 'n')) val = String(Math.round(+val * 1e10) / 1e10);
        const i = ref ? colIndex(ref) : cells.length;
        while (cells.length < i) cells.push('');
        cells[i] = val;
      }
      rows.push(cells);
    }
    while (rows.length && rows[rows.length - 1].every(c => !c)) rows.pop();
    const width = Math.max(0, ...rows.map(r => r.length));
    rows.forEach(r => { while (r.length < width) r.push(''); });
    if (rows.length && width) html += `<section><h2>${esc(sheet.getAttribute('name'))}</h2>${table(rows)}</section>`;
  }
  return html;
}

async function pptx(zip) {
  const pres = await zip.xml('ppt/presentation.xml'), map = await rels(zip, 'ppt/presentation.xml');
  let html = '', n = 0;
  for (const id of all(pres, 'sldId')) {
    const path = map.get([...id.attributes].find(a => a.localName === 'id' && a.namespaceURI)?.value);
    const dom = path && await zip.xml(path);
    if (!dom) continue;
    const r = await rels(zip, path);
    let body = '';
    for (const el of all(dom, '*')) {
      if (el.localName === 'txBody' && el.parentElement.localName === 'sp') {
        const title = /title/i.test(all(el.parentElement, 'ph')[0]?.getAttribute('type') || '');
        for (const p of kids(el, 'p')) {
          const s = all(p, 't').map(t => t.textContent).join('');
          if (s.trim()) body += title ? `<h2>${esc(s)}</h2>` : `<p>${esc(s)}</p>`;
        }
      } else if (el.localName === 'tbl') body += table(kids(el, 'tr').map(tr => kids(tr, 'tc').map(tc => all(tc, 't').map(t => t.textContent).join(''))));
      else if (el.localName === 'blip') { const t = r.get(attr(el, 'embed')); if (t) body += await imgTag(zip, t); }
    }
    html += `<section><h3>${++n}.</h3>${body}</section>`;
  }
  return html;
}

async function odf(zip) {
  const dom = await zip.xml('content.xml');
  const body = all(dom, 'body')[0];
  const text = el => [...el.childNodes].map(c => c.nodeType === 3 ? c.textContent
    : c.localName === 's' ? ' '.repeat(+attr(c, 'c') || 1) : c.localName === 'tab' ? '    ' : c.localName === 'line-break' ? '\n'
    : c.localName === 'frame' || c.localName === 'annotation' ? '' : text(c)).join('');
  async function walk(el) {
    let out = '';
    for (const c of el.children) {
      const k = c.localName;
      if (k === 'h') out += `<h${Math.min(+attr(c, 'outline-level') || 1, 4)}>${esc(text(c))}</h${Math.min(+attr(c, 'outline-level') || 1, 4)}>`;
      else if (k === 'p') {
        for (const im of all(c, 'image')) out += await imgTag(zip, attr(im, 'href') || '');
        const s = text(c);
        out += s.trim() ? `<p>${esc(s)}</p>` : '<br>';
        for (const box of all(c, 'text-box')) out += await walk(box);
      } else if (k === 'list') out += '<ul>' + (await Promise.all(kids(c, 'list-item').map(async li => `<li>${esc(all(li, 'p').map(text).join(' '))}</li>`))).join('') + '</ul>';
      else if (k === 'table') {
        const rows = [];
        for (const tr of all(c, 'table-row')) {
          const cells = [];
          for (const td of kids(tr, 'table-cell')) {
            const s = kids(td, 'p').map(text).join(' ');
            const rep = Math.min(+attr(td, 'number-columns-repeated') || 1, s ? 50 : 20);
            for (let i = 0; i < rep; i++) cells.push(s);
          }
          while (cells.length && !cells[cells.length - 1]) cells.pop();
          rows.push(cells);
        }
        while (rows.length && !rows[rows.length - 1].length) rows.pop();
        const width = Math.max(0, ...rows.map(r => r.length));
        rows.forEach(r => { while (r.length < width) r.push(''); });
        out += table(rows);
      } else if (k === 'page') out += `<section>${await walk(c)}</section>`;
      else out += await walk(c);
    }
    return out;
  }
  return walk(body);
}

function rtf(buf) {
  const src = new TextDecoder('latin1').decode(buf);
  if (!src.startsWith('{\\rtf')) throw new Error('RTF');
  const cp = /\\ansicpg(\d+)/.exec(src)?.[1] || '1250';
  const ansi = new TextDecoder('windows-' + (/^125\d$/.test(cp) ? cp : '1252'));
  const skip = /^(fonttbl|colortbl|stylesheet|info|pict|object|header|footer|headerl|headerr|footerl|footerr|listtable|listoverridetable|themedata|datastore|latentstyles|generator)$/;
  let out = '', depth = 0, hidden = 0, uc = 1, eat = 0;
  const put = s => { if (!hidden) out += s; };
  const re = /\\([a-z]+)(-?\d+)? ?|\\'([0-9a-f]{2})|\\([^a-z])|([{}])|[\r\n]+|([^\\{}\r\n]+)/gi;
  let m;
  while ((m = re.exec(src))) {
    if (m[5] === '{') depth++;
    else if (m[5] === '}') { depth--; if (hidden > depth) hidden = 0; }
    else if (m[1]) {
      if (skip.test(m[1])) hidden ||= depth;
      else if (m[1] === 'par' || m[1] === 'line' || m[1] === 'row') put('\n');
      else if (m[1] === 'tab' || m[1] === 'cell') put('    ');
      else if (m[1] === 'uc') uc = +m[2];
      else if (m[1] === 'u') { put(String.fromCharCode((+m[2] + 65536) % 65536)); eat = uc; }
    } else if (m[3]) { if (eat) eat--; else put(ansi.decode(new Uint8Array([parseInt(m[3], 16)]))); }
    else if (m[4]) { if (m[4] === '*') hidden ||= depth; else if ('\\{}'.includes(m[4])) put(m[4]); else if (m[4] === '~') put(' '); }
    else if (m[6]) { let s = m[6]; if (eat) { const k = Math.min(eat, s.length); s = s.slice(k); eat -= k; } put(s); }
  }
  return out.split('\n').map(l => l.trim() ? `<p>${esc(l)}</p>` : '<br>').join('');
}

export const OFFICE_EXT = /\.(xlsx|xlsm|pptx|ppsx|odt|ods|odp|rtf)$/i;

export async function officeToHtml(name, buf) {
  const ext = name.split('.').pop().toLowerCase();
  if (ext === 'rtf') return rtf(buf);
  const zip = await unzip(buf);
  if (ext === 'xlsx' || ext === 'xlsm') return xlsx(zip);
  if (ext === 'pptx' || ext === 'ppsx') return pptx(zip);
  return odf(zip);
}
