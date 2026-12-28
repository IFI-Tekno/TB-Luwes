// Barang masuk: pembelian dari supplier. Setelah disimpan (Toko.BarangMasuk), stok bertambah dan peta gudang berubah.
let masuk = [];   // [{ b: barang, qty, harga }]

async function bukaMasuk(b) {
  const supplier = (await TB.panggil('supplier')).daftar;
  $('supplier').innerHTML = supplier.map(s => `<option value="${s.id}">${TB.esc(s.nama)}</option>`).join('');
  masuk = [];
  if (b) {
    if (b.idSupplier) $('supplier').value = b.idSupplier;
    tambahMasuk(b);
  }
  tampilPilihan();
  tampilMasuk();
  tampilRiwayat();
  TB.laci('masuk', true);
}

// Usulan jumlah: sampai stok menjadi dua kali batas minimum. Harga diisi harga beli terakhir.
function tambahMasuk(b) {
  if (!masuk.some(m => m.b.id === b.id)) masuk.push({ b, qty: Math.max(1, b.minStok * 2 - b.stok), harga: b.hargaBeli || 0 });
}

// Barang milik supplier terpilih didahulukan
function tampilPilihan() {
  const milik = b => b.idSupplier == $('supplier').value;
  const opsi = daftar => daftar.map(b => `<option value="${b.id}">${TB.esc(b.nama)} (stok ${TB.angka(b.stok)})</option>`).join('');
  const berstok = barang.filter(b => b.berstok);
  $('pilihBarang').innerHTML = `<option value="">Pilih barang…</option><optgroup label="Dari supplier ini">${opsi(berstok.filter(milik))}</optgroup><optgroup label="Barang lain">${opsi(berstok.filter(b => !milik(b)))}</optgroup>`;
}

function tampilMasuk() {
  $('daftarMasuk').innerHTML = masuk.map(({ b, qty, harga }, i) => `<div class="masuk" data-i="${i}"><div style="min-width:0"><b>${TB.esc(b.nama)}</b><small>${TB.esc(b.satuan)}</small></div>
    <input type="number" min="0" data-isi="qty" value="${qty}" aria-label="Jumlah"><input type="number" min="0" data-isi="harga" value="${harga}" aria-label="Harga beli"><button data-buang aria-label="Buang">×</button></div>`).join('');
  tampilTotalMasuk();
}

function tampilTotalMasuk() {
  $('totalMasuk').textContent = TB.rp(masuk.reduce((jumlah, m) => jumlah + m.qty * m.harga, 0));
  const tambahan = masuk.reduce((jumlah, { b, qty }) => jumlah + (b.isiPerSlot ? Math.ceil((b.stok + qty) / b.isiPerSlot) - b.slot : 0), 0);
  const nanti = terpakai() + tambahan;
  $('ketMasuk').textContent = !masuk.length ? 'Pilih barang yang datang, lalu isi jumlah dan harga belinya.'
    : `Setelah disimpan, gudang terisi ${nanti} dari ${kapasitas} slot.` + (nanti > kapasitas ? ' Melebihi kapasitas.' : '');
}

async function simpanMasuk() {
  const id = await TB.panggil('simpanBarangMasuk', { idSupplier: Number($('supplier').value), isi: masuk.map(m => ({ id: m.b.id, qty: m.qty, harga: m.harga })) });
  if (!id) return;
  TB.laci('masuk', false);
  TB.kabar('Barang masuk dicatat, stok sudah bertambah.');
  muat();
}

async function tampilRiwayat() {
  const daftar = await TB.panggil('barangMasuk');
  $('riwayatMasuk').innerHTML = daftar.map(m => TB.lipatan(`<div><b>${TB.esc(m.supplier)}</b><small>${TB.tanggal(m.tanggal)}</small></div>`, TB.rp(m.total),
    TB.barisBarang(m.baris) + `<div class="aksi"><button class="tombol kecil bahaya" data-hapus="${m.id}">Hapus</button></div>`)).join('') || '<div class="catatan">Belum ada catatan.</div>';
}

$('supplier').onchange = tampilPilihan;
$('pilihBarang').onchange = e => { tambahMasuk(barang.find(b => b.id == e.target.value)); e.target.value = ''; tampilMasuk(); };
$('daftarMasuk').oninput = e => { masuk[e.target.closest('.masuk').dataset.i][e.target.dataset.isi] = Number(e.target.value); tampilTotalMasuk(); };
$('daftarMasuk').onclick = e => { if ('buang' in e.target.dataset) { masuk.splice(e.target.closest('.masuk').dataset.i, 1); tampilMasuk(); } };
$('btnSimpanMasuk').onclick = simpanMasuk;
$('riwayatMasuk').onclick = async e => {
  const id = e.target.dataset.hapus;
  if (id && await TB.tanya('Hapus catatan ini?', 'Stok dari pembelian ini dikurangi lagi.') && await TB.panggil('hapusBarangMasuk', { id: +id })) { muat(); tampilRiwayat(); }
};
