namespace SistemTokoInventori
{
    // Isi awal database baru: 30 barang, 5 supplier, 8 pelanggan, 10 nota, 4 barang masuk
    public static class DataContoh
    {
        public const string Sql = @"
INSERT INTO Pelanggan (Nama,Telepon,Alamat,Poin) VALUES
('Budi Santoso','0812-1111-2222','Sleman',23),
('Siti Aminah','0856-3333-4444','Yogyakarta',64),
('Joko Prasetyo','0813-7000-0103','Bantul',200),
('Rina Wulandari','0821-7000-0104','Sleman',27),
('CV Griya Asri','0274-700-0105','Yogyakarta',726),
('Agus Setiawan','0838-7000-0106','Klaten',140),
('Dewi Anggraini','0877-7000-0107','Kulon Progo',11),
('Bambang Sutrisno','0812-7000-0108','Gunungkidul',344);

INSERT INTO Supplier (Nama_Supplier,Kontak,Alamat) VALUES
('PT Sumber Bangunan','0812-1111-2222','Jakarta'),
('CV Jaya Material','0856-3333-4444','Bekasi'),
('UD Besi Makmur','0813-5555-0101','Sleman'),
('Toko Kayu Barokah','0857-5555-0202','Bantul'),
('CV Keramik Asri','0819-5555-0303','Klaten');

INSERT INTO Item (Kode,Nama,Tipe,HargaBeli,HargaJual,Stok,MinStok,Satuan,Barcode,ID_Supplier,IsiPerSlot) VALUES
('SMN-01','Semen 50kg','Fisik',60000,65000,50,5,'sak','8990000001',1,20),
('CAT-01','Cat Tembok 5kg','Fisik',75000,85000,30,3,'pcs','8990000002',1,24),
('PAS-01','Pasir','Fisik',170000,200000,20,2,'m3','',2,5),
('BBT-01','Batu Bata','Fisik',900,1100,500,50,'pcs','',2,250),
('SMN-02','Semen 40kg','Fisik',52000,57000,80,10,'sak','8990000003',1,25),
('SMN-03','Semen Putih 40kg','Fisik',88000,98000,12,5,'sak','8990000004',1,25),
('MRT-01','Mortar Perekat 40kg','Fisik',72000,82000,36,8,'sak','8990000005',1,25),
('CAT-02','Cat Genteng 4kg','Fisik',118000,138000,14,4,'kaleng','8990000006',1,24),
('CAT-03','Cat Kayu dan Besi 1kg','Fisik',58000,69000,3,6,'kaleng','8990000007',1,40),
('CAT-04','Thinner 1 liter','Fisik',19000,25000,40,10,'kaleng','8990000008',1,48),
('SPL-01','Batu Split 1-2 cm','Fisik',240000,285000,15,3,'m3','',2,5),
('BTK-01','Batako Press','Fisik',3200,4000,640,100,'pcs','',2,160),
('HBL-01','Bata Ringan 60x20x10','Fisik',8200,9800,720,120,'pcs','',2,120),
('BSI-01','Besi Beton 8mm 12m','Fisik',46000,54000,150,30,'batang','',3,75),
('BSI-02','Besi Beton 10mm 12m','Fisik',71000,82000,120,25,'batang','',3,60),
('BSI-03','Besi Beton 12mm 12m','Fisik',101000,117000,60,20,'batang','',3,40),
('HLW-01','Hollow Galvanis 4x4 6m','Fisik',82000,96000,45,10,'batang','',3,30),
('PPA-01','Pipa PVC 3 inch 4m','Fisik',68000,82000,48,10,'batang','8990000009',3,24),
('PPA-02','Pipa PVC 1/2 inch 4m','Fisik',21000,27000,90,20,'batang','8990000010',3,90),
('KYU-01','Triplek 9mm 122x244','Fisik',118000,138000,70,10,'lembar','',4,35),
('KYU-02','Kayu Usuk 4x6 4m','Fisik',34000,42000,160,40,'batang','',4,40),
('KYU-03','Papan Cor 3m','Fisik',38000,47000,0,20,'lembar','',4,50),
('KRM-01','Keramik Lantai 40x40','Fisik',52000,63000,140,20,'dus','8990000011',5,20),
('KRM-02','Granit 60x60','Fisik',145000,172000,66,10,'dus','8990000012',5,12),
('GTG-01','Genteng Beton','Fisik',7800,9500,1200,200,'pcs','',5,200),
('PKU-01','Paku Kayu 7cm','Fisik',16000,21000,75,15,'kg','8990000013',3,50),
('SKR-01','Sekrup Gypsum 1 inch','Fisik',32000,40000,8,10,'dus','8990000014',3,60),
('ENG-01','Engsel Pintu 4 inch','Fisik',17000,23000,55,10,'pasang','8990000015',3,100),
('EMB-01','Ember Cor','Fisik',6500,10000,40,10,'pcs','8990000016',1,40),
('JSA-01','Ongkos Kirim Pickup','Jasa',0,50000,0,0,'trip','',NULL,0);

INSERT INTO Transaksi (Tanggal,Total,Bayar,Kembalian,Diskon,PoinDipakai,PoinDidapat,ID_Pelanggan) VALUES
('2026-12-20 10:30',130000,150000,20000,0,0,13,1),
('2026-12-21 09:12',3940000,3940000,0,50000,100,394,5),
('2026-12-22 08:47',390000,500000,110000,0,0,39,2),
('2026-12-22 14:20',72000,100000,28000,0,0,0,NULL),
('2026-12-23 11:05',1600000,1600000,0,0,0,160,3),
('2026-12-24 10:02',3347000,3500000,153000,25000,50,334,8),
('2026-12-26 13:38',272000,300000,28000,0,0,27,4),
('2026-12-26 15:51',1257000,1257000,0,0,0,125,6),
('2026-12-27 09:26',3122000,3122000,0,100000,0,312,5),
('2026-12-27 16:09',117000,150000,33000,0,0,11,7);

INSERT INTO Detail_Transaksi (ID_Transaksi,ID_Item,Qty,HargaSatuan,DiskonItem,Subtotal) VALUES
(1,1,2,65000,0,130000),
(2,5,30,57000,0,1710000),
(2,15,20,82000,0,1640000),
(2,3,3,200000,0,600000),
(2,30,1,50000,0,50000),
(3,2,4,85000,0,340000),
(3,10,2,25000,0,50000),
(4,26,2,21000,0,42000),
(4,29,3,10000,0,30000),
(5,4,500,1100,0,550000),
(5,3,2,200000,0,400000),
(5,1,10,65000,0,650000),
(6,23,45,63000,0,2835000),
(6,7,6,82000,0,492000),
(6,30,1,50000,0,50000),
(7,18,2,82000,0,164000),
(7,19,4,27000,0,108000),
(8,20,5,138000,0,690000),
(8,21,12,42000,0,504000),
(8,26,3,21000,0,63000),
(9,13,240,9800,0,2352000),
(9,7,10,82000,0,820000),
(9,30,1,50000,0,50000),
(10,28,4,23000,0,92000),
(10,10,1,25000,0,25000);

INSERT INTO Pembelian (Tanggal,Total,ID_Supplier) VALUES
('2026-12-18 08:15',4356000,1),
('2026-12-19 09:40',11080000,3),
('2026-12-21 13:10',7470000,2),
('2026-12-24 08:30',11440000,5);

INSERT INTO Detail_Pembelian (ID_Pembelian,ID_Item,Qty,HargaBeli,Subtotal) VALUES
(1,1,40,60000,2400000),
(1,2,20,75000,1500000),
(1,10,24,19000,456000),
(2,14,100,46000,4600000),
(2,15,80,71000,5680000),
(2,26,50,16000,800000),
(3,3,15,170000,2550000),
(3,13,600,8200,4920000),
(4,23,100,52000,5200000),
(4,25,800,7800,6240000);";
    }
}
