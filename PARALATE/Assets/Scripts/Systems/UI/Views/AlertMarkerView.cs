using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// สัญลักษณ์ข้าวหลามตัด (Signal Diamond) 1 ชิ้น ต่อศัตรู 1 ตัว = Template ใน Prefab AlertIndicator (MarkerTemplate ที่ปิดไว้)
/// แก้ Template ใน Prefab = ทุกตัวเปลี่ยนตาม (ขนาด/สี/รูป/ฟอนต์) — สคริปต์แค่เปิดปิด ปรับความยาวขอบ และใส่สีตามสถานะ
///   ขอบ 4 ด้าน = แต้มช่วงแรก (Neutral → Suspicious) / แกนใน 2 ซีก = แต้มช่วงหลัง (Suspicious → Alert)
///   ขอบแต่ละด้าน: Pivot X = 0 ที่มุมเริ่ม สคริปต์ยืดความกว้างจาก 0 ถึง Full Length ตามแต้ม
/// เชื่อมกับ: AlertIndicatorHUD (Clone ด้วย UIPrefabs.Clone)
/// </summary>
public class AlertMarkerView : MonoBehaviour
{
    [Tooltip("ก้อนสัญลักษณ์ (สคริปต์ขยับขึ้นลงตอน Suspicious)")]
    public RectTransform body;

    [Tooltip("เงาพื้นหลัง ให้อ่านออกบนฉากสว่าง (ลบได้)")]
    public Image backdrop;

    [Tooltip("รางขอบสีจาง 4 ด้าน (ลบได้)")]
    public Image[] edgeTracks = new Image[4];

    [Tooltip("ขอบ 4 ด้าน ตามเข็มนาฬิกาจากมุมบน: บน→ขวา, ขวา→ล่าง, ล่าง→ซ้าย, ซ้าย→บน")]
    public Image[] edges = new Image[4];

    [Tooltip("ความยาวเต็มของขอบแต่ละด้าน (หน่วย UI) ตอนแต้มเต็ม")]
    public float edgeFullLength = 22f;

    [Tooltip("แกนใน 2 ซีก (ซ้าย, ขวา) เติมทีละซีก")]
    public Image[] coreHalves = new Image[2];

    [Tooltip("? ! ... ตรงกลาง")]
    public TextMeshProUGUI glyph;

    [Tooltip("วงแหวนหมุนตอน Chasing")]
    public Image ring;

    [Tooltip("ไอคอนกล้อง: ศัตรูถูกกล้องวงจรปิดเรียกมา")]
    public GameObject cameraIcon;

    [Tooltip("ขีด Paranoid รายตัว (จำนวนครั้งที่เคย Alert) เรียงซ้ายไปขวา")]
    public Image[] paranoidTicks = new Image[3];

    [Tooltip("ลูกศรชี้ทิศศัตรู ตอนสัญลักษณ์ติดขอบจอ (สามเหลี่ยมชี้ลงในรูปต้นฉบับ)")]
    public RectTransform arrow;

    [Tooltip("ระยะลูกศรจากกลางสัญลักษณ์ (หน่วย UI)")]
    public float arrowDistance = 26f;
}
