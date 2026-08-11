import { jsPDF } from 'jspdf'
import autoTable from 'jspdf-autotable'

const NAVY = [16, 36, 63]
const ABU = [115, 135, 161]

/**
 * Menyusun berkas PDF satu laporan: kepala berisi identitas toko dan saringan
 * yang sedang dipakai, ringkasan angka penting, lalu tabelnya.
 *
 * Angka sengaja dikirim sudah dalam bentuk teks siap tampil, supaya tabel di
 * layar dan di PDF tidak pernah memformat angka dengan cara yang berbeda.
 */
export function eksporPdf({
  judul,
  subjudul,
  cabang,
  saringan = [],
  ringkasan = [],
  kolom,
  baris,
  perataanKanan = [],
  namaBerkas
}) {
  const doc = new jsPDF({ orientation: 'landscape', unit: 'pt', format: 'a4' })
  const lebar = doc.internal.pageSize.getWidth()
  let y = 44

  doc.setFont('helvetica', 'bold')
  doc.setFontSize(16)
  doc.setTextColor(...NAVY)
  doc.text(judul, 40, y)

  doc.setFont('helvetica', 'normal')
  doc.setFontSize(9)
  doc.setTextColor(...ABU)
  doc.text(cabang || 'GROSIRA', lebar - 40, y, { align: 'right' })

  y += 16
  if (subjudul) {
    doc.setFontSize(10)
    doc.setTextColor(...ABU)
    doc.text(subjudul, 40, y)
    y += 14
  }

  if (saringan.length > 0) {
    doc.setFontSize(9)
    doc.setTextColor(...ABU)
    doc.text(saringan.map(([k, v]) => `${k}: ${v}`).join('   ·   '), 40, y)
    y += 14
  }

  doc.setFontSize(8)
  doc.setTextColor(...ABU)
  doc.text(
    `Dicetak ${new Date().toLocaleString('id-ID', {
      day: '2-digit', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit'
    })}`,
    40,
    y
  )
  y += 18

  if (ringkasan.length > 0) {
    autoTable(doc, {
      startY: y,
      body: [ringkasan.map(([label, nilai]) => `${label}\n${nilai}`)],
      theme: 'plain',
      styles: { fontSize: 9, cellPadding: 6, textColor: NAVY, lineWidth: 0.5, lineColor: [221, 227, 236] },
      margin: { left: 40, right: 40 }
    })
    y = doc.lastAutoTable.finalY + 16
  }

  const rataKanan = {}
  perataanKanan.forEach((i) => {
    rataKanan[i] = { halign: 'right' }
  })

  autoTable(doc, {
    startY: y,
    head: [kolom],
    body: baris,
    theme: 'striped',
    headStyles: { fillColor: NAVY, textColor: 255, fontSize: 9 },
    styles: { fontSize: 8.5, cellPadding: 4 },
    columnStyles: rataKanan,
    margin: { left: 40, right: 40 },
    didDrawPage: () => {
      const halaman = doc.internal.getNumberOfPages()
      doc.setFontSize(8)
      doc.setTextColor(...ABU)
      doc.text(
        `Halaman ${halaman}`,
        lebar - 40,
        doc.internal.pageSize.getHeight() - 20,
        { align: 'right' }
      )
    }
  })

  doc.save(namaBerkas)
}
