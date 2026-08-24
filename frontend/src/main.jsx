import React from 'react'
import ReactDOM from 'react-dom/client'
import { HashRouter, Routes, Route, Navigate } from 'react-router-dom'

import 'bootstrap/dist/css/bootstrap.min.css'
import 'bootstrap-icons/font/bootstrap-icons.css'
import './gaya.css'

import Kerangka from './components/Kerangka'
import Masuk from './pages/Masuk'
import Kasir from './pages/Kasir'
import Dasbor from './pages/Dasbor'
import Stok from './pages/Stok'
import Piutang from './pages/Piutang'
import Hutang from './pages/Hutang'
import Pembelian from './pages/Pembelian'
import Laporan from './pages/Laporan'
import Nota from './pages/Nota'
import Gudang from './pages/Gudang'
import Pelanggan from './pages/Pelanggan'
import Pemasok from './pages/Pemasok'
import Produk from './pages/Produk'
import Struk from './pages/Struk'
import Shift from './pages/Shift'
import Retur from './pages/Retur'
import Pengguna from './pages/Pengguna'
import Harga from './pages/Harga'
import Pengiriman from './pages/Pengiriman'
import SuratJalan from './pages/SuratJalan'
import { ambilToken } from './lib/api'

function Terlindungi({ children }) {
  return ambilToken() ? children : <Navigate to="/masuk" replace />
}

ReactDOM.createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <HashRouter>
      <Routes>
        <Route path="/masuk" element={<Masuk />} />
        <Route
          path="/struk/:id"
          element={
            <Terlindungi>
              <Struk />
            </Terlindungi>
          }
        />
        <Route
          path="/surat-jalan/:id"
          element={
            <Terlindungi>
              <SuratJalan />
            </Terlindungi>
          }
        />
        <Route
          path="/"
          element={
            <Terlindungi>
              <Kerangka />
            </Terlindungi>
          }
        >
          <Route index element={<Navigate to="/kasir" replace />} />
          <Route path="kasir" element={<Kasir />} />
          <Route path="nota" element={<Nota />} />
          <Route path="shift" element={<Shift />} />
          <Route path="retur" element={<Retur />} />
          <Route path="dasbor" element={<Dasbor />} />
          <Route path="stok" element={<Stok />} />
          <Route path="gudang" element={<Gudang />} />
          <Route path="produk" element={<Produk />} />
          <Route path="pelanggan" element={<Pelanggan />} />
          <Route path="pemasok" element={<Pemasok />} />
          <Route path="pembelian" element={<Pembelian />} />
          <Route path="pengiriman" element={<Pengiriman />} />
          <Route path="harga" element={<Harga />} />
          <Route path="piutang" element={<Piutang />} />
          <Route path="hutang" element={<Hutang />} />
          <Route path="laporan" element={<Laporan />} />
          <Route path="pengguna" element={<Pengguna />} />
        </Route>
        <Route path="*" element={<Navigate to="/kasir" replace />} />
      </Routes>
    </HashRouter>
  </React.StrictMode>
)
