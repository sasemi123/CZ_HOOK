using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// จัดตำแหน่งสระบน/วรรณยุกต์ภาษาไทยให้ถูกต้องสำหรับ uGUI Text (Text แบบเก่าไม่มี OpenType shaping)
/// - วรรณยุกต์ที่อยู่บนสระบน (ริ่ ตั้) หรือก่อน ำ (น้ำ) ถูกยกขึ้นเหนือสระ
/// - สระบน/วรรณยุกต์บนพยัญชนะหางยาว (ป ฝ ฟ ฬ) ถูกเลื่อนไปทางซ้าย ไม่ทับหาง
/// - สระล่างใต้ ฎ ฏ ถูกเลื่อนลงไม่ทับเชิง
/// แก้ที่ mesh ตอนสร้างตัวอักษร จึงใช้ได้กับทุกข้อความโดยไม่ต้องแก้สตริง
[RequireComponent(typeof(Text))]
[DisallowMultipleComponent]
public class ThaiTextShaper : BaseMeshEffect
{
    private const float TallShift = 0.24f;      // เลื่อนซ้ายเป็นสัดส่วนความกว้างพยัญชนะ
    private const float StackGap = 0.12f;       // ช่องว่างระหว่างสระบนกับวรรณยุกต์ (สัดส่วนความสูงวรรณยุกต์)

    private static readonly List<UIVertex> stream = new List<UIVertex>();
    private static readonly List<char> visible = new List<char>();

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;
        var text = graphic as Text;
        if (text == null) return;
        string s = text.text;
        if (string.IsNullOrEmpty(s) || !HasThaiMarks(s)) return;

        CollectVisible(s, text.supportRichText);
        int n = visible.Count;
        if (n == 0) return;

        vh.GetUIVertexStream(stream);
        // Text สร้าง 1 quad (6 จุดใน stream) ต่อตัวอักษรที่มองเห็น ถ้าไม่ตรงกัน (เช่นถูกตัดล้นกรอบ) ไม่แตะเลย
        if (stream.Count == 0 || stream.Count % (6 * n) != 0) return;

        int copies = stream.Count / (6 * n);   // Shadow/Outline ทำสำเนาเป็นก้อนต่อกัน
        for (int c = 0; c < copies; c++) Shape(c * 6 * n, n);

        vh.Clear();
        vh.AddUIVertexTriangleStream(stream);
    }

    private static void Shape(int start, int n)
    {
        int baseIndex = -1;
        float baseDx = 0f;
        for (int i = 0; i < n; i++)
        {
            char ch = visible[i];
            if (IsConsonant(ch))
            {
                baseIndex = i;
                baseDx = IsTall(ch) ? -TallShift * Width(start, i) : 0f;
                continue;
            }
            if (baseIndex < 0) continue;

            if (IsUpperVowel(ch))
            {
                if (baseDx != 0f) Move(start, i, baseDx, 0f);
            }
            else if (IsTone(ch))
            {
                float dy = 0f;
                int below = -1;
                if (i > 0 && IsUpperVowel(visible[i - 1])) below = i - 1;          // ริ่ ตั้ ปี่
                else if (i + 1 < n && visible[i + 1] == 'ำ') below = i + 1;   // น้ำ ค่ำ
                if (below >= 0)
                {
                    Bounds(start, i, out _, out _, out float toneMinY, out float toneMaxY);
                    Bounds(start, below, out _, out _, out _, out float underMaxY);
                    dy = underMaxY - toneMinY + StackGap * (toneMaxY - toneMinY);
                    if (dy < 0f) dy = 0f;
                }
                Move(start, i, baseDx, dy);
            }
            else if (IsLowerVowel(ch) && (visible[baseIndex] == 'ฎ' || visible[baseIndex] == 'ฏ'))
            {
                Bounds(start, baseIndex, out _, out _, out float baseMinY, out _);
                Bounds(start, i, out _, out _, out _, out float vowelMaxY);
                float dy = baseMinY - vowelMaxY;
                if (dy < 0f) Move(start, i, 0f, dy);
            }
            else if (ch != 'ำ')
            {
                baseIndex = -1;   // สระหน้า/หลังอื่นๆ ตัดความสัมพันธ์กับพยัญชนะ
            }
        }
    }

    private static float Width(int start, int quad)
    {
        Bounds(start, quad, out float minX, out float maxX, out _, out _);
        return maxX - minX;
    }

    private static void Bounds(int start, int quad, out float minX, out float maxX, out float minY, out float maxY)
    {
        minX = minY = float.MaxValue;
        maxX = maxY = float.MinValue;
        int o = start + quad * 6;
        for (int k = 0; k < 6; k++)
        {
            Vector3 p = stream[o + k].position;
            if (p.x < minX) minX = p.x;
            if (p.x > maxX) maxX = p.x;
            if (p.y < minY) minY = p.y;
            if (p.y > maxY) maxY = p.y;
        }
    }

    private static void Move(int start, int quad, float dx, float dy)
    {
        if (dx == 0f && dy == 0f) return;
        int o = start + quad * 6;
        for (int k = 0; k < 6; k++)
        {
            UIVertex v = stream[o + k];
            v.position += new Vector3(dx, dy, 0f);
            stream[o + k] = v;
        }
    }

    /// ตัวอักษรที่ Text สร้าง quad ให้: ไม่นับช่องว่าง/ขึ้นบรรทัด และแท็ก rich text
    private static void CollectVisible(string s, bool richText)
    {
        visible.Clear();
        for (int i = 0; i < s.Length; i++)
        {
            char ch = s[i];
            if (richText && ch == '<')
            {
                int end = TagEnd(s, i);
                if (end > i) { i = end; continue; }
            }
            if (char.IsWhiteSpace(ch) || char.IsControl(ch)) continue;
            visible.Add(ch);
        }
    }

    private static readonly string[] Tags = { "b", "i", "size", "color", "material" };

    private static int TagEnd(string s, int open)
    {
        int close = s.IndexOf('>', open + 1);
        if (close < 0) return -1;
        string body = s.Substring(open + 1, close - open - 1);
        if (body.StartsWith("/")) body = body.Substring(1);
        int eq = body.IndexOf('=');
        string name = (eq >= 0 ? body.Substring(0, eq) : body).Trim();
        foreach (string t in Tags) if (name == t) return close;
        return -1;
    }

    private static bool HasThaiMarks(string s)
    {
        foreach (char ch in s) if (IsUpperVowel(ch) || IsTone(ch) || IsLowerVowel(ch)) return true;
        return false;
    }

    private static bool IsConsonant(char c) => c >= 'ก' && c <= 'ฮ';
    private static bool IsTall(char c) => c == 'ป' || c == 'ฝ' || c == 'ฟ' || c == 'ฬ';
    private static bool IsUpperVowel(char c) => c == 'ั' || (c >= 'ิ' && c <= 'ื') || c == '็' || c == 'ํ';
    private static bool IsTone(char c) => c >= '่' && c <= '์';
    private static bool IsLowerVowel(char c) => c >= 'ุ' && c <= 'ฺ';
}
