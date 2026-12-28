// Laci "Catat" untuk barang masuk, keluar, dan bad stock. Dipakai gudang.html dan mutasi.html.
// Halaman pemakainya menyediakan: barang, rak, dan muat(). Aturan yang menentukan ada di Gudang.Catat (C#).
let tab = 'Masuk', alasan = {};
TB.panggil('alasan').then(a => alasan = a);

document.body.insertAdjacentHTML('beforeend', `<div class="bayang" id="bayang"></div>
<section class="laci" id="catat">
  <header><h2>Catat</h2><button class="tombol kecil" id="btnTutupCatat">Tutup</button></header>
  <div class="isi">
    <div class="alat" id="tab"><button class="chip" data-tab="Masuk">Barang masuk</button><button class="chip" data-tab="Keluar">Barang keluar</button><button class="chip" data-tab="Bad">Bad stock</button></div>
    <label class="isian" id="barisAksi">Yang dilakukan<select id="aksi"><option value="Pindah ke bad stock">Pindahkan dari rak ke bad stock</option><option value="Keluar bad stock">Keluarkan dari bad stock</option></select></label>
    <label class="isian">Barang<select id="barangCatat"></select></label>
    <div class="dua-isian"><label class="isian"><span id="labelJumlah"></span><input id="jumlah" inputmode="decimal" maxlength="12" autocomplete="off"></label>
      <label class="isian" id="barisCacat">Jumlah cacat<input id="cacat" inputmode="decimal" maxlength="12" placeholder="0" autocomplete="off"></label></div>
    <label class="isian">Alasan<select id="alasan"></select></label>
    <label class="isian">Catatan<input id="catatan" maxlength="200" placeholder="Boleh kosong" autocomplete="off"></label>
    <div id="pratinjau"></div>
    <button class="tombol utama" id="btnSimpanCatat" style="width:100%;height:42px">Simpan</button>
  </div>
</section>`);

function bukaCatat(tabAwal = 'Masuk', id = 0) {
  $('barangCatat').innerHTML = '<option value="">Pilih barang…</option>' + [...barang].sort((a, b) => a.nama.localeCompare(b.nama)).map(b => `<option value="${b.id}">${TB.esc(b.nama)}</option>`).join('');
  $('barangCatat').value = id || '';
  ['jumlah', 'cacat', 'catatan'].forEach(i => $(i).value = '');
  pilihTab(tabAwal);
  TB.laci('catat', true);
  $(id ? 'jumlah' : 'barangCatat').focus();
}

const jenisCatat = () => tab === 'Bad' ? $('aksi').value : tab;

function pilihTab(t) {
  tab = t;
  document.querySelectorAll('[data-tab]').forEach(x => x.setAttribute('aria-pressed', x.dataset.tab === tab));
  $('barisAksi').hidden = tab !== 'Bad';
  $('barisCacat').hidden = tab !== 'Masuk';
  $('labelJumlah').textContent = tab === 'Masuk' ? 'Jumlah bagus' : 'Jumlah';
  $('alasan').innerHTML = alasan[jenisCatat()].map(a => `<option>${a}</option>`).join('');
  tampilPratinjau();
}

// Baris yang akan disimpan. Barang masuk bisa menjadi dua baris: yang bagus dan yang cacat.
function isiCatat() {
  const idBarang = Number($('barangCatat').value), catatan = $('catatan').value, jumlah = TB.baca($('jumlah').value || '0'), cacat = tab === 'Masuk' ? TB.baca($('cacat').value || '0') : 0;
  if (isNaN(jumlah) || isNaN(cacat)) return null;
  const isi = [];
  if (jumlah) isi.push({ jenis: jenisCatat(), idBarang, jumlah, alasan: $('alasan').value, catatan });
  if (cacat) isi.push({ jenis: 'Masuk cacat', idBarang, jumlah: cacat, alasan: 'Cacat dari supplier', catatan });
  return isi;
}

// Menunjukkan isi rak sebelum dan sesudah disimpan, sekaligus mengunci tombol bila lewat 100%
function tampilPratinjau() {
  const b = barang.find(x => x.id == $('barangCatat').value), isi = isiCatat();
  $('btnSimpanCatat').disabled = !b || !isi?.length;
  $('pratinjau').innerHTML = isi ? '' : '<div class="pratinjau lebih">Jumlah harus angka, misalnya 10 atau 2,5.</div>';
  if (!b || !isi) return;
  const ubah = { rak: 0, bad: 0 };
  for (const i of isi) {
    ubah.rak += { 'Masuk': 1, 'Keluar': -1, 'Pindah ke bad stock': -1 }[i.jenis] * i.jumlah || 0;
    ubah.bad += { 'Masuk cacat': 1, 'Pindah ke bad stock': 1, 'Keluar bad stock': -1 }[i.jenis] * i.jumlah || 0;
  }
  const kotak = (r, ada, tambah, slotLama, nama) => {
    const nanti = ada + tambah, terisi = r.terisi - slotLama + Math.ceil(Math.round(nanti / b.isiPerSlot * 1e6) / 1e6), persen = Math.floor(terisi * 100 / r.kapasitas);
    const kurang = nanti < 0, lebih = terisi > r.kapasitas;
    if (kurang || lebih) $('btnSimpanCatat').disabled = true;
    const muat = Math.max(0, (r.kapasitas - r.terisi + slotLama) * b.isiPerSlot - ada);
    return `<div class="pratinjau ${kurang || lebih ? 'lebih' : persen >= 90 && tambah > 0 ? 'hampir' : ''}"><b>${nama}: ${TB.angka(ada)} → ${TB.angka(nanti)} ${TB.esc(b.satuan)}</b>${TB.batang(kurang ? 0 : persen)}
      ${kurang ? `Jumlahnya lebih dari yang ada.` : lebih ? `${TB.esc(r.nama)} tidak muat. Paling banyak ${TB.angka(muat)} ${TB.esc(b.satuan)} lagi sampai 100%.` : `${TB.esc(r.nama)} (${TB.esc(r.kode)}) terisi ${persen}%, ${terisi} dari ${r.kapasitas} slot.${tambah > 0 && persen >= 90 ? (persen >= 100 ? ' Penuh.' : ' Hampir penuh.') : ''}`}</div>`;
  };
  if (tab !== 'Bad' || ubah.rak || !isi.length) $('pratinjau').innerHTML += kotak(rak.find(r => r.id === b.idRak), b.stok, ubah.rak, b.slot, 'Stok');
  if (tab === 'Bad' || ubah.bad) $('pratinjau').innerHTML += kotak(rak.find(r => r.jenis === 'Bad stock'), b.cacat, ubah.bad, b.slotCacat, 'Bad stock');
}

async function simpanCatat() {
  if ($('btnSimpanCatat').disabled) return;   // klik dua kali tidak menyimpan dua kali
  $('btnSimpanCatat').disabled = true;
  const isi = isiCatat();
  const janggal = isi.length === 2 && isi[1].jumlah > isi[0].jumlah;
  if (janggal && !await TB.tanya('Sudah benar?', 'Barang cacatnya lebih banyak dari yang bagus.', 'Ya, simpan')) return tampilPratinjau();
  const peringatan = await TB.panggil('catat', { isi });
  if (!peringatan) return tampilPratinjau();  // ditolak C#, pesannya sudah tampil
  tutupCatat(true);
  TB.kabar(peringatan.length ? 'Tersimpan. Awas, ' + peringatan.join(', ') + '.' : 'Tersimpan.');
  muat();
}

const catatTerisi = () => $('catat').classList.contains('buka') && ($('jumlah').value || $('cacat').value) !== '';

async function tutupCatat(langsung) {
  if (!langsung && catatTerisi() && !await TB.tanya('Tutup catatan?', 'Yang sudah ditulis belum disimpan dan akan hilang.', 'Tutup')) return;
  TB.laci('catat', false);
  TB.belumDisimpan(false);
}

$('tab').onclick = e => { if (e.target.dataset.tab) pilihTab(e.target.dataset.tab); };
$('aksi').onchange = () => pilihTab('Bad');
$('catat').oninput = () => { tampilPratinjau(); TB.belumDisimpan(catatTerisi()); };
$('btnSimpanCatat').onclick = simpanCatat;
$('catat').onkeydown = e => { if (e.key === 'Enter' && e.target.tagName === 'INPUT') simpanCatat(); };
$('btnTutupCatat').onclick = $('bayang').onclick = () => tutupCatat();
