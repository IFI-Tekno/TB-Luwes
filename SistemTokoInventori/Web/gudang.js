// Layar Gudang: peta isi gudang seperti WizTree, dikelompokkan per rak, lengkap dengan mesin waktu.
let barang = [], rak = [], gerakan = [];     // keadaan sekarang, dan semua catatan keluar masuk
let mode = 'rak', dipilih = 0, hari = [];     // hari = daftar tanggal dari catatan pertama sampai hari ini

let zoom = '';        // kunci kelompok yang sedang diperbesar, '' = semua

const HARI_DIAM = 30;
const warna = b => TB.kategori[b.kategori][1];
const jumlahkan = (daftar, kolom) => daftar.reduce((n, d) => n + d[kolom], 0);
const slotDari = (jumlah, b) => Math.max(0, Math.ceil(Math.round(jumlah / b.isiPerSlot * 1e6) / 1e6));
const lokal = d => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

async function muat() {
  ({ barang, rak } = await TB.panggil('gudang'));
  gerakan = await TB.panggil('gerakan');
  barang.sort((a, b) => b.slot - a.slot);    // urutan dikunci di sini supaya kotak tidak melompat saat waktu digeser
  hari = [];
  const akhir = lokal(new Date());
  for (const d = new Date((gerakan[0]?.t.slice(0, 10) || akhir) + 'T12:00'); lokal(d) <= akhir; d.setDate(d.getDate() + 1)) hari.push(lokal(d));
  $('waktu').max = $('waktu').value = hari.length - 1;
  $('pilihTanggal').min = hari[0];
  $('pilihTanggal').max = akhir;
  tampil();
}

// ---------- Mesin waktu ----------
// Isi gudang pada akhir suatu tanggal = jumlah semua catatan sampai tanggal itu. Caranya sama dengan view v_Barang.
function keadaan() {
  const i = Number($('waktu').value);
  if (i >= hari.length - 1) return { lampau: false, barang, rak };
  const stok = {}, cacat = {};
  for (const g of gerakan) {
    if (g.t.slice(0, 10) > hari[i]) break;   // sudah urut tanggal
    stok[g.b] = (stok[g.b] || 0) + g.baik;
    cacat[g.b] = (cacat[g.b] || 0) + g.cacat;
  }
  const bulat = x => Math.round((x || 0) * 100) / 100 + 0;   // + 0 mengubah -0 menjadi 0
  const dulu = barang.map(b => ({ ...b, stok: bulat(stok[b.id]), cacat: bulat(cacat[b.id]), slot: slotDari(stok[b.id] || 0, b), slotCacat: slotDari(cacat[b.id] || 0, b) }));
  return { lampau: true, barang: dulu, rak: rak.map(r => ({ ...r, terisi: r.jenis === 'Bad stock' ? jumlahkan(dulu, 'slotCacat') : jumlahkan(dulu.filter(b => b.idRak === r.id), 'slot') })) };
}

let putaran = 0;
function putar() {
  if (putaran) { clearInterval(putaran); putaran = 0; $('btnPutar').textContent = '▶'; return; }
  if (Number($('waktu').value) >= hari.length - 1) $('waktu').value = 0;
  $('btnPutar').textContent = '❚❚';
  putaran = setInterval(() => { $('waktu').value = Number($('waktu').value) + 1; tampil(); if (Number($('waktu').value) >= hari.length - 1) putar(); }, 220);
}

// ---------- Menggambar semuanya ----------
function tampil() {
  const k = keadaan(), normal = k.rak.filter(r => r.jenis === 'Normal'), terisi = jumlahkan(normal, 'terisi'), kapasitas = jumlahkan(normal, 'kapasitas'), persen = Math.floor(terisi * 100 / kapasitas) || 0;
  $('persen').textContent = persen + '% terisi';
  $('terpakai').textContent = `${terisi} dari ${kapasitas} slot`;
  $('bar').style.cssText = `width:${Math.min(100, persen)}%;background:${persen >= 90 ? TB.warnaIsi(persen) : '#5DCAA5'}`;
  $('pilihTanggal').value = hari[$('waktu').value];
  $('tanggal').textContent = k.lampau ? 'Kembali ke sekarang' : 'Sekarang';
  document.body.classList.toggle('lampau', k.lampau);

  const penuh = k.rak.filter(r => TB.persenRak(r) >= 90);
  $('awas').hidden = !penuh.length;
  $('awas').className = 'awas' + (penuh.some(r => TB.persenRak(r) >= 100) ? ' penuh' : '');
  $('awas').textContent = 'Perhatikan: ' + penuh.map(r => `${r.nama} (${r.kode}) ${TB.persenRak(r) >= 100 ? 'penuh 100%' : 'hampir penuh ' + TB.persenRak(r) + '%'}`).join(', ');

  document.querySelectorAll('[data-mode]').forEach(t => t.setAttribute('aria-pressed', t.dataset.mode === mode));
  mode === 'denah' ? gambarDenah(k) : gambarPeta(k);
  tampilPanel(k);
  tampilTabel(k);
}

// ---------- Peta (treemap) ----------
// Membagi persegi panjang (x, y, w, h) untuk daftar [{ luas, ... }]. Daftar dibelah dua yang luasnya hampir sama,
// lalu tiap belahan dibagi lagi dengan cara yang sama (rekursif) sampai tersisa satu kotak.
function bagi(daftar, x, y, w, h) {
  if (daftar.length === 0) return [];
  if (daftar.length === 1) return [{ ...daftar[0], x, y, w, h }];
  const total = jumlahkan(daftar, 'luas');
  let kiri = daftar[0].luas, n = 1;
  while (n < daftar.length - 1 && kiri + daftar[n].luas / 2 < total / 2) kiri += daftar[n++].luas;
  const r = kiri / total, a = daftar.slice(0, n), b = daftar.slice(n);
  return w >= h
    ? [...bagi(a, x, y, w * r, h), ...bagi(b, x + w * r, y, w * (1 - r), h)]      // melebar: potong tegak
    : [...bagi(a, x, y, w, h * r), ...bagi(b, x, y + h * r, w, h * (1 - r))];     // meninggi: potong mendatar
}

// Isi satu kelompok: kotak barang, ditambah kotak kosong bila masih ada sisa
function isiKelompok(anggota, kapasitas, bad) {
  const isi = anggota.map(b => ({ kunci: (bad ? 'c' : 'b') + b.id, b, bad, luas: bad ? b.slotCacat : b.slot })).filter(i => i.luas > 0);
  const sisa = kapasitas - jumlahkan(isi, 'luas');
  return { isi, sisa: Math.max(0, sisa) };
}

function kelompok(k) {
  const area = k.rak.find(r => r.jenis === 'Bad stock'), normal = k.rak.filter(r => r.jenis === 'Normal');
  const bad = { kunci: 'g-bad', judul: `BAD STOCK ${TB.persenRak(area)}%`, bad: true, luas: area.kapasitas, ...isiKelompok(k.barang, area.kapasitas, true) };
  if (mode === 'rak')
    return [...normal.map(r => ({ kunci: 'g' + r.id, judul: `${r.kode} ${TB.persenRak(r)}% ${r.nama}`, luas: r.kapasitas, ...isiKelompok(k.barang.filter(b => b.idRak === r.id), r.kapasitas) })).sort((a, b) => b.luas - a.luas), bad];
  const nama = [...new Set(k.barang.map(b => b[mode]))].map(n => {
    const isi = isiKelompok(k.barang.filter(b => b[mode] === n), 0);
    return { kunci: 'n:' + n, judul: `${TB.kategori[n]?.[0] || n} · ${jumlahkan(isi.isi, 'luas')} slot`, luas: jumlahkan(isi.isi, 'luas'), ...isi };
  }).filter(g => g.luas).sort((a, b) => b.luas - a.luas);
  const kosong = jumlahkan(normal, 'kapasitas') - jumlahkan(normal, 'terisi');
  return [...nama, bad, ...(kosong > 0 ? [{ kunci: 'g-sisa', judul: 'Ruang kosong', luas: kosong, isi: [], sisa: kosong }] : [])];
}

function gambarPeta(k) {
  const kanvas = $('kanvas'), kotak = [], semua = kelompok(k), fokus = semua.filter(g => g.kunci === zoom);
  $('btnSemua').hidden = !fokus.length;
  // Kalau diperbesar, hanya satu kelompok itu yang dibagi ke seluruh kanvas
  for (const g of bagi(fokus.length ? fokus : semua, 0, 0, kanvas.clientWidth, kanvas.clientHeight)) {
    kotak.push({ ...g, kelas: 'grup' + (g.bad ? ' bad' : ''), html: `<button class="judul-grup" data-grup="${TB.esc(g.kunci)}" title="Klik untuk memperbesar">${TB.esc(g.judul)}</button>` });
    // Barang di kiri, ruang kosong di kanan
    const x = g.x + 3, y = g.y + 20, w = g.w - 6, h = g.h - 23, terisi = jumlahkan(g.isi, 'luas'), lebar = w * terisi / (terisi + g.sisa || 1);
    kotak.push(...bagi(g.isi, x, y, lebar, h).map(kotakBarang));
    if (g.sisa) kotak.push({ kunci: 's' + g.kunci, x: x + lebar, y, w: w - lebar, h, kelas: 'kosong-slot', html: w - lebar > 60 ? `${g.sisa} kosong` : '' });
  }
  pasang(kotak);
}

function kotakBarang(i) {
  const { b, w, h } = i, baris = Math.floor((h - 14) / 16);          // berapa baris teks yang muat
  const diam = !i.bad && b.diam > HARI_DIAM, ket = i.bad ? `${TB.angka(b.cacat)} ${TB.esc(b.satuan)} cacat` : diam && $('btnDiam').ariaPressed === 'true' ? `${b.diam} hari diam` : `${i.luas} slot`;
  return { ...i, id: b.id, warna: warna(b), kelas: (i.bad ? 'cacat ' : '') + (diam ? 'diam ' : '') + (b.id === dipilih ? 'dipilih' : ''), judul: `${b.nama}: ${i.luas} slot`,
    html: (w < 56 || baris < 1 ? '' : `<div class="n" style="-webkit-line-clamp:${Math.max(1, baris - 1)}">${TB.esc(b.nama)}</div>` + (baris > 1 ? `<div class="s">${ket}</div>` : ''))
      + (w > 100 && h > 90 ? `<img src="${TB.esc(b.gambar)}" alt="">` : '') };
}

// Kotak yang sudah ada dipakai lagi, jadi perubahan ukurannya terlihat bergerak
const ada = new Map();
function pasang(kotak) {
  const kanvas = $('kanvas');
  if (!ada.size) kanvas.innerHTML = '';
  const dipakai = new Set(kotak.map(k => k.kunci));
  for (const [kunci, el] of ada) if (!dipakai.has(kunci)) { el.remove(); ada.delete(kunci); }
  for (const k of kotak) {
    let el = ada.get(k.kunci);
    if (!el) { el = kanvas.appendChild(document.createElement('div')); ada.set(k.kunci, el); }
    el.className = 'blok ' + k.kelas;
    el.style.cssText = `left:${k.x}px;top:${k.y}px;width:${Math.max(0, k.w)}px;height:${Math.max(0, k.h)}px;background:${k.warna || ''};z-index:${k.kelas.startsWith('grup') ? 0 : 1}`;
    if (k.id) el.dataset.id = k.id;
    el.title = k.judul || '';
    if (el.isi !== k.html) el.innerHTML = el.isi = k.html;
  }
}

// ---------- Denah slot: satu kotak = satu slot ----------
const MAKS_KOTAK = 3000;   // lebih dari ini browser menjadi lambat

function gambarDenah(k) {
  ada.clear();
  $('btnSemua').hidden = true;
  let sisaKotak = MAKS_KOTAK;
  $('kanvas').innerHTML = `<div class="denah">${k.rak.map(r => {
    const bad = r.jenis === 'Bad stock', n = Math.min(sisaKotak, r.kapasitas);
    sisaKotak -= n;
    const slot = k.barang.filter(b => bad || b.idRak === r.id)
      .flatMap(b => Array.from({ length: Math.min(n, bad ? b.slotCacat : b.slot) }, (_, i) => ({ b, isi: Math.min(1, (bad ? b.cacat : b.stok) / b.isiPerSlot - i) })));   // slot terakhir bisa belum penuh
    return `<h3>${TB.esc(r.kode)} ${TB.esc(r.nama)} · ${TB.persenRak(r)}%</h3><div class="deret">${Array.from({ length: n }, (_, i) => slot[i]
      ? `<div class="slot ${slot[i].b.id === dipilih ? 'dipilih' : ''}" data-id="${slot[i].b.id}" title="${TB.esc(slot[i].b.nama)}"><div class="isi-slot" style="height:${slot[i].isi * 100}%;background:${bad ? '#B42318' : warna(slot[i].b)}"></div></div>`
      : '<div class="slot"></div>').join('')}</div>`;
  }).join('')}</div>`;
}

// ---------- Panel kanan ----------
function tampilPanel(k) {
  const b = k.barang.find(x => x.id === dipilih);
  if (!b) {
    const diam = barang.filter(x => x.slot && x.diam > HARI_DIAM).sort((x, y) => y.diam - x.diam);
    $('panel').innerHTML = `<div class="judul-kecil" style="margin-top:0">Isi tiap rak</div>` +
      k.rak.map(r => `<div class="isi-rak"><div><span>${TB.esc(r.kode)} ${TB.esc(r.nama)}</span><b>${TB.persenRak(r)}%</b></div>${TB.batang(TB.persenRak(r))}</div>`).join('') +
      `<div class="judul-kecil">Mengendap lebih dari ${HARI_DIAM} hari (${diam.length})</div><div class="daftar-kecil">${diam.map(x => `<button data-id="${x.id}"><img src="${TB.esc(x.gambar)}" alt=""><span style="flex:1">${TB.esc(x.nama)}</span>${x.diam} hari</button>`).join('') || '<div class="catatan">Tidak ada.</div>'}</div>`;
    return;
  }
  $('panel').innerHTML = `<button class="chip" id="btnKembali" style="margin-bottom:10px">← Kembali</button>
    <div class="foto" style="background:${TB.kategori[b.kategori][2]}"><img src="${TB.esc(b.gambar)}" alt=""></div>
    <h2>${TB.esc(b.nama)} ${TB.lencanaStok(b)}</h2><div class="catatan">Rak ${TB.esc(b.rak)} · ${TB.esc(b.supplier)}</div>
    <div class="stat"><div><small>Stok bagus</small><b>${TB.angka(b.stok)}</b> ${TB.esc(b.satuan)}</div><div><small>Bad stock</small><b>${TB.angka(b.cacat)}</b> ${TB.esc(b.satuan)}</div>
      <div><small>Slot dipakai</small><b>${b.slot}</b></div><div><small>Isi per slot</small><b>${TB.angka(b.isiPerSlot)}</b></div></div>
    ${k.lampau ? `<div class="peringatan">Ini keadaan ${TB.tanggal(hari[$('waktu').value], false)}.</div>`
      : `<div class="catatan">${TB.ramalan(b)}${b.keluar30 ? `, rata-rata keluar ${TB.angka(b.keluar30 / 30)} per hari` : ''}.${b.saranBeli ? ` Saran beli ${TB.angka(b.saranBeli)} ${TB.esc(b.satuan)}.` : ''}</div>
    <div class="aksi-panel"><button class="tombol utama" data-catat="Masuk">Masuk</button><button class="tombol" data-catat="Keluar">Keluar</button><button class="tombol bahaya" data-catat="Bad">Bad stock</button><button class="tombol" id="btnUbah">Ubah</button></div>`}`;
}

// ---------- Tabel bawah ----------
function tampilTabel(k) {
  const q = $('cari').value.trim().toLowerCase();
  $('tabel').innerHTML = k.barang.filter(b => `${b.nama} ${b.kode || ''} ${b.rak}`.toLowerCase().includes(q)).map(b => `
    <tr data-id="${b.id}" class="${b.id === dipilih ? 'dipilih' : ''}"><td><span class="titik" style="background:${warna(b)}"></span>${TB.esc(b.nama)} ${k.lampau ? '' : TB.lencanaStok(b)}</td><td>${TB.esc(b.rak)}</td>
      <td>${TB.angka(b.stok)} ${TB.esc(b.satuan)}</td><td>${b.cacat ? TB.angka(b.cacat) : ''}</td><td>${b.slot}</td><td>${k.lampau ? '' : TB.ramalan(b)}</td><td>${k.lampau ? '' : b.terakhirKeluar ? b.diam + ' hari lalu' : 'Belum pernah'}</td></tr>`).join('')
    || '<tr><td colspan="7">Tidak ada barang yang cocok.</td></tr>';
}

// ---------- Kejadian ----------
function perbesar(kunci) {
  zoom = kunci;
  dipilih = 0;
  tampil();
}

$('kanvas').onclick = $('panel').onclick = $('tabel').onclick = async e => {
  if (e.target.dataset.catat) return bukaCatat(e.target.dataset.catat, dipilih);
  if (e.target.id === 'btnUbah') { if ((await TB.buka('entriBarang', dipilih)).disimpan) muat(); return; }
  if (e.target.id === 'btnKembali') { dipilih = 0; tampil(); return; }
  if (e.target.dataset.grup) { perbesar(e.target.dataset.grup === zoom ? '' : e.target.dataset.grup); return; }
  const el = e.target.closest('[data-id]');
  if (el) { dipilih = +el.dataset.id; tampil(); }
};
$('tampilan').onclick = e => { if (e.target.dataset.mode) { mode = e.target.dataset.mode; perbesar(''); } };
$('btnSemua').onclick = () => perbesar('');
$('btnDiam').onclick = e => { const nyala = e.target.ariaPressed !== 'true'; e.target.ariaPressed = nyala; $('kanvas').classList.toggle('sorot-diam', nyala); tampil(); };
$('waktu').oninput = () => { if (putaran) putar(); tampil(); };
$('btnPutar').onclick = putar;
// Kalender dan slider mengatur nilai yang sama
function keHari(i) {
  if (putaran) putar();
  $('waktu').value = i;
  tampil();
}
$('pilihTanggal').onchange = e => { const i = hari.indexOf(e.target.value); if (i < 0) { TB.kabar(`Pilih tanggal antara ${TB.tanggal(hari[0], false)} dan hari ini.`, true); tampil(); } else keHari(i); };
$('tanggal').onclick = () => keHari(hari.length - 1);
$('cari').oninput = () => tampilTabel(keadaan());
$('btnCatat').onclick = () => {
  if (keadaan().lampau) { keHari(hari.length - 1); TB.kabar('Kembali ke sekarang. Catatan baru selalu untuk hari ini.'); }
  bukaCatat('Masuk', dipilih);
};
$('btnBarang').onclick = async () => { await TB.buka('Barang'); muat(); };
$('btnRak').onclick = async () => { await TB.buka('Rak'); muat(); };
$('btnTutup').onclick = TB.tutup;
window.onresize = tampil;
document.onkeydown = e => {
  if (document.querySelector('dialog')) return;
  if (e.key === '/' && !['INPUT', 'SELECT'].includes(document.activeElement.tagName)) { e.preventDefault(); $('cari').focus(); }
  if (e.key === 'Escape') {
    e.preventDefault();            // supaya dialog yang baru dibuka tidak ikut tertutup oleh Esc yang sama
    if (TB.adaLaci()) tutupCatat();
    else if (dipilih) { dipilih = 0; tampil(); }
    else if (zoom) perbesar('');
    else TB.tutup();
  }
};
muat();
