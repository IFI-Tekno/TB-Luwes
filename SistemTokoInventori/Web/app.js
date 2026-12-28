// Fungsi bersama semua halaman, dipanggil dengan awalan TB.
const $ = id => document.getElementById(id);

const TB = {
  // ---------- Bicara dengan C# (JembatanWeb.cs) ----------
  // Contoh: const barang = await TB.panggil('gudang'). Kalau ditolak C#, pesannya muncul sendiri dan hasilnya null.
  nomor: 0,
  tunggu: {},
  async panggil(aksi, data = {}) {
    const id = ++TB.nomor;
    const jawaban = await new Promise(selesai => {
      TB.tunggu[id] = selesai;
      window.chrome.webview.postMessage({ id, aksi, data });
    });
    if (jawaban.ok) return jawaban.data ?? true;
    TB.kabar(jawaban.pesan, true);
    return null;
  },
  belumDisimpan: ada => TB.panggil('belumDisimpan', { ada }),   // C# akan bertanya dulu bila layar ditutup
  buka: (nama, id = 0) => TB.panggil('buka', { nama, id }),   // membuka jendela WinForms, lihat Layar.Buat di Program.cs
  tutup: () => TB.buka('tutup'),

  // ---------- Format ----------
  rp: v => 'Rp ' + Math.round(Number(v) || 0).toLocaleString('id-ID'),
  angka: v => (Number(v) || 0).toLocaleString('id-ID', { maximumFractionDigits: 2 }),
  tanggal: (s, jam = true) => new Date(s.replace(' ', 'T')).toLocaleDateString('id-ID', { day: 'numeric', month: 'short', year: 'numeric' }) + (jam ? ', ' + s.slice(11, 16) : ''),
  // Angka yang diketik cara Indonesia: '1.000' = 1000, '1,5' = 1.5. NaN bila bukan angka.
  // Hanya bentuk itu yang diterima: '-5', '1e3', '5 sak', dan '1,500' (lebih dari 2 desimal) ditolak.
  baca(s) {
    s = s.trim();
    if (/^\d{1,3}(\.\d{3})+(,\d{1,2})?$/.test(s)) s = s.replaceAll('.', '');
    return /^\d+([.,]\d{1,2})?$/.test(s) ? Number(s.replace(',', '.')) : NaN;
  },
  // Teks dari pengguna dibersihkan dulu supaya tidak terbaca sebagai HTML
  esc: s => String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c])),

  // ---------- Kategori barang: nama, warna kotak di Gudang, warna latar kartu ----------
  kategori: {
    semen: ['Semen', '#7D8590', '#ECEDEF'], cat: ['Cat', '#2F7FD8', '#E7F0FE'], pasir: ['Pasir & batu', '#C08420', '#FBF0DC'],
    bata: ['Bata', '#C9552E', '#FCEAE3'], besi: ['Besi', '#55657A', '#ECEFF3'], pipa: ['Pipa', '#1D9E75', '#E6F4EF'],
    kayu: ['Kayu', '#8B5E34', '#F5ECE2'], keramik: ['Keramik', '#7F77DD', '#EEEDFE'], paku: ['Paku & baut', '#6B6560', '#F1EFEA'],
    umum: ['Lainnya', '#A0856A', '#F3EEE6'],
  },

  // ---------- Potongan tampilan ----------
  lencanaStok: b => !b.restok ? '' : b.stok <= 0 ? '<span class="lencana bahaya">Habis</span>' : '<span class="lencana waspada">Menipis</span>',
  kosong: teks => `<div class="kosong"><img src="ilustrasi/kosong.png" alt="">${teks}</div>`,
  inisial(nama, kelas = '') {
    const huruf = nama.replace(/^(PT|CV|UD|Toko) /i, '').split(' ').slice(0, 2).map(k => [...k][0]).join('').toUpperCase();
    return `<span class="inisial ${kelas}">${TB.esc(huruf)}</span>`;
  },
  // Batang isi rak: hijau, kuning mulai 90%, merah bila penuh
  warnaIsi: persen => persen >= 100 ? '#D64545' : persen >= 90 ? '#E59A13' : '#1D9E75',
  batang: persen => `<span class="batang"><i style="width:${Math.min(100, persen)}%;background:${TB.warnaIsi(persen)}"></i></span>`,
  persenRak: r => Math.floor(r.terisi * 100 / r.kapasitas),
  // Warna lencana tiap jenis catatan keluar masuk
  lencanaJenis: j => `<span class="lencana ${{ 'Masuk': 'sukses', 'Keluar': 'netral' }[j] || 'bahaya'}">${TB.esc(j)}</span>`,
  barisMutasi: m => `<div class="baris-kecil"><div class="isi"><b>${TB.esc(m.barang)}</b><small>${TB.tanggal(m.tanggal)} · ${TB.esc(m.alasan)}</small></div>${TB.lencanaJenis(m.jenis)}<b class="angka">${TB.angka(m.jumlah)}</b></div>`,
  ramalan: b => b.hariHabis === null ? 'Belum ada data keluar' : b.stok <= 0 ? 'Sudah habis' : `Habis dalam ${TB.angka(b.hariHabis)} hari`,

  // Pesan singkat di bawah layar
  kabar(teks, gagal = false) {
    const t = $('kabar') || document.body.appendChild(Object.assign(document.createElement('div'), { id: 'kabar' }));
    t.textContent = teks;
    t.className = 'toast tampil' + (gagal ? ' gagal' : '');
    clearTimeout(TB.jam);
    TB.jam = setTimeout(() => t.classList.remove('tampil'), 4000);
  },

  // Dialog ya / tidak. Contoh: if (await TB.tanya('Hapus?', '...')) ...
  tanya(judul, isi, ya = 'Hapus') {
    const d = document.createElement('dialog');
    d.className = 'dialog';
    d.innerHTML = `<form method="dialog"><h2>${TB.esc(judul)}</h2><p>${TB.esc(isi)}</p><div class="aksi"><button class="tombol" value="">Batal</button><button class="tombol bahaya" value="ya">${ya}</button></div></form>`;
    document.body.append(d);
    d.showModal();
    return new Promise(jawab => d.onclose = () => { d.remove(); jawab(d.returnValue === 'ya'); });
  },

  // Panel yang meluncur dari kanan
  laci(id, buka) { $(id).classList.toggle('buka', buka); $('bayang').classList.toggle('buka', buka); },
  adaLaci: () => document.querySelector('.laci.buka'),
};

window.chrome?.webview?.addEventListener('message', e => { TB.tunggu[e.data.id](e.data); delete TB.tunggu[e.data.id]; });

// Tombol dengan kelas khusus-pemilik disembunyikan untuk petugas. C# tetap memeriksanya lagi.
TB.panggil('akun').then(a => document.body.classList.toggle('petugas', !a.pemilik));
