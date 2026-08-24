using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Grosira.Api.Migrations
{
    /// <inheritdoc />
    public partial class Awal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            // ------------------------------------------------------------
            // Bagian yang tidak bisa dinyatakan lewat model EF.
            // Ekstensi dipasang lebih dulu karena kolom id memakai
            // gen_random_uuid() sebagai nilai bawaan.
            // ------------------------------------------------------------
            migrationBuilder.Sql(@"CREATE EXTENSION IF NOT EXISTS ""uuid-ossp"";");
            migrationBuilder.Sql(@"CREATE EXTENSION IF NOT EXISTS ""pgcrypto"";");

            migrationBuilder.CreateTable(
                name: "cabang",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    kode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    nama = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    alamat = table.Column<string>(type: "text", nullable: true),
                    aktif = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("cabang_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "kategori",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nama = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("kategori_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "level_harga",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nama = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    urutan = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0")
                },
                constraints: table =>
                {
                    table.PrimaryKey("level_harga_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "pemasok",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    kode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    nama = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    telepon = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    alamat = table.Column<string>(type: "text", nullable: true),
                    tempo_hari = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0"),
                    aktif = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pemasok_pkey", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "gudang",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    nama = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    alamat = table.Column<string>(type: "text", nullable: true),
                    aktif = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("gudang_pkey", x => x.id);
                    table.ForeignKey(
                        name: "gudang_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "pengguna",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nama = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    username = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    peran = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    aktif = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pengguna_pkey", x => x.id);
                    table.CheckConstraint("pengguna_peran_check", "((peran)::text = ANY ((ARRAY['Pemilik'::character varying, 'Kasir'::character varying, 'Gudang'::character varying, 'Admin'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "pengguna_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "produk",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    kode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    barcode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    nama = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    kategori_id = table.Column<Guid>(type: "uuid", nullable: true),
                    satuan_dasar = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'pcs'::character varying"),
                    harga_pokok_rata = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValueSql: "0"),
                    harga_jual_dasar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    harga_minimum = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    titik_pesan_ulang = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false, defaultValueSql: "0"),
                    pakai_batch = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    aktif = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("produk_pkey", x => x.id);
                    table.ForeignKey(
                        name: "produk_kategori_id_fkey",
                        column: x => x.kategori_id,
                        principalTable: "kategori",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "pelanggan",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    kode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    nama = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    telepon = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    alamat = table.Column<string>(type: "text", nullable: true),
                    level_harga_id = table.Column<Guid>(type: "uuid", nullable: true),
                    limit_kredit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    tempo_hari = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0"),
                    aktif = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pelanggan_pkey", x => x.id);
                    table.ForeignKey(
                        name: "pelanggan_level_harga_id_fkey",
                        column: x => x.level_harga_id,
                        principalTable: "level_harga",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "opname",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Draft'::character varying"),
                    dibuat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("opname_pkey", x => x.id);
                    table.CheckConstraint("opname_status_check", "((status)::text = ANY ((ARRAY['Draft'::character varying, 'Selesai'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "opname_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "opname_dibuat_oleh_fkey",
                        column: x => x.dibuat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "pembelian",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pemasok_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Draft'::character varying"),
                    jatuh_tempo = table.Column<DateOnly>(type: "date", nullable: true),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    terbayar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    catatan = table.Column<string>(type: "text", nullable: true),
                    alasan_batal = table.Column<string>(type: "text", nullable: true),
                    dibatalkan_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibatalkan_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    dibuat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pembelian_pkey", x => x.id);
                    table.CheckConstraint("pembelian_status_check", "((status)::text = ANY ((ARRAY['Draft'::character varying, 'Dipesan'::character varying, 'Sebagian'::character varying, 'Diterima'::character varying, 'Batal'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "pembelian_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "pembelian_dibatalkan_oleh_fkey",
                        column: x => x.dibatalkan_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "pembelian_dibuat_oleh_fkey",
                        column: x => x.dibuat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "pembelian_pemasok_id_fkey",
                        column: x => x.pemasok_id,
                        principalTable: "pemasok",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "shift_kasir",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pengguna_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dibuka_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ditutup_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modal_awal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    kas_sistem = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    kas_fisik = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    selisih = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    jumlah_nota = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0"),
                    penjualan_tunai = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    penjualan_nontunai = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    penjualan_tempo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    setoran_piutang = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    retur_tunai = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    kas_masuk = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    kas_keluar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    catatan_buka = table.Column<string>(type: "text", nullable: true),
                    catatan_tutup = table.Column<string>(type: "text", nullable: true),
                    ditutup_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Terbuka'::character varying")
                },
                constraints: table =>
                {
                    table.PrimaryKey("shift_kasir_pkey", x => x.id);
                    table.CheckConstraint("shift_kasir_status_check", "((status)::text = ANY ((ARRAY['Terbuka'::character varying, 'Ditutup'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "shift_kasir_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "shift_kasir_ditutup_oleh_fkey",
                        column: x => x.ditutup_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "shift_kasir_pengguna_id_fkey",
                        column: x => x.pengguna_id,
                        principalTable: "pengguna",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "kartu_stok",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    waktu = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    jenis = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    referensi_id = table.Column<Guid>(type: "uuid", nullable: true),
                    referensi_nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    qty_masuk = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false, defaultValueSql: "0"),
                    qty_keluar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false, defaultValueSql: "0"),
                    saldo_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    hpp_dasar = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValueSql: "0"),
                    catatan = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("kartu_stok_pkey", x => x.id);
                    table.CheckConstraint("kartu_stok_jenis_check", "((jenis)::text = ANY ((ARRAY['Pembelian'::character varying, 'Penjualan'::character varying, 'Retur'::character varying, 'Opname'::character varying, 'Transfer'::character varying, 'Penyesuaian'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "kartu_stok_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "kartu_stok_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "produk_satuan",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nama = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    faktor = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    barcode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    urutan = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0")
                },
                constraints: table =>
                {
                    table.PrimaryKey("produk_satuan_pkey", x => x.id);
                    table.CheckConstraint("produk_satuan_faktor_check", "(faktor > (0)::numeric)");
                    table.ForeignKey(
                        name: "produk_satuan_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "stok",
                columns: table => new
                {
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    qty_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false, defaultValueSql: "0"),
                    diperbarui_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("stok_pkey", x => new { x.cabang_id, x.produk_id });
                    table.ForeignKey(
                        name: "stok_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "stok_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "opname_baris",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    opname_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    qty_sistem = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    qty_fisik = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    selisih = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    nilai_selisih = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0")
                },
                constraints: table =>
                {
                    table.PrimaryKey("opname_baris_pkey", x => x.id);
                    table.ForeignKey(
                        name: "opname_baris_opname_id_fkey",
                        column: x => x.opname_id,
                        principalTable: "opname",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "opname_baris_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "pembelian_baris",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    pembelian_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    satuan_nama = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    faktor = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    qty_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    qty_diterima = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false, defaultValueSql: "0"),
                    qty_dasar_diterima = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false, defaultValueSql: "0"),
                    harga_satuan = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    batch_kode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    kedaluwarsa = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pembelian_baris_pkey", x => x.id);
                    table.ForeignKey(
                        name: "pembelian_baris_pembelian_id_fkey",
                        column: x => x.pembelian_id,
                        principalTable: "pembelian",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "pembelian_baris_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "penerimaan",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pembelian_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    nomor_surat_jalan = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    catatan = table.Column<string>(type: "text", nullable: true),
                    dibuat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("penerimaan_pkey", x => x.id);
                    table.ForeignKey(
                        name: "penerimaan_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "penerimaan_dibuat_oleh_fkey",
                        column: x => x.dibuat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "penerimaan_pembelian_id_fkey",
                        column: x => x.pembelian_id,
                        principalTable: "pembelian",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "retur_pembelian",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pembelian_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pemasok_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    alasan = table.Column<string>(type: "text", nullable: true),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    mengurangi_hutang = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    dibuat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("retur_pembelian_pkey", x => x.id);
                    table.ForeignKey(
                        name: "retur_pembelian_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_pembelian_dibuat_oleh_fkey",
                        column: x => x.dibuat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_pembelian_pemasok_id_fkey",
                        column: x => x.pemasok_id,
                        principalTable: "pemasok",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_pembelian_pembelian_id_fkey",
                        column: x => x.pembelian_id,
                        principalTable: "pembelian",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "kas_mutasi",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: true),
                    waktu = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    jenis = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    kategori = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    jumlah = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    keterangan = table.Column<string>(type: "text", nullable: false),
                    dicatat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("kas_mutasi_pkey", x => x.id);
                    table.CheckConstraint("kas_mutasi_jenis_check", "((jenis)::text = ANY ((ARRAY['Masuk'::character varying, 'Keluar'::character varying])::text[]))");
                    table.CheckConstraint("kas_mutasi_jumlah_check", "(jumlah > (0)::numeric)");
                    table.CheckConstraint("kas_mutasi_kategori_check", "((kategori)::text = ANY ((ARRAY['Operasional'::character varying, 'Kasbon'::character varying, 'Setoran'::character varying, 'Modal'::character varying, 'Lainnya'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "kas_mutasi_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "kas_mutasi_dicatat_oleh_fkey",
                        column: x => x.dicatat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "kas_mutasi_shift_id_fkey",
                        column: x => x.shift_id,
                        principalTable: "shift_kasir",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "penjualan",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pelanggan_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kasir_id = table.Column<Guid>(type: "uuid", nullable: false),
                    waktu = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    metode_bayar = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    diskon = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    dibayar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    kembalian = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    hpp_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    laba_kotor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    jatuh_tempo = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Selesai'::character varying"),
                    idempotency_key = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: true),
                    alasan_batal = table.Column<string>(type: "text", nullable: true),
                    dibatalkan_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibatalkan_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("penjualan_pkey", x => x.id);
                    table.CheckConstraint("penjualan_metode_bayar_check", "((metode_bayar)::text = ANY ((ARRAY['Tunai'::character varying, 'QRIS'::character varying, 'Transfer'::character varying, 'Tempo'::character varying])::text[]))");
                    table.CheckConstraint("penjualan_status_check", "((status)::text = ANY ((ARRAY['Selesai'::character varying, 'Batal'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "penjualan_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "penjualan_dibatalkan_oleh_fkey",
                        column: x => x.dibatalkan_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "penjualan_kasir_id_fkey",
                        column: x => x.kasir_id,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "penjualan_pelanggan_id_fkey",
                        column: x => x.pelanggan_id,
                        principalTable: "pelanggan",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "penjualan_shift_id_fkey",
                        column: x => x.shift_id,
                        principalTable: "shift_kasir",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "aturan_harga",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    level_harga_id = table.Column<Guid>(type: "uuid", nullable: true),
                    pelanggan_id = table.Column<Guid>(type: "uuid", nullable: true),
                    satuan_id = table.Column<Guid>(type: "uuid", nullable: true),
                    qty_min_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false, defaultValueSql: "0"),
                    harga_dasar = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    berlaku_mulai = table.Column<DateOnly>(type: "date", nullable: true),
                    berlaku_sampai = table.Column<DateOnly>(type: "date", nullable: true),
                    aktif = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true")
                },
                constraints: table =>
                {
                    table.PrimaryKey("aturan_harga_pkey", x => x.id);
                    table.ForeignKey(
                        name: "aturan_harga_level_harga_id_fkey",
                        column: x => x.level_harga_id,
                        principalTable: "level_harga",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "aturan_harga_pelanggan_id_fkey",
                        column: x => x.pelanggan_id,
                        principalTable: "pelanggan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "aturan_harga_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "aturan_harga_satuan_id_fkey",
                        column: x => x.satuan_id,
                        principalTable: "produk_satuan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "hutang",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    pemasok_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pembelian_id = table.Column<Guid>(type: "uuid", nullable: false),
                    penerimaan_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    jatuh_tempo = table.Column<DateOnly>(type: "date", nullable: false),
                    jumlah = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    terbayar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Terbuka'::character varying")
                },
                constraints: table =>
                {
                    table.PrimaryKey("hutang_pkey", x => x.id);
                    table.CheckConstraint("hutang_status_check", "((status)::text = ANY ((ARRAY['Terbuka'::character varying, 'Lunas'::character varying, 'Batal'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "hutang_pemasok_id_fkey",
                        column: x => x.pemasok_id,
                        principalTable: "pemasok",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "hutang_pembelian_id_fkey",
                        column: x => x.pembelian_id,
                        principalTable: "pembelian",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "hutang_penerimaan_id_fkey",
                        column: x => x.penerimaan_id,
                        principalTable: "penerimaan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "penerimaan_baris",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    penerimaan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pembelian_baris_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    satuan_nama = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    faktor = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    qty_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    harga_satuan = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    batch_kode = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    kedaluwarsa = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("penerimaan_baris_pkey", x => x.id);
                    table.CheckConstraint("penerimaan_baris_qty_check", "(qty > (0)::numeric)");
                    table.ForeignKey(
                        name: "penerimaan_baris_pembelian_baris_id_fkey",
                        column: x => x.pembelian_baris_id,
                        principalTable: "pembelian_baris",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "penerimaan_baris_penerimaan_id_fkey",
                        column: x => x.penerimaan_id,
                        principalTable: "penerimaan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "penerimaan_baris_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "retur_pembelian_baris",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    retur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pembelian_baris_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    satuan_nama = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    faktor = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    qty_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    harga_satuan = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("retur_pembelian_baris_pkey", x => x.id);
                    table.CheckConstraint("retur_pembelian_baris_qty_check", "(qty > (0)::numeric)");
                    table.ForeignKey(
                        name: "retur_pembelian_baris_pembelian_baris_id_fkey",
                        column: x => x.pembelian_baris_id,
                        principalTable: "pembelian_baris",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_pembelian_baris_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_pembelian_baris_retur_id_fkey",
                        column: x => x.retur_id,
                        principalTable: "retur_pembelian",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pengiriman",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    penjualan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Disiapkan'::character varying"),
                    alamat_kirim = table.Column<string>(type: "text", nullable: true),
                    sopir = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    kendaraan = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    catatan = table.Column<string>(type: "text", nullable: true),
                    dikirim_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    diterima_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    penerima = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    alasan_batal = table.Column<string>(type: "text", nullable: true),
                    dibatalkan_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibatalkan_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    dibuat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pengiriman_pkey", x => x.id);
                    table.CheckConstraint("pengiriman_status_check", "((status)::text = ANY ((ARRAY['Disiapkan'::character varying, 'Dikirim'::character varying, 'Diterima'::character varying, 'Batal'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "pengiriman_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "pengiriman_dibatalkan_oleh_fkey",
                        column: x => x.dibatalkan_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "pengiriman_dibuat_oleh_fkey",
                        column: x => x.dibuat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "pengiriman_penjualan_id_fkey",
                        column: x => x.penjualan_id,
                        principalTable: "penjualan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "penjualan_baris",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    penjualan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    satuan_nama = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    faktor = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    qty_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    harga_satuan = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    diskon_baris = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    hpp_dasar = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValueSql: "0"),
                    laba_kotor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    sumber_harga = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("penjualan_baris_pkey", x => x.id);
                    table.ForeignKey(
                        name: "penjualan_baris_penjualan_id_fkey",
                        column: x => x.penjualan_id,
                        principalTable: "penjualan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "penjualan_baris_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "piutang",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    pelanggan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    penjualan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    jatuh_tempo = table.Column<DateOnly>(type: "date", nullable: false),
                    jumlah = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    terbayar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Terbuka'::character varying")
                },
                constraints: table =>
                {
                    table.PrimaryKey("piutang_pkey", x => x.id);
                    table.CheckConstraint("piutang_status_check", "((status)::text = ANY ((ARRAY['Terbuka'::character varying, 'Lunas'::character varying, 'Batal'::character varying])::text[]))");
                    table.ForeignKey(
                        name: "piutang_pelanggan_id_fkey",
                        column: x => x.pelanggan_id,
                        principalTable: "pelanggan",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "piutang_penjualan_id_fkey",
                        column: x => x.penjualan_id,
                        principalTable: "penjualan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "retur_penjualan",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nomor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    cabang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    penjualan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: true),
                    waktu = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    alasan = table.Column<string>(type: "text", nullable: true),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    hpp_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    laba_koreksi = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    mengurangi_piutang = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    dikembalikan_tunai = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0"),
                    dibuat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("retur_penjualan_pkey", x => x.id);
                    table.ForeignKey(
                        name: "retur_penjualan_cabang_id_fkey",
                        column: x => x.cabang_id,
                        principalTable: "cabang",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_penjualan_dibuat_oleh_fkey",
                        column: x => x.dibuat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_penjualan_penjualan_id_fkey",
                        column: x => x.penjualan_id,
                        principalTable: "penjualan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "retur_penjualan_shift_id_fkey",
                        column: x => x.shift_id,
                        principalTable: "shift_kasir",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "hutang_pembayaran",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    hutang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    jumlah = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    metode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Tunai'::character varying"),
                    catatan = table.Column<string>(type: "text", nullable: true),
                    dicatat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("hutang_pembayaran_pkey", x => x.id);
                    table.CheckConstraint("hutang_pembayaran_jumlah_check", "(jumlah > (0)::numeric)");
                    table.ForeignKey(
                        name: "hutang_pembayaran_dicatat_oleh_fkey",
                        column: x => x.dicatat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "hutang_pembayaran_hutang_id_fkey",
                        column: x => x.hutang_id,
                        principalTable: "hutang",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pengiriman_baris",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    pengiriman_id = table.Column<Guid>(type: "uuid", nullable: false),
                    penjualan_baris_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    satuan_nama = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    faktor = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    qty_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pengiriman_baris_pkey", x => x.id);
                    table.CheckConstraint("pengiriman_baris_qty_check", "(qty > (0)::numeric)");
                    table.ForeignKey(
                        name: "pengiriman_baris_pengiriman_id_fkey",
                        column: x => x.pengiriman_id,
                        principalTable: "pengiriman",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "pengiriman_baris_penjualan_baris_id_fkey",
                        column: x => x.penjualan_baris_id,
                        principalTable: "penjualan_baris",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "pengiriman_baris_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "piutang_pembayaran",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    piutang_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tanggal = table.Column<DateOnly>(type: "date", nullable: false, defaultValueSql: "CURRENT_DATE"),
                    jumlah = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    metode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'Tunai'::character varying"),
                    catatan = table.Column<string>(type: "text", nullable: true),
                    dicatat_oleh = table.Column<Guid>(type: "uuid", nullable: true),
                    dibuat_pada = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("piutang_pembayaran_pkey", x => x.id);
                    table.CheckConstraint("piutang_pembayaran_jumlah_check", "(jumlah > (0)::numeric)");
                    table.ForeignKey(
                        name: "piutang_pembayaran_dicatat_oleh_fkey",
                        column: x => x.dicatat_oleh,
                        principalTable: "pengguna",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "piutang_pembayaran_piutang_id_fkey",
                        column: x => x.piutang_id,
                        principalTable: "piutang",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "retur_penjualan_baris",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    retur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    penjualan_baris_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produk_id = table.Column<Guid>(type: "uuid", nullable: false),
                    satuan_nama = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    faktor = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    qty = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    qty_dasar = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                    harga_satuan = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    subtotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    hpp_dasar = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValueSql: "0"),
                    laba_koreksi = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValueSql: "0")
                },
                constraints: table =>
                {
                    table.PrimaryKey("retur_penjualan_baris_pkey", x => x.id);
                    table.CheckConstraint("retur_penjualan_baris_qty_check", "(qty > (0)::numeric)");
                    table.ForeignKey(
                        name: "retur_penjualan_baris_penjualan_baris_id_fkey",
                        column: x => x.penjualan_baris_id,
                        principalTable: "penjualan_baris",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_penjualan_baris_produk_id_fkey",
                        column: x => x.produk_id,
                        principalTable: "produk",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "retur_penjualan_baris_retur_id_fkey",
                        column: x => x.retur_id,
                        principalTable: "retur_penjualan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_aturan_harga_level_harga_id",
                table: "aturan_harga",
                column: "level_harga_id");

            migrationBuilder.CreateIndex(
                name: "IX_aturan_harga_pelanggan_id",
                table: "aturan_harga",
                column: "pelanggan_id");

            migrationBuilder.CreateIndex(
                name: "ix_aturan_harga_produk",
                table: "aturan_harga",
                columns: new[] { "produk_id", "aktif", "satuan_id" });

            migrationBuilder.CreateIndex(
                name: "IX_aturan_harga_satuan_id",
                table: "aturan_harga",
                column: "satuan_id");

            migrationBuilder.CreateIndex(
                name: "cabang_kode_key",
                table: "cabang",
                column: "kode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "gudang_kode_key",
                table: "gudang",
                column: "kode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_gudang_cabang",
                table: "gudang",
                column: "cabang_id");

            migrationBuilder.CreateIndex(
                name: "ix_hutang_pemasok",
                table: "hutang",
                columns: new[] { "pemasok_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_hutang_pembelian",
                table: "hutang",
                column: "pembelian_id");

            migrationBuilder.CreateIndex(
                name: "ix_hutang_tempo",
                table: "hutang",
                column: "jatuh_tempo",
                filter: "(status)::text = 'Terbuka'::text");

            migrationBuilder.CreateIndex(
                name: "ux_hutang_penerimaan",
                table: "hutang",
                column: "penerimaan_id",
                unique: true,
                filter: "penerimaan_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_hutang_pembayaran_dicatat_oleh",
                table: "hutang_pembayaran",
                column: "dicatat_oleh");

            migrationBuilder.CreateIndex(
                name: "ix_hutang_pembayaran_hutang",
                table: "hutang_pembayaran",
                column: "hutang_id");

            migrationBuilder.CreateIndex(
                name: "ix_kartu_stok_produk",
                table: "kartu_stok",
                columns: new[] { "cabang_id", "produk_id", "waktu" });

            migrationBuilder.CreateIndex(
                name: "IX_kartu_stok_produk_id",
                table: "kartu_stok",
                column: "produk_id");

            migrationBuilder.CreateIndex(
                name: "IX_kas_mutasi_dicatat_oleh",
                table: "kas_mutasi",
                column: "dicatat_oleh");

            migrationBuilder.CreateIndex(
                name: "ix_kas_mutasi_shift",
                table: "kas_mutasi",
                column: "shift_id");

            migrationBuilder.CreateIndex(
                name: "ix_kas_mutasi_waktu",
                table: "kas_mutasi",
                columns: new[] { "cabang_id", "waktu" });

            migrationBuilder.CreateIndex(
                name: "kas_mutasi_nomor_key",
                table: "kas_mutasi",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "kategori_nama_key",
                table: "kategori",
                column: "nama",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "level_harga_nama_key",
                table: "level_harga",
                column: "nama",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_opname_cabang_id",
                table: "opname",
                column: "cabang_id");

            migrationBuilder.CreateIndex(
                name: "IX_opname_dibuat_oleh",
                table: "opname",
                column: "dibuat_oleh");

            migrationBuilder.CreateIndex(
                name: "opname_nomor_key",
                table: "opname",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_opname_baris_opname_id",
                table: "opname_baris",
                column: "opname_id");

            migrationBuilder.CreateIndex(
                name: "IX_opname_baris_produk_id",
                table: "opname_baris",
                column: "produk_id");

            migrationBuilder.CreateIndex(
                name: "IX_pelanggan_level_harga_id",
                table: "pelanggan",
                column: "level_harga_id");

            migrationBuilder.CreateIndex(
                name: "pelanggan_kode_key",
                table: "pelanggan",
                column: "kode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "pemasok_kode_key",
                table: "pemasok",
                column: "kode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pembelian_cabang_id",
                table: "pembelian",
                column: "cabang_id");

            migrationBuilder.CreateIndex(
                name: "IX_pembelian_dibatalkan_oleh",
                table: "pembelian",
                column: "dibatalkan_oleh");

            migrationBuilder.CreateIndex(
                name: "IX_pembelian_dibuat_oleh",
                table: "pembelian",
                column: "dibuat_oleh");

            migrationBuilder.CreateIndex(
                name: "IX_pembelian_pemasok_id",
                table: "pembelian",
                column: "pemasok_id");

            migrationBuilder.CreateIndex(
                name: "pembelian_nomor_key",
                table: "pembelian",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pembelian_baris_pembelian",
                table: "pembelian_baris",
                column: "pembelian_id");

            migrationBuilder.CreateIndex(
                name: "IX_pembelian_baris_produk_id",
                table: "pembelian_baris",
                column: "produk_id");

            migrationBuilder.CreateIndex(
                name: "IX_penerimaan_cabang_id",
                table: "penerimaan",
                column: "cabang_id");

            migrationBuilder.CreateIndex(
                name: "IX_penerimaan_dibuat_oleh",
                table: "penerimaan",
                column: "dibuat_oleh");

            migrationBuilder.CreateIndex(
                name: "ix_penerimaan_pembelian",
                table: "penerimaan",
                column: "pembelian_id");

            migrationBuilder.CreateIndex(
                name: "penerimaan_nomor_key",
                table: "penerimaan",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_penerimaan_baris_pembelian_baris_id",
                table: "penerimaan_baris",
                column: "pembelian_baris_id");

            migrationBuilder.CreateIndex(
                name: "ix_penerimaan_baris_penerimaan",
                table: "penerimaan_baris",
                column: "penerimaan_id");

            migrationBuilder.CreateIndex(
                name: "IX_penerimaan_baris_produk_id",
                table: "penerimaan_baris",
                column: "produk_id");

            migrationBuilder.CreateIndex(
                name: "ix_pengguna_cabang",
                table: "pengguna",
                column: "cabang_id");

            migrationBuilder.CreateIndex(
                name: "pengguna_username_key",
                table: "pengguna",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pengiriman_cabang_tanggal",
                table: "pengiriman",
                columns: new[] { "cabang_id", "tanggal" });

            migrationBuilder.CreateIndex(
                name: "IX_pengiriman_dibatalkan_oleh",
                table: "pengiriman",
                column: "dibatalkan_oleh");

            migrationBuilder.CreateIndex(
                name: "IX_pengiriman_dibuat_oleh",
                table: "pengiriman",
                column: "dibuat_oleh");

            migrationBuilder.CreateIndex(
                name: "ix_pengiriman_penjualan",
                table: "pengiriman",
                column: "penjualan_id");

            migrationBuilder.CreateIndex(
                name: "pengiriman_nomor_key",
                table: "pengiriman",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pengiriman_baris_pengiriman",
                table: "pengiriman_baris",
                column: "pengiriman_id");

            migrationBuilder.CreateIndex(
                name: "IX_pengiriman_baris_penjualan_baris_id",
                table: "pengiriman_baris",
                column: "penjualan_baris_id");

            migrationBuilder.CreateIndex(
                name: "IX_pengiriman_baris_produk_id",
                table: "pengiriman_baris",
                column: "produk_id");

            migrationBuilder.CreateIndex(
                name: "IX_penjualan_dibatalkan_oleh",
                table: "penjualan",
                column: "dibatalkan_oleh");

            migrationBuilder.CreateIndex(
                name: "IX_penjualan_kasir_id",
                table: "penjualan",
                column: "kasir_id");

            migrationBuilder.CreateIndex(
                name: "ix_penjualan_pelanggan",
                table: "penjualan",
                column: "pelanggan_id");

            migrationBuilder.CreateIndex(
                name: "ix_penjualan_shift",
                table: "penjualan",
                column: "shift_id");

            migrationBuilder.CreateIndex(
                name: "ix_penjualan_status",
                table: "penjualan",
                columns: new[] { "cabang_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_penjualan_waktu",
                table: "penjualan",
                column: "waktu");

            migrationBuilder.CreateIndex(
                name: "penjualan_idempotency_key_key",
                table: "penjualan",
                column: "idempotency_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "penjualan_nomor_key",
                table: "penjualan",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_penjualan_baris_penjualan",
                table: "penjualan_baris",
                column: "penjualan_id");

            migrationBuilder.CreateIndex(
                name: "ix_penjualan_baris_produk",
                table: "penjualan_baris",
                column: "produk_id");

            migrationBuilder.CreateIndex(
                name: "ix_piutang_pelanggan",
                table: "piutang",
                columns: new[] { "pelanggan_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_piutang_penjualan_id",
                table: "piutang",
                column: "penjualan_id");

            migrationBuilder.CreateIndex(
                name: "ix_piutang_tempo",
                table: "piutang",
                column: "jatuh_tempo",
                filter: "(status)::text = 'Terbuka'::text");

            migrationBuilder.CreateIndex(
                name: "IX_piutang_pembayaran_dicatat_oleh",
                table: "piutang_pembayaran",
                column: "dicatat_oleh");

            migrationBuilder.CreateIndex(
                name: "IX_piutang_pembayaran_piutang_id",
                table: "piutang_pembayaran",
                column: "piutang_id");

            migrationBuilder.CreateIndex(
                name: "ix_produk_barcode",
                table: "produk",
                column: "barcode");

            migrationBuilder.CreateIndex(
                name: "IX_produk_kategori_id",
                table: "produk",
                column: "kategori_id");

            migrationBuilder.CreateIndex(
                name: "produk_kode_key",
                table: "produk",
                column: "kode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "produk_satuan_produk_id_nama_key",
                table: "produk_satuan",
                columns: new[] { "produk_id", "nama" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_retur_pembelian_dibuat_oleh",
                table: "retur_pembelian",
                column: "dibuat_oleh");

            migrationBuilder.CreateIndex(
                name: "IX_retur_pembelian_pemasok_id",
                table: "retur_pembelian",
                column: "pemasok_id");

            migrationBuilder.CreateIndex(
                name: "ix_retur_pembelian_pesanan",
                table: "retur_pembelian",
                column: "pembelian_id");

            migrationBuilder.CreateIndex(
                name: "ix_retur_pembelian_tanggal",
                table: "retur_pembelian",
                columns: new[] { "cabang_id", "tanggal" });

            migrationBuilder.CreateIndex(
                name: "retur_pembelian_nomor_key",
                table: "retur_pembelian",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_retur_pembelian_baris_asal",
                table: "retur_pembelian_baris",
                column: "pembelian_baris_id");

            migrationBuilder.CreateIndex(
                name: "IX_retur_pembelian_baris_produk_id",
                table: "retur_pembelian_baris",
                column: "produk_id");

            migrationBuilder.CreateIndex(
                name: "ix_retur_pembelian_baris_retur",
                table: "retur_pembelian_baris",
                column: "retur_id");

            migrationBuilder.CreateIndex(
                name: "IX_retur_penjualan_dibuat_oleh",
                table: "retur_penjualan",
                column: "dibuat_oleh");

            migrationBuilder.CreateIndex(
                name: "ix_retur_penjualan_nota",
                table: "retur_penjualan",
                column: "penjualan_id");

            migrationBuilder.CreateIndex(
                name: "IX_retur_penjualan_shift_id",
                table: "retur_penjualan",
                column: "shift_id");

            migrationBuilder.CreateIndex(
                name: "ix_retur_penjualan_waktu",
                table: "retur_penjualan",
                columns: new[] { "cabang_id", "waktu" });

            migrationBuilder.CreateIndex(
                name: "retur_penjualan_nomor_key",
                table: "retur_penjualan",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_retur_penjualan_baris_asal",
                table: "retur_penjualan_baris",
                column: "penjualan_baris_id");

            migrationBuilder.CreateIndex(
                name: "ix_retur_penjualan_baris_produk",
                table: "retur_penjualan_baris",
                column: "produk_id");

            migrationBuilder.CreateIndex(
                name: "ix_retur_penjualan_baris_retur",
                table: "retur_penjualan_baris",
                column: "retur_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_cabang_waktu",
                table: "shift_kasir",
                columns: new[] { "cabang_id", "dibuka_pada" });

            migrationBuilder.CreateIndex(
                name: "IX_shift_kasir_ditutup_oleh",
                table: "shift_kasir",
                column: "ditutup_oleh");

            migrationBuilder.CreateIndex(
                name: "shift_kasir_nomor_key",
                table: "shift_kasir",
                column: "nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_shift_terbuka",
                table: "shift_kasir",
                column: "pengguna_id",
                unique: true,
                filter: "(status)::text = 'Terbuka'::text");

            migrationBuilder.CreateIndex(
                name: "IX_stok_produk_id",
                table: "stok",
                column: "produk_id");

            // ------------------------------------------------------------
            // Penomoran dokumen dibuat di basis data lewat INSERT ... ON
            // CONFLICT DO UPDATE, agar aman ketika beberapa kasir menyimpan
            // nota pada saat yang sama. Tabel dan fungsinya sengaja di luar
            // model EF karena tidak pernah diakses lewat DbSet.
            // ------------------------------------------------------------
            migrationBuilder.Sql(@"
CREATE TABLE penomoran (
    prefiks         varchar(10) NOT NULL,
    periode         varchar(6)  NOT NULL,
    urutan          bigint      NOT NULL DEFAULT 0,
    PRIMARY KEY (prefiks, periode)
);
");

            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION nomor_berikutnya(p_prefiks varchar, p_periode varchar)
RETURNS varchar AS $$
DECLARE v_urutan bigint;
BEGIN
    INSERT INTO penomoran(prefiks, periode, urutan) VALUES (p_prefiks, p_periode, 1)
    ON CONFLICT (prefiks, periode) DO UPDATE SET urutan = penomoran.urutan + 1
    RETURNING urutan INTO v_urutan;
    RETURN p_prefiks || '/' || p_periode || '/' || lpad(v_urutan::text, 5, '0');
END;
$$ LANGUAGE plpgsql;
");

            // Indeks ekspresi: pencarian nama tidak peka huruf besar-kecil,
            // dan penjagaan agar satu barang tidak punya dua aturan harga
            // dengan sasaran yang persis sama. COALESCE dipakai karena NULL
            // tidak pernah dianggap sama dengan NULL oleh UNIQUE biasa.
            migrationBuilder.Sql(@"CREATE INDEX ix_produk_nama ON produk(lower(nama));");
            migrationBuilder.Sql(@"CREATE INDEX ix_pelanggan_nama ON pelanggan(lower(nama));");
            migrationBuilder.Sql(@"
CREATE UNIQUE INDEX ux_aturan_harga_sasaran ON aturan_harga(
    produk_id,
    COALESCE(pelanggan_id,   '00000000-0000-0000-0000-000000000000'::uuid),
    COALESCE(level_harga_id, '00000000-0000-0000-0000-000000000000'::uuid),
    COALESCE(satuan_id,      '00000000-0000-0000-0000-000000000000'::uuid),
    qty_min_dasar
);
");

            // View laporan: umur piutang & hutang, stok menipis, dan baris
            // retur yang dipakai laporan laba per barang.
            migrationBuilder.Sql(@"
CREATE VIEW v_retur_pembelian_baris AS  SELECT retur_pembelian_baris.pembelian_baris_id,
    sum(retur_pembelian_baris.qty) AS qty_diretur,
    sum(retur_pembelian_baris.qty_dasar) AS qty_dasar_diretur
   FROM retur_pembelian_baris
  GROUP BY retur_pembelian_baris.pembelian_baris_id;
");
            migrationBuilder.Sql(@"
CREATE VIEW v_retur_penjualan_baris AS  SELECT retur_penjualan_baris.penjualan_baris_id,
    sum(retur_penjualan_baris.qty) AS qty_diretur,
    sum(retur_penjualan_baris.qty_dasar) AS qty_dasar_diretur
   FROM retur_penjualan_baris
  GROUP BY retur_penjualan_baris.penjualan_baris_id;
");
            migrationBuilder.Sql(@"
CREATE VIEW v_stok_menipis AS  SELECT s.cabang_id,
    s.produk_id,
    pr.kode,
    pr.nama,
    s.qty_dasar,
    pr.titik_pesan_ulang,
    pr.satuan_dasar
   FROM (stok s
     JOIN produk pr ON ((pr.id = s.produk_id)))
  WHERE (pr.aktif AND (pr.titik_pesan_ulang > (0)::numeric) AND (s.qty_dasar <= pr.titik_pesan_ulang));
");
            migrationBuilder.Sql(@"
CREATE VIEW v_umur_hutang AS  SELECT h.id,
    h.pemasok_id,
    pm.nama AS pemasok,
    pm.telepon,
    h.jatuh_tempo,
    (h.jumlah - h.terbayar) AS sisa,
    (CURRENT_DATE - h.jatuh_tempo) AS hari_lewat,
        CASE
            WHEN (CURRENT_DATE <= h.jatuh_tempo) THEN 'Belum jatuh tempo'::text
            WHEN ((CURRENT_DATE - h.jatuh_tempo) <= 30) THEN '1-30 hari'::text
            WHEN ((CURRENT_DATE - h.jatuh_tempo) <= 60) THEN '31-60 hari'::text
            WHEN ((CURRENT_DATE - h.jatuh_tempo) <= 90) THEN '61-90 hari'::text
            ELSE '>90 hari'::text
        END AS ember
   FROM (hutang h
     JOIN pemasok pm ON ((pm.id = h.pemasok_id)))
  WHERE (((h.status)::text = 'Terbuka'::text) AND ((h.jumlah - h.terbayar) > (0)::numeric));
");
            migrationBuilder.Sql(@"
CREATE VIEW v_umur_piutang AS  SELECT p.id,
    p.pelanggan_id,
    pl.nama AS pelanggan,
    pl.telepon,
    p.jatuh_tempo,
    (p.jumlah - p.terbayar) AS sisa,
    (CURRENT_DATE - p.jatuh_tempo) AS hari_lewat,
        CASE
            WHEN (CURRENT_DATE <= p.jatuh_tempo) THEN 'Belum jatuh tempo'::text
            WHEN ((CURRENT_DATE - p.jatuh_tempo) <= 30) THEN '1-30 hari'::text
            WHEN ((CURRENT_DATE - p.jatuh_tempo) <= 60) THEN '31-60 hari'::text
            WHEN ((CURRENT_DATE - p.jatuh_tempo) <= 90) THEN '61-90 hari'::text
            ELSE '>90 hari'::text
        END AS ember
   FROM (piutang p
     JOIN pelanggan pl ON ((pl.id = p.pelanggan_id)))
  WHERE (((p.status)::text = 'Terbuka'::text) AND ((p.jumlah - p.terbayar) > (0)::numeric));
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.Sql(@"DROP VIEW IF EXISTS v_retur_pembelian_baris, v_retur_penjualan_baris, v_stok_menipis, v_umur_hutang, v_umur_piutang;");
            migrationBuilder.Sql(@"DROP INDEX IF EXISTS ux_aturan_harga_sasaran, ix_pelanggan_nama, ix_produk_nama;");
            migrationBuilder.Sql(@"DROP FUNCTION IF EXISTS nomor_berikutnya(varchar, varchar);");
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS penomoran;");
            migrationBuilder.DropTable(
                name: "aturan_harga");

            migrationBuilder.DropTable(
                name: "gudang");

            migrationBuilder.DropTable(
                name: "hutang_pembayaran");

            migrationBuilder.DropTable(
                name: "kartu_stok");

            migrationBuilder.DropTable(
                name: "kas_mutasi");

            migrationBuilder.DropTable(
                name: "opname_baris");

            migrationBuilder.DropTable(
                name: "penerimaan_baris");

            migrationBuilder.DropTable(
                name: "pengiriman_baris");

            migrationBuilder.DropTable(
                name: "piutang_pembayaran");

            migrationBuilder.DropTable(
                name: "retur_pembelian_baris");

            migrationBuilder.DropTable(
                name: "retur_penjualan_baris");

            migrationBuilder.DropTable(
                name: "stok");

            migrationBuilder.DropTable(
                name: "produk_satuan");

            migrationBuilder.DropTable(
                name: "hutang");

            migrationBuilder.DropTable(
                name: "opname");

            migrationBuilder.DropTable(
                name: "pengiriman");

            migrationBuilder.DropTable(
                name: "piutang");

            migrationBuilder.DropTable(
                name: "pembelian_baris");

            migrationBuilder.DropTable(
                name: "retur_pembelian");

            migrationBuilder.DropTable(
                name: "penjualan_baris");

            migrationBuilder.DropTable(
                name: "retur_penjualan");

            migrationBuilder.DropTable(
                name: "penerimaan");

            migrationBuilder.DropTable(
                name: "produk");

            migrationBuilder.DropTable(
                name: "penjualan");

            migrationBuilder.DropTable(
                name: "pembelian");

            migrationBuilder.DropTable(
                name: "kategori");

            migrationBuilder.DropTable(
                name: "pelanggan");

            migrationBuilder.DropTable(
                name: "shift_kasir");

            migrationBuilder.DropTable(
                name: "pemasok");

            migrationBuilder.DropTable(
                name: "level_harga");

            migrationBuilder.DropTable(
                name: "pengguna");

            migrationBuilder.DropTable(
                name: "cabang");
        }
    }
}
