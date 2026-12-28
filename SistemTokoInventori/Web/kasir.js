// Layar Kasir: pilih barang -> keranjang -> bayar -> struk.
// Halaman ini hanya menghitung untuk tampilan. Hitungan yang disimpan dilakukan Toko.Bayar di C#.
let barang = [], pelanggan = [], nilaiPoin = 100;
let keranjang = [];        // [{ b: barang, qty }]
let kategori = '';         // '' = semua
let notaTerakhir = null;

// ---------- Memuat data ----------
async function muat() {
  barang = (await TB.panggil('barang')).barang;
  const p = await TB.panggil('pelanggan');
  pelanggan = p.daftar;
  nilaiPoin = p.nilaiPoin;
  const terpilih = $('pelanggan').value;
  $('pelanggan').innerHTML = '<option value="">Pembeli umum</option>' + pelanggan.map(x => `<option value="${x.id}">${TB.esc(x.nama)} · ${TB.angka(x.poin)} poin</option>`).join('');
  $('pelanggan').value = pelanggan.some(x => x.id == terpilih) ? terpilih : '';
  tampilBarang();
  tampilKeranjang();
}

// ---------- Katalog ----------
function cocok(b) {
  const q = $('cari').value.trim().toLowerCase();
  return (!kategori || b.kategori === kategori) && `${b.nama} ${b.kode || ''}`.toLowerCase().includes(q);
}

function tampilBarang() {
  const ada = Object.keys(TB.kategori).filter(k => barang.some(b => b.kategori === k));
  $('chips').innerHTML = ['', ...ada].map(k => `<button class="chip" data-k="${k}" aria-pressed="${k === kategori}">${k ? TB.kategori[k][0] : 'Semua'}</button>`).join('');

  $('katalog').innerHTML = barang.filter(cocok).map(b => {
    const isi = keranjang.find(k => k.b.id === b.id);
    return `<button class="kartu-barang" data-id="${b.id}" aria-disabled="${b.berstok && b.stok <= 0}">
      ${isi ? `<span class="di-keranjang">${TB.angka(isi.qty)}</span>` : ''}
      <div class="foto" style="background:${TB.kategori[b.kategori][2]}"><img src="${TB.esc(b.gambar)}" alt=""></div>
      <div class="isi"><div class="nama">${TB.esc(b.nama)}</div><div class="harga angka">${TB.rp(b.harga)}</div>
        <div class="stok">${b.berstok ? `Stok ${TB.angka(b.stok)} ${TB.esc(b.satuan)}` : 'Tanpa stok'} ${TB.lencanaStok(b)}</div></div></button>`;
  }).join('') || TB.kosong('Tidak ada barang yang cocok.');
}

// ---------- Keranjang ----------
function ubahQty(id, qty) {
  const b = barang.find(x => x.id === id);
  if (b.berstok && qty > b.stok) { TB.kabar(`Stok ${b.nama} hanya ${TB.angka(b.stok)} ${b.satuan}.`, true); qty = b.stok; }
  qty = Math.round(qty * 100) / 100;
  const isi = keranjang.find(k => k.b.id === id);
  if (qty <= 0) keranjang = keranjang.filter(k => k !== isi);
  else if (isi) isi.qty = qty;
  else keranjang.push({ b, qty });
  tampilBarang();
  tampilKeranjang();
}

const qtyDi = id => keranjang.find(k => k.b.id === id)?.qty || 0;

function tampilKeranjang() {
  $('keranjang').innerHTML = keranjang.map(({ b, qty }) => `<div class="baris" data-id="${b.id}"><img src="${TB.esc(b.gambar)}" alt="">
      <div style="min-width:0"><div class="nm">${TB.esc(b.nama)}</div><div class="sb">${TB.rp(b.harga)} × ${TB.angka(qty)} = <b>${TB.rp(TB.kali(qty, b.harga))}</b></div></div>
      <div class="stepper"><button data-ubah="-1" aria-label="Kurangi">−</button><input value="${String(qty).replace('.', ',')}" inputmode="decimal" maxlength="10" aria-label="Jumlah"><button data-ubah="1" aria-label="Tambah">+</button></div></div>`).join('')
    || TB.kosong('Keranjang masih kosong.<br>Klik barang di kiri untuk menambahkan.');
  tampilTotal();
  TB.belumDisimpan(keranjang.length > 0);
}

// ---------- Hitungan ----------
const uang = id => Number($(id).value.replace(/\D/g, ''));
const isiUang = (id, v) => { $(id).value = v ? v.toLocaleString('id-ID') : ''; };

function hitung() {
  const pembeli = pelanggan.find(p => p.id == $('pelanggan').value);
  const belanja = keranjang.reduce((jumlah, k) => jumlah + TB.kali(k.qty, k.b.harga), 0);
  const sisa = Math.max(0, belanja - uang('diskon'));                                      // yang bisa dibayar dengan poin
  const poinMaks = pembeli ? Math.min(pembeli.poin, Math.ceil(sisa / nilaiPoin)) : 0;
  const total = Math.max(0, sisa - uang('poin') * nilaiPoin);
  return { pembeli, belanja, poinMaks, total, kembalian: uang('bayar') - total };
}

function tampilTotal() {
  const h = hitung();
  $('belanja').textContent = TB.rp(h.belanja);
  $('total').textContent = TB.rp(h.total);
  $('barisPoin').hidden = !h.pembeli;
  $('infoPoin').textContent = h.pembeli ? `Saldo ${TB.angka(h.pembeli.poin)} poin, senilai ${TB.rp(h.pembeli.poin * nilaiPoin)}` : 'Pembeli umum tidak mengumpulkan poin.';
  $('kembalian').textContent = !uang('bayar') ? '' : h.kembalian < 0 ? 'Kurang ' + TB.rp(-h.kembalian) : TB.rp(h.kembalian);
  $('kembalian').className = 'kembali angka ' + (h.kembalian < 0 ? 'kurang' : 'cukup');
  // Tombol cepat: uang pas, lalu dibulatkan ke 50 ribu dan 100 ribu
  const saran = h.total ? [...new Set([h.total, Math.ceil(h.total / 50000) * 50000, Math.ceil(h.total / 100000) * 100000])] : [];
  $('cepat').innerHTML = saran.map((v, i) => `<button class="tombol kecil" data-uang="${v}">${i ? TB.rp(v) : 'Uang pas'}</button>`).join('');
}

// ---------- Bayar ----------
// Isian yang boleh, tapi biasanya salah ketik. Kasir ditanya dulu sebelum disimpan.
function janggal(h) {
  if (h.belanja && uang('diskon') > h.belanja / 2) return `Diskon ${TB.rp(uang('diskon'))} lebih dari setengah belanja.`;
  if (h.kembalian >= 100000) return `Kembaliannya ${TB.rp(h.kembalian)}. Uang bayar ${TB.rp(uang('bayar'))} mungkin kelebihan nol.`;
  return '';
}

async function bayar() {
  if ($('btnBayar').disabled) return;   // F9 atau klik dua kali tidak membuat dua nota
  $('btnBayar').disabled = true;
  try { await simpanNota(); } finally { $('btnBayar').disabled = false; }
}

async function simpanNota() {
  const h = hitung();
  if (janggal(h) && !await TB.tanya('Sudah benar?', janggal(h), 'Ya, simpan')) return;
  const nota = await TB.panggil('bayar', {
    idPelanggan: h.pembeli?.id ?? null, diskon: uang('diskon'), poin: uang('poin'), bayar: uang('bayar'),
    isi: keranjang.map(k => ({ id: k.b.id, qty: k.qty })),
  });
  if (!nota) return;               // ditolak C#, pesannya sudah tampil
  notaTerakhir = nota;
  $('judulLunas').textContent = 'Lunas, nota ' + TB.nota(nota.id);
  $('rinciLunas').innerHTML = TB.barisBarang(nota.baris) + rincianBayar(nota);
  $('kembaliLunas').textContent = TB.rp(nota.kembalian);
  $('lunas').classList.add('buka');
  $('btnBaru').focus();
}

function transaksiBaru() {
  $('lunas').classList.remove('buka');
  keranjang = [];
  ['pelanggan', 'diskon', 'poin', 'bayar'].forEach(id => $(id).value = '');
  muat();
}

// ---------- Riwayat nota ----------
async function riwayat() {
  TB.laci('riwayat', true);
  const daftar = await TB.panggil('nota', { cari: $('cariNota').value });
  $('daftarNota').innerHTML = daftar.map(n => TB.lipatan(`<div><b>${TB.nota(n.id)} · ${TB.esc(n.pelanggan)}</b><small>${TB.tanggal(n.tanggal)}</small></div>`, TB.rp(n.total),
    TB.barisBarang(n.baris) + rincianBayar(n) +
    `<div class="aksi"><button class="tombol kecil bahaya" data-hapus="${n.id}">Hapus</button><button class="tombol kecil" data-cetak="${n.id}">Cetak struk</button></div>`)).join('') || TB.kosong('Tidak ada nota yang cocok.');
  $('daftarNota').onclick = async e => {
    const { hapus, cetak } = e.target.dataset;
    if (cetak) cetakStruk(daftar.find(n => n.id == cetak));
    if (hapus && await TB.tanya(`Hapus nota ${TB.nota(hapus)}?`, 'Stok barang dan poin pelanggan dikembalikan.') && await TB.panggil('hapusNota', { id: +hapus })) { riwayat(); muat(); }
  };
}

// ---------- Kejadian ----------
$('chips').onclick = e => { if (e.target.dataset.k !== undefined) { kategori = e.target.dataset.k; tampilBarang(); } };
$('cari').oninput = tampilBarang;
$('katalog').onclick = e => {
  const kartu = e.target.closest('.kartu-barang');
  if (!kartu) return;
  terbang(kartu.querySelector('img'));
  ubahQty(+kartu.dataset.id, qtyDi(+kartu.dataset.id) + 1);
};
$('keranjang').onclick = e => { const id = +e.target.closest('.baris')?.dataset.id; if (e.target.dataset.ubah) ubahQty(id, qtyDi(id) + Number(e.target.dataset.ubah)); };
$('keranjang').onchange = e => {
  const qty = TB.baca(e.target.value);
  if (qty >= 0) ubahQty(+e.target.closest('.baris').dataset.id, qty);
  else { TB.kabar('Jumlah harus angka. Untuk membuang barang, isi 0.', true); tampilKeranjang(); }
};
$('pelanggan').onchange = () => { isiUang('poin', 0); tampilTotal(); };
['diskon', 'poin', 'bayar'].forEach(id => $(id).oninput = () => { isiUang(id, uang(id)); tampilTotal(); });
$('btnMaks').onclick = () => { isiUang('poin', hitung().poinMaks); tampilTotal(); };
$('cepat').onclick = e => { if (e.target.dataset.uang) { isiUang('bayar', +e.target.dataset.uang); tampilTotal(); } };
$('btnPelanggan').onclick = async () => { const h = await TB.buka('entriPelanggan'); if (h.disimpan) { await muat(); $('pelanggan').value = h.id; tampilTotal(); } };
$('btnBayar').onclick = bayar;
$('btnBaru').onclick = transaksiBaru;
$('btnStruk').onclick = () => cetakStruk(notaTerakhir);
$('btnRiwayat').onclick = riwayat;
$('cariNota').oninput = riwayat;
$('bayang').onclick = () => TB.laci('riwayat', false);
$('btnTutup').onclick = TB.tutup;

document.onkeydown = e => {
  if (document.querySelector('dialog')) return;
  const lunas = $('lunas').classList.contains('buka');
  if (lunas) { if (e.key.toLowerCase() === 'p') cetakStruk(notaTerakhir); if (e.key === 'Escape') transaksiBaru(); return; }
  if (e.key === 'F9' && !TB.adaLaci()) bayar();
  if (e.key === 'F2') riwayat();
  if (e.key === '/' && document.activeElement.tagName !== 'INPUT') { e.preventDefault(); $('cari').focus(); }
  if (e.key === 'Enter' && document.activeElement === $('cari')) document.querySelector('.kartu-barang')?.click();
  if (e.key === 'Escape') {
    if (TB.adaLaci()) TB.laci('riwayat', false);
    else if ($('cari').value) { $('cari').value = ''; tampilBarang(); }
    else TB.tutup();
  }
};

// Hiasan: gambar barang terbang ke keranjang
function terbang(img) {
  const dari = img.getBoundingClientRect(), ke = $('keranjang').getBoundingClientRect();
  const salinan = document.body.appendChild(img.cloneNode());
  salinan.className = 'terbang';
  salinan.style.cssText = `left:${dari.left}px;top:${dari.top}px;width:${dari.width}px`;
  salinan.animate([{}, { transform: `translate(${ke.left - dari.left}px, ${ke.top - dari.top}px) scale(.25)`, opacity: 0 }], { duration: 450, easing: 'ease-in' }).onfinish = () => salinan.remove();
}

$('hari').textContent = new Date().toLocaleDateString('id-ID', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
muat().then(() => $('cari').focus());
