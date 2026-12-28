// Mencetak satu nota sebagai struk 80 mm. Jendela cetak Windows juga menyediakan "Save as PDF".
function cetakStruk(n) {
  const struk = $('struk') || document.body.appendChild(Object.assign(document.createElement('div'), { id: 'struk' }));
  struk.innerHTML = `
    <h1>TB. Luwes</h1><p>Sistem Toko Bangunan</p><hr>
    ${TB.ln('Nota', TB.nota(n.id))}${TB.ln('Tanggal', TB.tanggal(n.tanggal))}${TB.ln('Pembeli', TB.esc(n.pelanggan))}<hr>
    ${n.baris.map(b => `<div>${TB.esc(b.nama)}</div>` + TB.ln(`${TB.angka(b.qty)} ${TB.esc(b.satuan)} × ${TB.angka(b.harga)}`, TB.angka(b.subtotal))).join('')}<hr>
    ${rincianBayar(n)}<hr>
    <p>Terima kasih</p>`;

  // Tinggi kertas mengikuti panjang struk (96 px = 25,4 mm)
  const tinggi = Math.ceil(struk.offsetHeight * 25.4 / 96) + 2;
  struk.insertAdjacentHTML('beforeend', `<style>@page { size: 80mm ${tinggi}mm; margin: 0; }</style>`);
  window.print();
}

// Diskon sampai poin: dipakai struk, layar lunas, dan riwayat
function rincianBayar(n) {
  return (n.diskon ? TB.ln('Diskon', '− ' + TB.rp(n.diskon)) : '') +
    (n.poinDipakai ? TB.ln(`Potongan ${n.poinDipakai} poin`, '− ' + TB.rp(n.potonganPoin)) : '') +
    TB.ln('<b>Total</b>', `<b>${TB.rp(n.total)}</b>`) + TB.ln('Bayar', TB.rp(n.bayar)) + TB.ln('Kembalian', TB.rp(n.kembalian)) +
    (n.poinDidapat ? TB.ln('Poin didapat', '+' + n.poinDidapat) : '');
}
