using System;
using UnityEngine;
using UnityEngine.UI;

public class AturDeskripsi : MonoBehaviour
{
    [Header("Deskripsi Planet")]
    public TracableAR[] ar;
    public string[] nama;
    [TextArea]
    public string[] deskripsi;

    [Header("UI Deskripsi")]
    public Text txtNama;
    public Text txtDeskripsi;
    [SerializeField] private Canvas canvasInfo;

    [Header("Animasi Model")]
    [SerializeField] private bool animasiModel = true;
    [SerializeField, Min(0f)] private float kecepatanPutar = 24f;
    [SerializeField, Range(0f, 0.03f)] private float tinggiMelayang = 0.015f;

    // Ukuran dan gerak mengikuti sisi pendek layar, baik lanskap maupun potret.
    private const float CakupanModel = 0.43f;
    private const float JarakModel = 0.8f;
    private const float DurasiMelayang = 4f;
    private ModelTerdeteksi[] model;
    private Camera kamera;
    private int pilihan = -1;
    private float sudutPutar;
    private float waktuMelayang;

    private void OnEnable()
    {
        // Pakai Canvas yang sudah menaungi teks kalau slot Inspector masih kosong.
        if (canvasInfo == null && txtNama != null) canvasInfo = txtNama.GetComponentInParent<Canvas>(true);
        if (canvasInfo == null && txtDeskripsi != null) canvasInfo = txtDeskripsi.GetComponentInParent<Canvas>(true);
        TampilkanCanvas(false);

        kamera = Camera.main;
        model = new ModelTerdeteksi[ar?.Length ?? 0];
        for (int i = 0; i < model.Length; i++)
        {
            if (ar[i] == null) continue;
            foreach (Transform anak in ar[i].transform)
            {
                if (!anak.name.StartsWith("Model ", StringComparison.Ordinal)) continue;
                model[i] = new ModelTerdeteksi(anak);
                model[i].Sembunyikan(true);
                break;
            }
        }
    }

    private void LateUpdate()
    {
        // TracableAR memberi tahu marker mana yang sedang terbaca oleh Vuforia.
        int terdeteksi = -1;
        for (int i = 0; i < model.Length; i++)
            if (ar[i] != null && ar[i].isActiveAndEnabled && ar[i].getMarker()) terdeteksi = i;

        if (pilihan != terdeteksi)
        {
            if (pilihan >= 0)
            {
                model[pilihan]?.Sembunyikan(true);
                model[pilihan]?.Pulihkan();
            }
            pilihan = terdeteksi;
            sudutPutar = 0f;
            waktuMelayang = 0f;
            if (pilihan >= 0) model[pilihan]?.Sembunyikan(false);
        }

        PerbaruiInformasi();
        if (pilihan < 0) return;

        if (kamera == null) kamera = Camera.main;
        if (kamera == null || model[pilihan] == null) return;

        // Animasi hanya berjalan untuk model yang tampil, dengan kecepatan per detik.
        float melayang = 0f;
        if (animasiModel)
        {
            sudutPutar = Mathf.Repeat(sudutPutar + kecepatanPutar * Time.deltaTime, 360f);
            waktuMelayang = Mathf.Repeat(waktuMelayang + Time.deltaTime, DurasiMelayang);
            float fase = waktuMelayang * 2f * Mathf.PI / DurasiMelayang;
            melayang = Mathf.Sin(fase) * tinggiMelayang;
        }
        model[pilihan].Pusatkan(kamera, animasiModel ? sudutPutar : 0f, melayang);
    }

    private void PerbaruiInformasi()
    {
        // Nama dan deskripsi harus sama-sama terisi pada indeks marker tersebut.
        bool adaData = pilihan >= 0
            && pilihan < (nama?.Length ?? 0)
            && pilihan < (deskripsi?.Length ?? 0)
            && !string.IsNullOrWhiteSpace(nama[pilihan])
            && !string.IsNullOrWhiteSpace(deskripsi[pilihan]);

        if (adaData)
        {
            if (txtNama != null) txtNama.text = nama[pilihan];
            if (txtDeskripsi != null) txtDeskripsi.text = deskripsi[pilihan];
        }
        TampilkanCanvas(adaData);
    }

    private void TampilkanCanvas(bool tampil)
    {
        if (canvasInfo != null && canvasInfo.enabled != tampil) canvasInfo.enabled = tampil;
    }

    private void OnDisable()
    {
        TampilkanCanvas(false);
        if (model == null) return;
        if (pilihan >= 0) model[pilihan]?.Pulihkan();
        foreach (ModelTerdeteksi item in model) item?.Sembunyikan(false);
        pilihan = -1;
    }

    private sealed class ModelTerdeteksi
    {
        private readonly Transform objek;
        private readonly MeshRenderer[] rendererModel;
        private readonly Vector3 posisiAwal;
        private readonly Vector3 skalaAwal;
        private readonly Quaternion rotasiAwal;
        private readonly Bounds batas;

        public ModelTerdeteksi(Transform objek)
        {
            this.objek = objek;
            posisiAwal = objek.localPosition;
            skalaAwal = objek.localScale;
            rotasiAwal = objek.localRotation;
            rendererModel = objek.GetComponentsInChildren<MeshRenderer>(true);

            // Gabungkan batas mesh agar model seperti Saturnus tetap terpusat bersama cincinnya.
            Bounds gabungan = default;
            bool pertama = true;
            foreach (MeshRenderer perender in rendererModel)
            {
                Bounds ruangMesh = perender.localBounds;
                Matrix4x4 keModel = objek.worldToLocalMatrix * perender.localToWorldMatrix;
                for (int sudut = 0; sudut < 8; sudut++)
                {
                    Vector3 titik = keModel.MultiplyPoint3x4(new Vector3(
                        (sudut & 1) == 0 ? ruangMesh.min.x : ruangMesh.max.x,
                        (sudut & 2) == 0 ? ruangMesh.min.y : ruangMesh.max.y,
                        (sudut & 4) == 0 ? ruangMesh.min.z : ruangMesh.max.z));
                    if (pertama)
                    {
                        gabungan = new Bounds(titik, Vector3.zero);
                        pertama = false;
                    }
                    else gabungan.Encapsulate(titik);
                }
            }
            batas = gabungan;
        }

        public void Pusatkan(Camera kamera, float sudut, float melayang)
        {
            if (objek == null) return;
            float ukuranModel = Mathf.Max(batas.size.x, batas.size.y, batas.size.z);
            if (ukuranModel <= 0f) return;

            float jarak = Mathf.Max(JarakModel, kamera.nearClipPlane * 3f);
            Vector3 tengah = kamera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, jarak));
            Vector3 kanan = kamera.ViewportToWorldPoint(new Vector3(1f, 0.5f, jarak));
            Vector3 atas = kamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, jarak));
            float sisiLayar = 2f * Mathf.Min(Vector3.Distance(tengah, kanan), Vector3.Distance(tengah, atas));
            Vector3 skalaMarker = objek.parent.lossyScale;
            float skala = CakupanModel * sisiLayar / ukuranModel;
            objek.localScale = new Vector3(skala / skalaMarker.x, skala / skalaMarker.y, skala / skalaMarker.z);

            // Putar terhadap arah atas layar, lalu tempatkan pusat mesh pada posisi animasinya.
            Vector3 arahAtas = kamera.transform.up;
            objek.rotation = Quaternion.AngleAxis(sudut, arahAtas) * objek.parent.rotation * rotasiAwal;
            objek.position = tengah + arahAtas * (sisiLayar * melayang) - objek.TransformVector(batas.center);
        }

        public void Sembunyikan(bool sembunyi)
        {
            foreach (MeshRenderer perender in rendererModel)
                if (perender != null) perender.forceRenderingOff = sembunyi;
        }

        public void Pulihkan()
        {
            // Kembalikan transform ketika marker hilang atau model lain dipilih.
            if (objek == null) return;
            objek.localPosition = posisiAwal;
            objek.localScale = skalaAwal;
            objek.localRotation = rotasiAwal;
        }
    }
}
