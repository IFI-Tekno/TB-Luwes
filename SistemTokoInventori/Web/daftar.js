// Pola halaman "daftar + rincian" yang dipakai pelanggan.html dan supplier.html.
// Tiap halaman hanya mengisi objek `halaman`: cara memuat, isi baris, isi rincian, dan pilihan urutan.
let daftar = [], dipilih = 0, urut = 'nama';

async function muat() {
  daftar = await halaman.muat();
  tampil();
}

function terlihat() {
  const q = $('cari').value.trim().toLowerCase();
  return daftar.filter(p => halaman.teksCari(p).toLowerCase().includes(q))
    .sort((a, b) => urut === 'nama' ? a.nama.localeCompare(b.nama) : b[urut] - a[urut]);
}

function tampil() {
  $('daftar').innerHTML = terlihat().map(p => `<button class="baris-orang ${p.id === dipilih ? 'dipilih' : ''}" data-id="${p.id}">${TB.inisial(p.nama)}
    <span style="min-width:0"><b>${TB.esc(p.nama)}</b><small>${TB.esc([p.alamat, p.telepon].filter(Boolean).join(' · '))}</small></span>${halaman.baris(p)}</button>`).join('')
    || TB.kosong('Tidak ada data yang cocok.');
  tampilRinci();
}

async function tampilRinci() {
  const p = daftar.find(x => x.id === dipilih);
  if (!p) { $('rinci').innerHTML = TB.kosong('Pilih salah satu di kiri untuk melihat rinciannya.'); return; }
  $('rinci').innerHTML = `<div class="kepala-rinci">${TB.inisial(p.nama, 'besar')}<div><h2>${TB.esc(p.nama)}</h2><div class="kontak">${TB.esc(p.telepon || 'Telepon belum diisi')}<br>${TB.esc(p.alamat || 'Alamat belum diisi')}</div></div></div>
    <div class="aksi-rinci" style="margin-top:14px"><button class="tombol utama" id="btnUbah">Ubah</button><button class="tombol bahaya" id="btnHapus">Hapus</button></div><div id="isiRinci"></div>`;
  $('btnUbah').onclick = () => entri(p.id);
  $('btnHapus').onclick = hapus;
  $('isiRinci').innerHTML = await halaman.rinci(p);
}

async function entri(id) {
  const h = await TB.buka(halaman.entri, id);
  if (h.disimpan) { dipilih = h.id; muat(); }
}

async function hapus() {
  const p = daftar.find(x => x.id === dipilih);
  if (await TB.tanya(`Hapus ${p.nama}?`, 'Data tidak bisa dikembalikan.') && await TB.panggil(halaman.hapus, { id: p.id })) muat();
}

// ---------- Kejadian ----------
$('daftar').onclick = e => { const b = e.target.closest('[data-id]'); if (b) { dipilih = +b.dataset.id; tampil(); } };
$('urut').onclick = e => {
  if (!e.target.dataset.u) return;
  urut = e.target.dataset.u;
  document.querySelectorAll('[data-u]').forEach(t => t.setAttribute('aria-pressed', t.dataset.u === urut));
  tampil();
};
$('cari').oninput = tampil;
$('btnTambah').onclick = () => entri(0);
$('btnTutup').onclick = TB.tutup;
document.onkeydown = e => {
  if (document.querySelector('dialog')) return;
  if (e.key === '/' && document.activeElement.tagName !== 'INPUT') { e.preventDefault(); $('cari').focus(); }
  if (e.key === 'Escape') { if ($('cari').value) { $('cari').value = ''; tampil(); } else TB.tutup(); }
};
muat();
