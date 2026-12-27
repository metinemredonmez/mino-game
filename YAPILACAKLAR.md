# Yapılacaklar

## 1. Demoya 21 birleşimi ekle

27 Aralık 2026'da sonraya bırakıldı. Çocuklarla ilk denemeden (Kapı 1) önce yapılmalı, çünkü Kapı 1 bu keşfi ölçüyor.

- Şu an yalnızca dal + dal ve tahta + tahta birleşiyor.
- Eklenecek: 6 malzeme (dal, yaprak, kabuk, taş, yosun, çiçek), 21 ikili ve 3 özel birleşim. Tablo `Mino-Island-MVP-Plani.pdf` sayfa 3'te.
- Birleşimler koda değil bir JSON tablosuna yazılacak (`a, b, sonuç, tepki`), sonra Unity'ye taşınacak.
- Mino her nesneye altı tepkiden biriyle karşılık verecek: tak, çal, bin, uyu, kaç, omuz silk.
- Bitti sayılması için: 24 birleşimin hepsi sonuç veriyor, her nesne Mino'ya verilebiliyor ve test bunları kapsıyor.

## 2. Aynı ekranda iki çocuk

Oyun şu an tek parmağı dinliyor. MVP planı iki çocuğun aynı anda sürükleyebilmesini istiyor.

## 3. Unity projesini doğrula

`unity-projesi` branch'i Unity 6 editöründe henüz açılmadı. Adımlar taslak PR'da: https://github.com/metinemredonmez/mino-game/pull/2
