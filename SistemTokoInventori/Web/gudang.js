// Layar Gudang: peta isi gudang seperti WizTree, luas kotak = jumlah slot rak yang dipakai barang.
// Jumlah slot dihitung di view v_Barang: stok dibagi isi per slot, dibulatkan ke atas.
let barang = [], kapasitas = 1, mode = 'barang', dipilih = 0;

const terpakai = () => barang.reduce((jumlah, b) => jumlah + b.slot, 0);
const persen = slot => TB.angka(Math.round(slot / kapasitas * 1000) / 10) + '%';
const warna = b => TB.kategori[b.kategori][1];

async function muat() {
  ({ barang, kapasitas } = await TB.panggil('barang'));
  tampil();
}

function tampil() {
  const slot = terpakai(), rasio = slot / kapasitas;
  $('persen').textContent = Math.round(rasio * 100) + '% terisi';
  $('terpakai').textContent = slot;
  $('kapasitas').value = kapasitas;
  $('bar').style.cssText = `width:${Math.min(100, rasio * 100)}%;background:${rasio > 1 ? '#F87171' : rasio >= .85 ? '#F5AA28' : '#5DCAA5'}`;
  document.querySelectorAll('[data-mode]').forEach(t => t.setAttribute('aria-pressed', t.dataset.mode === mode));
  mode === 'denah' ? gambarDenah() : gambarPeta();
  tampilPanel();
  tampilTabel();
}

// ---------- Peta (treemap) ----------
// Membagi persegi panjang (x, y, w, h) untuk daftar [{ slot, ... }] yang sudah urut dari besar ke kecil.
// Daftar dibelah dua yang jumlah slotnya hampir sama, lalu tiap belahan dibagi lagi dengan cara yang sama (rekursif).
function bagi(daftar, x, y, w, h) {
  if (daftar.length === 0) return [];
  if (daftar.length === 1) return [{ ...daftar[0], x, y, w, h }];
  const total = daftar.reduce((jumlah, d) => jumlah + d.slot, 0);
  let kiri = daftar[0].slot, n = 1;
  while (n < daftar.length - 1 && kiri + daftar[n].slot / 2 < total / 2) kiri += daftar[n++].slot;
  const r = kiri / total, a = daftar.slice(0, n), b = daftar.slice(n);
  return w >= h
    ? [...bagi(a, x, y, w * r, h), ...bagi(b, x + w * r, y, w * (1 - r), h)]      // melebar: potong tegak
    : [...bagi(a, x, y, w, h * r), ...bagi(b, x, y + h * r, w, h * (1 - r))];     // meninggi: potong mendatar
}

const urutSlot = daftar => daftar.sort((a, b) => b.slot - a.slot);

function gambarPeta() {
  const k = $('kanvas'), isi = urutSlot(barang.filter(b => b.slot > 0)), sisa = kapasitas - terpakai();
  let kelompok = isi;
  if (mode !== 'barang') {
    const nama = [...new Set(isi.map(b => b[mode]))];
    kelompok = urutSlot(nama.map(n => { const anggota = isi.filter(b => b[mode] === n); return { judul: TB.kategori[n]?.[0] || n, anggota, slot: anggota.reduce((j, b) => j + b.slot, 0) }; }));
  }
  // Ruang kosong selalu di kanan; barang mengisi sisanya
  const lebar = sisa > 0 ? k.clientWidth * (1 - sisa / kapasitas) : k.clientWidth, tinggi = k.clientHeight;
  const kotak = bagi(kelompok, 0, 0, lebar, tinggi).flatMap(d => !d.anggota ? kotakBarang(d)
    : [`<div class="blok grup" style="${posisi(d)}"><div class="judul-grup">${TB.esc(d.judul)} · ${d.slot} slot</div></div>`,
       ...bagi(d.anggota, d.x + 3, d.y + 20, d.w - 6, d.h - 23).map(kotakBarang)]);
  if (sisa > 0) kotak.push(`<div class="blok kosong-slot" style="${posisi({ x: lebar, y: 0, w: k.clientWidth - lebar, h: tinggi })}"><b>Ruang kosong</b><br>${sisa} slot</div>`);
  k.innerHTML = isi.length ? kotak.join('') : TB.kosong('Gudang masih kosong. Isi stok dan "Isi per slot rak" di data barang.');
}

const posisi = d => `left:${d.x}px;top:${d.y}px;width:${d.w}px;height:${d.h}px`;

function kotakBarang(b) {
  const baris = Math.floor((b.h - 14) / 16);          // berapa baris teks yang muat
  const teks = b.w < 56 || baris < 1 ? '' : `<div class="n" style="-webkit-line-clamp:${Math.max(1, baris - 1)}">${TB.esc(b.nama)}</div>` + (baris > 1 ? `<div class="s">${b.slot} slot</div>` : '');
  const gambar = b.w > 100 && b.h > 90 ? `<img src="${TB.esc(b.gambar)}" alt="">` : '';
  return `<div class="blok muncul ${b.id === dipilih ? 'dipilih' : ''}" data-id="${b.id}" title="${TB.esc(b.nama)}: ${b.slot} slot" style="${posisi(b)};background:${warna(b)}">${teks}${gambar}</div>`;
}

// ---------- Denah rak: satu kotak = satu slot ----------
const MAKS_KOTAK = 10000;   // lebih dari ini browser menjadi lambat

function gambarDenah() {
  const slot = barang.filter(b => b.slot).sort((a, b) => a.kategori.localeCompare(b.kategori) || b.slot - a.slot)
    .flatMap(b => Array.from({ length: Math.min(b.slot, MAKS_KOTAK) }, (_, i) => ({ b, isi: Math.min(1, b.stok / b.isiPerSlot - i) })));   // slot terakhir bisa belum penuh
  const jumlah = Math.min(MAKS_KOTAK, Math.max(kapasitas, slot.length));
  $('kanvas').innerHTML = `<div class="denah">${Array.from({ length: jumlah }, (_, i) => {
    const s = slot[i];
    return s ? `<div class="slot ${s.b.id === dipilih ? 'dipilih' : ''}" data-id="${s.b.id}" title="${TB.esc(s.b.nama)}"><div class="isi-slot" style="height:${s.isi * 100}%;background:${warna(s.b)}"></div></div>`
             : '<div class="slot"></div>';
  }).join('')}</div>`;
}

// ---------- Panel kanan ----------
function tampilPanel() {
  const b = barang.find(x => x.id === dipilih);
  if (!b) {
    const baris = x => `<button data-id="${x.id}"><img src="${TB.esc(x.gambar)}" alt=""><span style="flex:1">${TB.esc(x.nama)}</span>${TB.lencanaStok(x) || x.slot + ' slot'}</button>`;
    const restok = barang.filter(x => x.restok);
    $('panel').innerHTML = `<div class="judul-kecil" style="margin-top:0">Perlu restok (${restok.length})</div><div class="daftar-kecil">${restok.map(baris).join('') || '<div class="catatan">Semua stok aman.</div>'}</div>
      <div class="judul-kecil">Paling makan tempat</div><div class="daftar-kecil">${urutSlot([...barang]).slice(0, 5).map(baris).join('')}</div>`;
    return;
  }
  $('panel').innerHTML = `<div class="foto" style="background:${TB.kategori[b.kategori][2]}"><img src="${TB.esc(b.gambar)}" alt=""></div>
    <h2>${TB.esc(b.nama)} ${TB.lencanaStok(b)}</h2><div class="catatan">${TB.esc(b.supplier)}<br>Beli ${TB.rp(b.hargaBeli || 0)}, jual ${TB.rp(b.harga)}</div>
    ${b.berstok ? `<div class="stat"><div><small>Stok</small><b>${TB.angka(b.stok)}</b> ${TB.esc(b.satuan)}</div><div><small>Batas minimum</small><b>${TB.angka(b.minStok)}</b></div>
      <div><small>Slot dipakai</small><b>${b.slot}</b> (${persen(b.slot)})</div><div><small>Isi per slot</small><b>${TB.angka(b.isiPerSlot)}</b></div></div>` : '<div class="catatan">Barang ini tidak memakai stok.</div>'}
    ${b.berstok && !b.isiPerSlot ? '<div class="peringatan">Isi per slot belum diatur, jadi belum tampil di peta.</div>' : ''}
    <div class="aksi-panel">${b.berstok ? '<button class="tombol utama" id="btnRestok">Restok</button>' : ''}<button class="tombol" id="btnUbah">Ubah</button><button class="tombol bahaya" id="btnHapus">Hapus</button></div>`;
  if (b.berstok) $('btnRestok').onclick = () => bukaMasuk(b);
  $('btnUbah').onclick = () => entri(b.id);
  $('btnHapus').onclick = async () => { if (await TB.tanya(`Hapus ${b.nama}?`, 'Data barang tidak bisa dikembalikan.') && await TB.panggil('hapusBarang', { id: b.id })) muat(); };
}

// ---------- Tabel bawah ----------
function tampilTabel() {
  const q = $('cari').value.trim().toLowerCase(), restok = $('hanyaRestok').getAttribute('aria-pressed') === 'true';
  const terbesar = Math.max(1, ...barang.map(b => b.slot));
  $('tabel').innerHTML = urutSlot(barang.filter(b => `${b.nama} ${b.kode || ''}`.toLowerCase().includes(q) && (!restok || b.restok))).map(b => `
    <tr data-id="${b.id}" class="${b.id === dipilih ? 'dipilih' : ''}"><td><span class="titik" style="background:${warna(b)}"></span>${TB.esc(b.nama)} ${TB.lencanaStok(b)}</td>
      <td>${b.berstok ? TB.angka(b.stok) + ' ' + TB.esc(b.satuan) : ''}</td><td>${TB.angka(b.isiPerSlot)}</td><td>${b.slot}</td>
      <td><div class="porsi"><div class="p"><i style="width:${b.slot / terbesar * 100}%;background:${warna(b)}"></i></div>${persen(b.slot)}</div></td></tr>`).join('')
    || '<tr><td colspan="5">Tidak ada barang yang cocok.</td></tr>';
}

// ---------- Kejadian ----------
async function entri(id) {
  const h = await TB.buka('entriBarang', id);
  if (h.disimpan) { dipilih = h.id; muat(); }
}
const pilih = e => { const el = e.target.closest('[data-id]'); if (el) { dipilih = +el.dataset.id; tampil(); } };
$('kanvas').onclick = $('panel').onclick = $('tabel').onclick = pilih;
$('tampilan').onclick = e => { if (e.target.dataset.mode) { mode = e.target.dataset.mode; tampil(); } };
$('kapasitas').onchange = async e => { await TB.panggil('simpanKapasitas', { kapasitas: Number(e.target.value) }); muat(); };
$('cari').oninput = tampilTabel;
$('hanyaRestok').onclick = e => { e.target.setAttribute('aria-pressed', e.target.getAttribute('aria-pressed') !== 'true'); tampilTabel(); };
$('btnMasuk').onclick = () => bukaMasuk();
$('btnBaru').onclick = () => entri(0);
$('btnTutup').onclick = TB.tutup;
$('bayang').onclick = () => tutupMasuk();   // ada di masuk.js
window.onresize = tampil;
document.onkeydown = e => {
  if (document.querySelector('dialog')) return;
  if (e.key === '/' && document.activeElement.tagName !== 'INPUT') { e.preventDefault(); $('cari').focus(); }
  if (e.key === 'Escape') {
    e.preventDefault();            // supaya dialog yang baru dibuka tidak ikut tertutup oleh Esc yang sama
    if (TB.adaLaci()) tutupMasuk();
    else if (dipilih) { dipilih = 0; tampil(); }
    else TB.tutup();
  }
};
muat();
