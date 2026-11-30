# PRD: JeiLangkung

Dokumen kebutuhan produk untuk game JeiLangkung, Kelompok 6, mata kuliah Pemrograman Permainan Digital, ITK Balikpapan. Status dokumen: draf kerja. Bagian bertanda **Terbuka** belum diputuskan tim.

## 1. Ringkasan

JeiLangkung adalah game horor ritual 2D dengan judul cerita **Dikala Malam, Masa Kelam**. Kilo 15, Balikpapan, gelap total tanpa kabar kapan listrik menyala. Tiga mahasiswa di kamar kos memanggil Jelangkung untuk bertanya: "Apakah lampu akan menyala malam ini?" Jawabannya selalu YA, sampai lilin terakhir padam.

Tema: harapan yang tak kunjung usai. Menunggu lampu menyala sama seperti menunggu janji yang tidak ditepati. Penyebab pemadaman (kebijakan) disampaikan tersirat lewat HP dan grup chat warga, tanpa menyebut perusahaan atau tokoh nyata. Tema dikaitkan dengan SDG 7, 11, dan 13.

## 2. Tujuan

| Tujuan | Ukuran keberhasilan |
|---|---|
| Menyampaikan cerita horor lokal yang utuh dari awal sampai ending | Pemain bisa memainkan Scene 1 sampai Scene 4 dan mencapai minimal satu ending |
| Mekanik ritual mudah dipahami tanpa penjelasan panjang | Pada playtest, pemain mengerti cara memakai bar genggaman dan arti lilin tanpa bantuan |
| Ketegangan terjaga dengan kamera diam di satu ruangan | Pemain merasakan tekanan dari lilin, tanda horor kecil, dan jumpscare |
| Pesan sosial tersampaikan secara tersirat | Pemain mengaitkan pemadaman dengan kabar di HP tanpa tokoh mengucapkannya |

## 3. Pemain dan platform

- **Pemain:** remaja dan dewasa yang menyukai horor psikologis, khususnya cerita horor lokal Indonesia.
- **Platform utama:** desktop Windows. macOS sebagai target tambahan. Web (WebGL) mungkin ditambahkan; **Terbuka** (D-12).
- **Input:** keyboard dan mouse.
- **Durasi demo:** **Terbuka** (D-10).

## 4. Tokoh

| Tokoh | Peran cerita | Peran gameplay |
|---|---|---|
| Raka (pemain) | Memegang Jelangkung; sudut pandang kamera | Keseimbangan boneka dan mencabut jarum |
| Ayu | Tahu mantra dari neneknya | Membaca mantra, bertanya ke Jelangkung, memberi petunjuk ritual |
| Dimas | Anak teknik yang skeptis | Reaksi dan komentar; ikut memegang boneka |
| Si Penunggu | Arwah penghuni lama kos yang tidak pernah dipulangkan; hidup dari harapan orang lain, karena itu selalu menjawab YA | Mata merah, tulisan pensil sendiri, jumpscare |

Sejak 10 November 2026 pemeran hanya tiga tokoh: Raka, Ayu, dan Dimas. Nisa dihapus.

## 5. Alur cerita

| Scene | Isi | Mekanik | Status |
|---|---|---|---|
| 1 Kilo 15 Padam | Tiga mahasiswa mengerjakan tugas, gardu mendengung, notifikasi berita "kebijakan energi" dan grup warga "Info pemadaman: —", lampu padam, baterai menipis, Dimas menemukan boneka penghuni lama di lemari, keputusan bertanya ke Jelangkung | Periksa laptop dan catatan, buka HP, senter HP | Prototype dapat dimainkan |
| 2 Datang Tak Dijemput | Lilin dinyalakan, mantra Ayu, "kamu ada di sini?", "kamu penghuni kos ini?", Raka bertanya "apakah lampu akan menyala malam ini?", semua dijawab YA; tanda kecil, boneka meronta, cabut 10 jarum. Lampu menyala sebagai harapan palsu: grup warga mengabarkan pemadaman diperpanjang, lalu lampu padam lagi | Empat lilin sebagai waktu, YA/TIDAK, keseimbangan boneka, cabut jarum, jumpscare ringan, chat HP | Prototype dapat dimainkan |
| 3 Harapan Tak Kunjung Usai | Lilin cadangan; jawaban saling bertentangan (pulang YA, tinggal YA); pensil menulis "BELUM... TUNGGU"; ketukan pintu; chat warga tentang sosok berleher panjang di lorong; bayangan keempat di dinding; pintu terbuka dengan mata merah; buku catatan penghuni lama | Lilin lebih cepat habis, YA/TIDAK, keseimbangan lebih kuat, buku catatan | Prototype dapat dimainkan; isi buku catatan menunggu tim |
| 4 Pulang Tak Diantar | Lilin terakhir; lengan bayangan keempat menjulur ke boneka; Dimas panik ingin melempar boneka; Ayu mengucapkan kalimat perpisahan; azan Subuh | Pilihan 1/2, keseimbangan terakhir, tiga ending | Prototype dapat dimainkan; kalimat perpisahan dan audio azan menunggu tim |

**Ending:**
1. Lilin terakhir padam pada babak mana pun: gelap total, mata merah, jumpscare.
2. Entitas diusir kasar (memilih "Lempar bonekanya" di Babak 4): pensil menulis "TINGGAL", lilin padam, jumpscare.
3. Ending terbaik yang tetap pahit: bertahan sampai azan Subuh, lampu dan sinyal kembali, lalu HP bergetar: "pemadaman bergilir akan kembali dilaksanakan malam ini." Pensil bergerak sendiri ke YA. "Harapan tak kunjung usai." Pilihan Malam 2 memulai ritual lagi dari awal.

Ketiga ending sudah ada di prototype. Lampu yang menyala setelah jarum tercabut bukan lagi akhir baik, melainkan harapan palsu (K-22). Setelah akhir buruk, "Ulangi babak" memulai lagi dari awal babak itu.

## 6. Kebutuhan fitur

Prioritas: **W** wajib untuk demo, **P** penting, **O** opsional.

| ID | Fitur | Prioritas | Kriteria penerimaan | Status |
|---|---|---|---|---|
| F-01 | Menu judul: Open, pengaturan (volume, redup halus), keluar | W | Semua tombol bekerja dengan mouse dan keyboard; pengaturan tersimpan | Selesai |
| F-02 | Scene 1: dialog, tugas laptop/catatan, HP, pemadaman, senter | W | Alur bisa diselesaikan; jeda menghentikan pemadaman | Selesai |
| F-03 | Lilin sebagai batas waktu: empat lilin padam bergiliran, mulai sejak lilin pertama | W | Waktu berhenti saat jeda; lilin terakhir padam memicu ending 1 tepat sekali | Selesai (angka sementara) |
| F-04 | Keseimbangan boneka dengan bar mendatar | W | A/D, panah, atau mouse menggeser genggaman tanpa inersia; tujuan rontaan ditandai lebih dulu; pemain yang diam gagal; genggaman lepas mempercepat lilin | Selesai (angka sementara) |
| F-05 | Pertanyaan YA/TIDAK dengan pensil bergerak sendiri di kertas | W | Jawaban mengikuti naskah; pertanyaan tidak bisa diulang saat pensil bergerak | Selesai |
| F-06 | Tanda horor kecil gaya FNAF (air bergetar, api condong, bayangan, boneka tersentak, ketukan, pintu terbuka, bayangan keempat, angin) | P | Tiap tanda muncul sekali pada momen naskahnya | Selesai untuk Babak 2 sampai 4 |
| F-07 | Mantra dengan ritme | P | Bentuk input diputuskan (D-02), lalu dapat diselesaikan tanpa membaca panduan | Terbuka |
| F-08 | Perawatan lilin | P | Pemain bisa memperpanjang lilin dengan biaya yang jelas | Terbuka (D-07) |
| F-09 | HP sebagai monitor: chat warga, baterai, sinyal | P | Cek HP mengurangi baterai; pesan baru muncul sesuai alur | Sebagian: chat muncul sesuai naskah dan baterai turun tiap dibuka; HP belum bisa dicek bebas |
| F-10 | Minigame cabut 10 jarum dari boneka, tugas terakhir Babak 2 | W | Tahan untuk mencabut; satu cabutan memicu jumpscare ringan; semua tercabut sebelum lilin habis memicu lampu menyala (harapan palsu) | Selesai (angka sementara) |
| F-11 | Penutupan ritual dan pemilihan ending 2 dan 3 | W | Setiap sesi memicu satu ending; prioritas bila waktu habis bersamaan sudah ditetapkan | Sebagian: tiga ending dapat dicapai; kalimat perpisahan yang benar menunggu tim (D-11) |
| F-12 | Main ulang dan kembali ke menu tanpa sisa state | W | Lilin, genggaman, dan audio kembali ke awal | Selesai |
| F-13 | Peringatan konten sebelum ritual | W | Tampil sebelum Scene 2 dan bisa dilewati | Selesai |
| F-14 | Babak dan ulangi babak | P | Setiap babak diawali judul dan jam cerita serta memakai empat lilin baru; setelah akhir buruk pemain bisa mengulang dari awal babak itu dengan keadaan babak sebelumnya | Selesai (angka sementara) |
| F-15 | Pensil menulis sendiri dan buku catatan penghuni lama | P | Huruf muncul tanpa input dan tetap di kertas; buku dibaca per halaman | Selesai; isi buku menunggu tim (D-11) |

## 7. Arah visual dan audio

- 2D grayscale dalam satu ruangan sempit, dirender pada 480 x 270 dengan empat tingkat abu dan dither. Hanya api lilin (kuning) dan mata entitas (merah) yang berwarna. Cahaya layar HP putih keabu-abuan dan dingin.
- Sejak 14 November 2026 (K-21): di luar cahaya lilin hitam pekat, dither berpita, grain film, vignette, kontur hitam pada tokoh, bayangan tokoh dan boneka di dinding yang ikut bergoyang dengan api, serta ekspresi takut yang naik tiap babak.
- Kamera diam. Pemain tidak berjalan; memantau, merapal, dan bereaksi.
- Referensi: Last Report, World of Horror, Manus Sors, The Long-Necked Woman, manga horor Junji Ito, dan workflow tim "pixel dari foto atau video".
- Teks UI memakai font VT323 dengan panel bergaya komik retro.
- Audio: dengung listrik yang melemah, jangkrik, angin, getar HP, goresan pensil, azan Subuh untuk ending, dan jumpscare. Prototype masih memakai suara prosedural.
- Dialog dan chat memakai logat Balikpapan ("kah", "ih", "bah").
- Arah 2D grayscale empat abu yang dramatis dipilih pengguna pada 14 November 2026 (K-21). Konfirmasi tim untuk visual akhir dan kemungkinan 3D tetap tercatat di D-01.

## 8. Kebutuhan non-fungsional

- Unity **6000.3.25f1** (Unity 6.3 LTS), Universal 2D/URP. Seluruh tim memakai versi yang sama.
- Package: Input System, uGUI dan TextMeshPro, 2D Animation, PSD Importer, Aseprite Importer, Test Framework. Package baru hanya dengan kesepakatan tim.
- Logika inti (lilin, genggaman, alur ritual) terpisah dari tampilan dan diuji dengan test EditMode; integrasi diuji dengan PlayMode.
- Aksesibilitas: semua menu bisa dipakai dengan keyboard, fokus tombol terlihat, kontras teks memenuhi WCAG AA, pengaturan "redup halus" mengurangi kedip dan guncangan.
- Data naskah, dialog, dan angka waktu disimpan di ScriptableObject agar bisa diubah lewat Inspector.
- Aset pihak ketiga dicatat sumber dan lisensinya; font memakai SIL OFL.

## 9. Konten dan etika

- Konten horor okultisme lokal ditampilkan sebagai fiksi dan budaya, dengan peringatan konten.
- Tidak memakai merek WhatsApp, nama PLN, atau tokoh nyata di dalam game. Nama grup, berita, dan instansi dibuat fiktif.
- Ironi Balikpapan sebagai Kota Minyak cukup ditampilkan lewat gambar.

## 10. Keputusan terbuka

| ID | Pertanyaan |
|---|---|
| D-01 | Bentuk visual akhir: gaya 2D yang mana, atau 3D |
| D-02 | Input mantra: tombol ritme, mengetik, mikrofon, atau gabungan |
| D-03 | Satu pemain dengan tokoh pendamping, atau co-op |
| D-04 | Awal ritual: dipilih tokoh atau perlengkapan muncul sendiri |
| D-07 | Perawatan lilin dan kelanjutan waktu ke Scene 3 |
| D-08 | Si Penunggu selalu YA, atau mood acak sesuai GDD; tanda saat entitas berbohong |
| D-09 | Cara menutup ritual yang benar; apakah Malam 2 dimainkan atau hanya kembali ke awal ritual |
| D-10 | Durasi demo, tenggat, dan pembagian kerja |
| D-11 | Isi buku catatan, kalimat perpisahan, tanda saat entitas berbohong, alasan jarum di boneka (pengganti adegan Nisa hilang sudah diputuskan: bayangan keempat, K-23) |
| D-12 | Target perangkat demo (Windows, macOS, Web) |

## 11. Rencana kerja

| Tahap | Hasil |
|---|---|
| 1 | Visual 4 abu dramatis (K-21). Prototype selesai 14 November 2026; review tim |
| 2 | Scene 3: kabar diperpanjang dan eskalasi dengan tiga tokoh. Prototype selesai 14 November 2026; isi buku catatan menunggu tim |
| 3 | Scene 4: penutupan ritual dan tiga ending. Prototype selesai 14 November 2026; kalimat perpisahan dan audio azan menunggu tim |
| 4 | Audio final, playtest, perbaikan, build demo |

Pembagian tahap ke branch `gamedev-1` dan `gamedev-2` ditentukan tim. Alur branch dan instalasi ada di [README](README.md).
